namespace CleanArch.Infrastructure.Identity.Persistence;

// ==========================================================
// Project: CleanArch.Infrastructure
// File:    IdentityContext + Identity entities (GUID-based)
// Layer:   Infrastructure → Identity
// Notes:
// - ApplicationUser uses Guid keys (IdentityUser<Guid>).
// - All FKs to ApplicationUser are Guid.
// - Invitation/OTP also use Guid where appropriate.
// - Keep enums (OtpPurpose, MfaProvider) here or move to SharedKernel.
// ==========================================================

// -----------------------------
// DbContext (Identity, GUIDs)
// -----------------------------
public class IdentityContext
    : IdentityDbContext<
        ApplicationUser,
        IdentityRole<Guid>,
        Guid,
        IdentityUserClaim<Guid>,
        IdentityUserRole<Guid>,
        IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>,
        IdentityUserToken<Guid>>
{
    public IdentityContext(DbContextOptions<IdentityContext> options) : base(options) { }

    public DbSet<AspNetUserRefreshToken> AspNetUserRefreshTokens => Set<AspNetUserRefreshToken>();
    public DbSet<AspNetUserMfaRequest> AspNetUserMfaRequests => Set<AspNetUserMfaRequest>();
    public DbSet<AspNetUserInvitation> AspNetUserInvitations => Set<AspNetUserInvitation>();
    public DbSet<AspNetOtpChallenge> AspNetOtpChallenges => Set<AspNetOtpChallenge>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ----- Default schema -----
        builder.HasDefaultSchema("identity");

        // =========================
        // Identity tables overrides
        // =========================
        builder.Entity<ApplicationUser>(e =>
        {
            e.ToTable("asp_net_users");
            e.Property(x => x.FirstName).IsRequired().HasMaxLength(100);
            e.Property(x => x.LastName).IsRequired().HasMaxLength(100);
            e.Property(x => x.Language).HasMaxLength(16);
            e.Property(x => x.AvatarFileType).HasMaxLength(64);

            e.HasIndex(x => x.Email).HasDatabaseName("ix_asp_net_users_email");
            e.HasIndex(x => x.UserName).HasDatabaseName("ix_asp_net_users_username");
        });

        // Use GUID-based Identity types and map table names
        builder.Entity<IdentityRole<Guid>>(e => e.ToTable("asp_net_roles"));
        builder.Entity<IdentityUserRole<Guid>>(e => e.ToTable("asp_net_user_roles"));
        builder.Entity<IdentityUserClaim<Guid>>(e => e.ToTable("asp_net_user_claims"));
        builder.Entity<IdentityUserLogin<Guid>>(e => e.ToTable("asp_net_user_logins"));
        builder.Entity<IdentityRoleClaim<Guid>>(e => e.ToTable("asp_net_role_claims"));
        builder.Entity<IdentityUserToken<Guid>>(e => e.ToTable("asp_net_user_tokens"));

        // =========================
        // Refresh Tokens
        // =========================
        builder.Entity<AspNetUserRefreshToken>(e =>
        {
            e.ToTable("asp_net_user_refresh_tokens");
            e.HasKey(t => t.Id);

            e.Property(t => t.Refresh).IsRequired().HasMaxLength(512);
            e.Property(t => t.CreatedByIp).HasMaxLength(64);
            e.Property(t => t.RevokedByIp).HasMaxLength(64);

            e.HasOne(t => t.ApplicationUser)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(t => t.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(t => new { t.ApplicationUserId, t.Refresh }).IsUnique()
                .HasDatabaseName("ux_refresh_appuser_refresh");
            e.HasIndex(t => t.ExpireAt).HasDatabaseName("ix_refresh_expire_at");
            e.HasIndex(t => t.RevokedAt).HasDatabaseName("ix_refresh_revoked_at");
        });

        // =========================
        // MFA Requests (separate from OTP)
        // =========================
        builder.Entity<AspNetUserMfaRequest>(e =>
        {
            e.ToTable("asp_net_user_mfa_requests");
            e.HasKey(r => r.Id);

            // Map enum to string in database (single config, avoid duplicates)
            e.Property(x => x.ProviderType)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            e.Property(r => r.RequestToken).IsRequired().HasMaxLength(256);
            e.Property(r => r.VerificationCodeHash).IsRequired().HasMaxLength(256);

            e.HasOne(r => r.ApplicationUser)
                .WithMany(u => u.MfaRequests)
                .HasForeignKey(r => r.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(r => new { r.ApplicationUserId, r.RequestToken }).IsUnique()
                .HasDatabaseName("ux_mfa_appuser_requesttoken");
            e.HasIndex(r => r.ExpiresAt).HasDatabaseName("ix_mfa_expires_at");
        });

        // =========================
        // Invitations
        // =========================
        builder.Entity<AspNetUserInvitation>(e =>
        {
            e.ToTable("asp_net_user_invitations");
            e.HasKey(i => i.Id);

            // Guid keys → no MaxLength needed
            e.Property(i => i.Email).IsRequired().HasMaxLength(256);
            e.Property(i => i.Token).IsRequired().HasMaxLength(256);
            e.Property(i => i.Role).IsRequired().HasMaxLength(64);
            e.Property(i => i.FirstName).HasMaxLength(100);
            e.Property(i => i.LastName).HasMaxLength(100);
            e.Property(i => i.Phone).HasMaxLength(32);

            e.HasOne(i => i.ApplicationUser)
                .WithMany(u => u.Invitations)
                .HasForeignKey(i => i.ApplicationUserId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(i => i.Email).HasDatabaseName("ix_invitation_email");
            e.HasIndex(i => i.InvitingCompanyId).HasDatabaseName("ix_invitation_company");
            e.HasIndex(i => i.ExpireAt).HasDatabaseName("ix_invitation_expire_at");
        });

        // =========================
        // OTP Challenges (Email codes)
        // =========================
        builder.Entity<AspNetOtpChallenge>(e =>
        {
            e.ToTable("asp_net_otp_challenges");
            e.HasKey(x => x.Id);

            // Map enum to string in database
            e.Property(x => x.Purpose)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            e.Property(x => x.Email).IsRequired().HasMaxLength(256);
            e.Property(x => x.CodeHash).IsRequired().HasMaxLength(1024);
            e.Property(x => x.CodeSalt).IsRequired().HasMaxLength(1024);

            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.ExpiresAt).IsRequired();

            e.Property(x => x.RequestedIp).HasMaxLength(64);
            e.Property(x => x.RequestedDeviceId).HasMaxLength(64);

            // Nullable FK to invitations (Guid)
            e.HasOne(x => x.Invitation)
                .WithMany()
                .HasForeignKey(x => x.InvitationId)
                .HasConstraintName("fk_otp_invitation")
                .OnDelete(DeleteBehavior.Restrict);

            // Helpful indexes
            e.HasIndex(x => new { x.Email, x.Purpose, x.ConsumedAt })
                .HasDatabaseName("ix_otp_email_purpose_consumed_at");
            e.HasIndex(x => x.ExpiresAt)
                .HasDatabaseName("ix_otp_expires_at");
            e.HasIndex(x => x.InvitationId)
                .HasDatabaseName("ix_otp_invitation_id");
        });

        builder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("outbox_messages");
            e.HasKey(x => x.Id);

            e.Property(x => x.Type).IsRequired().HasMaxLength(512);
            e.Property(x => x.Version).IsRequired();
            e.Property(x => x.Payload).IsRequired();

            // Map enum to string in database
            e.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            e.Property(x => x.Status).IsRequired().HasMaxLength(32);
            e.Property(x => x.OccurredOnUtc).IsRequired();
            e.Property(x => x.AvailableAtUtc).IsRequired();
            e.Property(x => x.LockId).HasMaxLength(64);
            e.Property(x => x.Error).HasMaxLength(4000);

            e.HasIndex(x => new { x.Status, x.AvailableAtUtc }).HasDatabaseName("ix_identity_outbox_status_available");
            e.HasIndex(x => x.Type).HasDatabaseName("ix_identity_outbox_type");
            e.HasIndex(x => x.LockedUntilUtc).HasDatabaseName("ix_identity_outbox_locked_until");
        });
    }
}