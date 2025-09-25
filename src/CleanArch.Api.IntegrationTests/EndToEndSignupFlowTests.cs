using FluentAssertions;
using Npgsql;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CleanArch.Api.IntegrationTests;

public sealed class EndToEndSignupFlowTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;
    public EndToEndSignupFlowTests(CustomWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Signup_EmitsOutbox_And_OtpVerifyWrongCode_Fails_And_IncrementsAttempts()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Signup-Flow", "otp");


        var email = $"test_{Guid.NewGuid():N}@example.com";

        // 0) Baseline counts
        var outboxBefore = await CountOutboxAsync(_factory.ConnectionString);

        // 1) Call signup
        var resp = await client.PostAsJsonAsync("/v1/auth/register", new
        {
            email,
            password = "P@ssw0rd!",
            firstName = "Test",
            lastName = "User",
            language = "en"
        });

        resp.StatusCode.Should().Be(HttpStatusCode.Created, "signup must return 201");

        // 2) User exists and is not email-confirmed yet
        var user = await GetUserByEmailAsync(_factory.ConnectionString, email);
        user.Should().NotBeNull("signup must create a user row");
        user!.Value.email_confirmed.Should().BeFalse("signup should not auto-confirm email");

        // 3) Outbox has a new row with OTP issuance payload
        var outboxAfter = await CountOutboxAsync(_factory.ConnectionString);
        outboxAfter.Should().BeGreaterThan(outboxBefore, "signup should enqueue at least one outbox message");

        var (type, payload) = await ReadLatestOutboxAsync(_factory.ConnectionString);
        type.Should().NotBeNullOrWhiteSpace();
        type!.ToLowerInvariant().Should().Contain("otp"); // be tolerant on exact event name
        payload.Should().NotBeNullOrWhiteSpace();

        // 4) Extract challengeId from the outbox payload (supports both root and nested 'data' shapes)
        var challengeId = ExtractStringFromJson(payload!, new[]
        {
            "ChallengeId","challengeId","Id","id"
        });
        challengeId.Should().NotBeNullOrWhiteSpace("OTP challenge id must be present in outbox payload");

        // 5) Challenge row exists and is not consumed
        var ch1 = await GetOtpChallengeAsync(_factory.ConnectionString, challengeId!);
        ch1.Should().NotBeNull("OTP challenge must exist in DB");
        ch1!.Value.consumed_at.Should().BeNull();
        var attemptsBefore = ch1.Value.attempts;

        //   // 6) Verify with a wrong code -> API returns 200 but payload indicates failure
        var verify = await client.PostAsJsonAsync("/v1/auth/otp/verify", new
        {
            challengeId,
            code = "000000" // wrong on purpose
        });
        verify.StatusCode.Should().Be(HttpStatusCode.OK, "endpoint returns 200 and encodes failure in the body");

        // Parse payload in a tolerant way (enum purpose may be string or number)
        var vr = await verify.Content.ReadFromJsonAsync<VerifyResult>(new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        vr.Should().NotBeNull("response body must be a result");
        vr!.Success.Should().BeFalse("wrong code should produce Success=false");
        vr.Message.Should().NotBeNullOrWhiteSpace("failure should include an error message");
        // Purpose: accept both string or number; just assert it's present
        vr.Purpose.ValueKind.Should().NotBe(JsonValueKind.Undefined);

        // Reset-related fields must be null on failure (adjust if your API differs)
        vr.ResetSessionId.Should().BeNull();
        vr.ResetSessionExpiresInSeconds.Should().BeNull();
        vr.InvitationId.Should().BeNull();

        // 7) DB state: challenge not consumed and attempts incremented
        var ch2 = await GetOtpChallengeAsync(_factory.ConnectionString, challengeId!);
        ch2.Should().NotBeNull();
        ch2!.Value.consumed_at.Should().BeNull("wrong code must not consume the challenge");
        ch2.Value.attempts.Should().BeGreaterThan(attemptsBefore, "attempt counter should increase on wrong code");
    }
    // ----- DTO used only for deserializing the verify response -----
    private sealed record VerifyResult(
        bool Success,
        JsonElement Purpose,
        string? Message,
        Guid? ResetSessionId,
        int? ResetSessionExpiresInSeconds,
        Guid? InvitationId);

    // ----- Helpers (fixed schema: identity.*) -----

    private static async Task<(Guid id, string email, bool email_confirmed)?> GetUserByEmailAsync(string cs, string email)
    {
        const string sql = """
            select id, email, email_confirmed
            from "identity".asp_net_users
            where lower(email) = lower(@email)
            limit 1;
            """;

        await using var conn = new NpgsqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("email", email);
        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;
        return (rd.GetGuid(0), rd.IsDBNull(1) ? "" : rd.GetString(1), rd.GetBoolean(2));
    }

    private static async Task<long> CountOutboxAsync(string cs)
    {
        const string sql = """ select count(*) from "identity".outbox_messages; """;
        await using var conn = new NpgsqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt64(result);
    }

    private static async Task<(string type, string payload)> ReadLatestOutboxAsync(string cs)
    {
        // Prefer ordering by occurred_on_utc desc
        const string sql = """
            select "type", payload
            from "identity".outbox_messages
            order by occurred_on_utc desc
            limit 1;
            """;
        await using var conn = new NpgsqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync())
            throw new InvalidOperationException("No rows in identity.outbox_messages after signup.");
        return (rd.GetString(0), rd.GetString(1));
    }

    private static async Task<(Guid id, string purpose, string email, int attempts, int max_attempts, DateTimeOffset? consumed_at)?>
        GetOtpChallengeAsync(string cs, string challengeId)
    {
        const string sql = """
            select id, purpose, email, attempts, max_attempts, consumed_at
            from "identity".asp_net_otp_challenges
            where id = @id
            limit 1;
            """;

        await using var conn = new NpgsqlConnection(cs);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", Guid.Parse(challengeId));
        await using var rd = await cmd.ExecuteReaderAsync();
        if (!await rd.ReadAsync()) return null;

        var id = rd.GetGuid(0);
        var purpose = rd.GetString(1);
        var email = rd.GetString(2);
        var attempts = rd.GetInt32(3);
        var maxAttempts = rd.GetInt32(4);
        DateTimeOffset? consumed = rd.IsDBNull(5) ? null : rd.GetFieldValue<DateTimeOffset>(5);
        return (id, purpose, email, attempts, maxAttempts, consumed);
    }

    private static string? ExtractStringFromJson(string json, IEnumerable<string> candidateNames)
    {
        using var doc = JsonDocument.Parse(json);
        if (TryFind(doc.RootElement, candidateNames, out var v)) return v;

        // Some envelopes use { "data": { "ChallengeId": "..." } }
        if (doc.RootElement.TryGetProperty("data", out var data))
            if (TryFind(data, candidateNames, out v)) return v;

        return null;

        static bool TryFind(JsonElement root, IEnumerable<string> names, out string? value)
        {
            foreach (var name in names)
            {
                if (root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String)
                {
                    value = p.GetString();
                    return true;
                }
            }
            value = null;
            return false;
        }
    }
}
