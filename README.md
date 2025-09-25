**Clean Arch Starter --- Production-Ready .NET SaaS Foundation**

Opinionated and practical. This starter gets you from **idea to
production** fast: **secure auth**, **reliable messaging (outbox)**,
**health probes**, and **observability** (traces + metrics). It is a
**clean monolith** with a clear growth path to services.

Scope: infrastructure and delivery pipeline patterns. No customer
business logic included.

**Table of Contents**

1.  [Why this starter](#why-this-starter)

2.  [Solution layout](#solution-layout)

3.  [End-to-end flow](#end-to-end-flow)

4.  [Key architectural decisions](#key-architectural-decisions)

5.  [Configuration](#configuration)

6.  [Running locally](#running-locally)

7.  [Health endpoints](#health-endpoints)

8.  [Observability stack (optional)](#observability-stack-optional)

9.  [HTTP API v1](#http-api-v1)

10. [Testing](#testing)

11. [Extending the starter](#extending-the-starter)

12. [Security and operations](#security-and-operations)

13. [Troubleshooting](#troubleshooting)

14. [License and credit](#license-and-credit)

15. [Quickstart TL;DR](#quickstart-tldr)

**Why this starter**

-   **Production safety**: liveness and readiness, DB migrations at
    startup, options validation on boot.

-   **Useful signals**: OpenTelemetry traces and metrics out of the box;
    optional Grafana plus Tempo in one command.

-   **Boring reliability**: DB-backed **outbox** with worker; no
    in-memory channels.

-   **Clean boundaries**: API ⇄ Application ⇄ Infrastructure; Domain
    isolated.

-   **Lean by default**: a single happy-path E2E test proves the core
    flow; grow from here.

**Solution layout**

/clean-arch.sln

/src

/CleanArch.Api \# HTTP host (controllers, Swagger, health)

/CleanArch.Application \# Use cases, pipeline behaviors, in-process bus,
validation

/CleanArch.Infrastructure \# Identity (EF Core), Outbox, Email,
Observability bootstrap

/CleanArch.Domain \# Core domain primitives (if any)

/CleanArch.Contracts \# Integration events/contracts

/CleanArch.Api.Contracts \# API DTOs (v1 requests/responses)

/CleanArch.SharedKernel \# Cross-cutting helpers (errors, hashing, etc.)

/tests

/CleanArch.Api.IntegrationTests \# E2E test: signup → outbox → OTP
verify (negative)

/observability \# Dev-only stack: Grafana + Tempo + OTEL Collector +
Prometheus

docker-compose.yml

otel-collector.yaml

tempo.yaml

prometheus.yml

grafana/provisioning/datasources/datasources.yml

**Boundaries and dependencies**

-   Api depends on Application, Api.Contracts.

-   Application is pure; **does not** depend on Infrastructure.

-   Infrastructure implements ports (EF Core, email, outbox,
    OpenTelemetry).

-   SharedKernel and Contracts remain reference-light.

**End-to-end flow**

**Signup with OTP**

1.  POST /v1/auth/register creates an Identity user (GUID) and writes an
    **outbox** message (OtpCodeIssued).

2.  The **background worker** reads the outbox, renders an email
    template, sends the email, and marks the message as processed.

3.  POST /v1/auth/otp/verify returns 200 OK with a body like { success:
    true\|false, \... } and updates the OTP challenge.

4.  Health probes: /health/live and /health/ready with DB checks.

5.  Traces and metrics exported through **OTLP**.

**Key architectural decisions**

-   **Vertical slice** inside clean boundaries. Each feature is small
    and cohesive.

-   **In-process bus** (no MediatR) to keep dependencies minimal.

-   **Outbox** persisted in the DB with lock/retry and poison handling;
    worker can be split later.

-   **Options validation** (ValidateOnStart) for fail-fast startup.

-   **OpenTelemetry** for traces and metrics: ASP.NET Core, HttpClient,
    and EF Core spans; ASP.NET/Runtime metrics; custom meters.

-   **No SMTP health** in readiness by default for a simpler dev loop.

**Configuration**

All settings support **Environment Variables** (Section\_\_Key), **User
Secrets**, and appsettings.\*.json.

**Required options**

**DbOptions**

  -----------------------------------------------------------------------
  **Key**                    **Description**
  -------------------------- --------------------------------------------
  ConnectionString           PostgreSQL connection string

  DatabaseType               Postgres
  -----------------------------------------------------------------------

**EmailOptions (dev can use Mailpit or any SMTP)**

  -----------------------------------------------------------------------
  **Key**                        **Description**
  ------------------------------ ----------------------------------------
  EmailUsername                  SMTP user

  EmailPassword                  SMTP password

  EmailServer                    SMTP host (e.g. 127.0.0.1)

  EmailPort                      Port (e.g. 2525)

  EmailSenderName                Display name for "From"
  -----------------------------------------------------------------------

**ProductOptions**

  -----------------------------------------------------------------------
  **Key**                 **Description**
  ----------------------- -----------------------------------------------
  Name                    Product name

  WebSite                 Public website URL

  SupportEmail            Support email

  FrontendBaseUrl         Base URL used in links inside emails
  -----------------------------------------------------------------------

**SignupOtpOptions**

  -----------------------------------------------------------------------
  **Key**                                     **Description**
  ------------------------------------------- ---------------------------
  OtpCodeDigits                               e.g. 6

  OtpWindowMinutes                            e.g. 10

  OtpMaxAttempts                              e.g. 5
  -----------------------------------------------------------------------

**Otel**

  -----------------------------------------------------------------------
  **Key**             **Description (Dev recommended)**
  ------------------- ---------------------------------------------------
  ServiceName         e.g. CleanArch.Api

  ServiceVersion      e.g. 1.0.0

  Endpoint            http://localhost:4317 (Collector)

  Sampling            1.0 in Development; lower in Production

  EnableTraces        true

  EnableMetrics       true

  EnableLogs          true
  -----------------------------------------------------------------------

**Health (optional)**

  -----------------------------------------------------------------------
  **Key**                             **Description**
  ----------------------------------- -----------------------------------
  IncludeSmtpInReady                  false in Development

  -----------------------------------------------------------------------

**Set configuration quickly with User Secrets**

\# From the CleanArch.Api project folder:

dotnet user-secrets set \"DbOptions:ConnectionString\"
\"Host=localhost;Port=5432;Database=cleanarch;Username=postgres;Password=postgres\"

dotnet user-secrets set \"DbOptions:DatabaseType\" \"Postgres\"

dotnet user-secrets set \"EmailOptions:EmailUsername\" \"user\"

dotnet user-secrets set \"EmailOptions:EmailPassword\" \"pass\"

dotnet user-secrets set \"EmailOptions:EmailServer\" \"127.0.0.1\"

dotnet user-secrets set \"EmailOptions:EmailPort\" \"2525\"

dotnet user-secrets set \"EmailOptions:EmailSenderName\" \"CleanArch\"

dotnet user-secrets set \"ProductOptions:Name\" \"CleanArch\"

dotnet user-secrets set \"ProductOptions:WebSite\"
\"https://example.local\"

dotnet user-secrets set \"ProductOptions:SupportEmail\"
\"support@example.local\"

dotnet user-secrets set \"ProductOptions:FrontendBaseUrl\"
\"https://app.example.local\"

dotnet user-secrets set \"SignupOtpOptions:OtpCodeDigits\" \"6\"

dotnet user-secrets set \"SignupOtpOptions:OtpWindowMinutes\" \"10\"

dotnet user-secrets set \"SignupOtpOptions:OtpMaxAttempts\" \"5\"

dotnet user-secrets set \"Otel:Endpoint\" \"http://localhost:4317\"

dotnet user-secrets set \"Otel:Sampling\" \"1.0\"

You can also provide the same values with environment variables using
double underscore, for example:\
DbOptions\_\_ConnectionString=\"\...\".

**Running locally**

**Option A --- Use your local Postgres**

1.  Set DbOptions:ConnectionString via User Secrets or ENV.

2.  Build and run:

3.  dotnet build

4.  dotnet run -p src/CleanArch.Api

5.  Migrations run at startup, then seed as configured.

6.  Open Swagger at http://localhost:\<port\>/swagger.

**Option B --- Quick Postgres with Docker**

docker run \--name pg-cleanarch \\

-e POSTGRES_PASSWORD=postgres \\

-e POSTGRES_USER=postgres \\

-e POSTGRES_DB=cleanarch \\

-p 5432:5432 -d postgres:15-alpine

\# Update DbOptions:ConnectionString accordingly and run the API.

SMTP is not bundled. Use a dev SMTP like Mailpit or a real provider to
view emails. The included E2E test does not require SMTP.

**Health endpoints**

-   GET /health/live returns process liveness.

-   GET /health/ready checks the **DB** and any additional checks you
    enable.\
    Returns compact JSON:

-   {

-   \"status\": \"Healthy\",

-   \"checks\": \[

-   { \"name\": \"self\", \"status\": \"Healthy\", \"error\": null,
    \"durationMs\": 0 },

-   { \"name\": \"db\", \"status\": \"Healthy\", \"error\": null,
    \"durationMs\": 12 }

-   \]

-   }

**Observability stack (optional)**

A ready-to-run dev stack lives in /observability:

-   **OpenTelemetry Collector** listening on :4317

-   **Tempo** for traces (queried by Grafana)

-   **Prometheus** for metrics

-   **Grafana** UI at :3000

**Start the stack**

cd observability

docker compose up -d

-   Grafana → http://localhost:3000 (default admin/admin)

-   Prometheus → http://localhost:9090

Ensure your API points to Otel:Endpoint = http://localhost:4317, then
call the API a few times.

**Explore traces in Grafana**

-   **Explore** → datasource: **Tempo**

-   TraceQL examples:

-   { service.name = \"CleanArch.Api\" }

-   { name = \"POST /v1/auth/register\" }

-   { status = \"error\" }

You should see a root span for the HTTP request with **EF Core** child
spans.

**Explore metrics in Grafana**

-   **Explore** → datasource: **Prometheus**

-   Useful queries:

    -   Requests per second:

    -   sum(rate(http_server_request_duration_count\[1m\])) by
        (http_route)

    -   p95 latency:

    -   histogram_quantile(0.95,
        sum(rate(http_server_request_duration_bucket\[5m\])) by (le,
        http_route))

**HTTP API v1**

Base path: /v1\
All endpoints use JSON.

**POST /auth/register**

Creates a user and enqueues an OTP issuance message.

**Headers**

-   Content-Type: application/json

-   Accept-Language: en (optional, template selection or localization)

**Body**

{

\"email\": \"john@example.com\",

\"password\": \"P@ssw0rd!\",

\"firstName\": \"John\",

\"lastName\": \"Doe\",

\"language\": \"en\"

}

**Responses**

-   201 Created on success

-   On success: Identity user persisted and an outbox message written
    (OtpCodeIssued)

**POST /auth/otp/verify**

Verifies an OTP challenge. The endpoint **always returns 200** and
encodes the outcome in the body.

**Headers**

-   Content-Type: application/json

**Body**

{

\"challengeId\": \"1d2c7a6d-2d40-4e3b-a8ed-7d2c0b0e0b6a\",

\"code\": \"123456\"

}

**Response 200 OK**

{

\"success\": true,

\"purpose\": \"signup\",

\"message\": \"Email confirmed.\",

\"resetSessionId\": null,

\"resetSessionExpiresInSeconds\": null,

\"invitationId\": null

}

**Failure example (wrong code)**

{

\"success\": false,

\"purpose\": \"signup\",

\"message\": \"Invalid code. Attempts left: 4\",

\"resetSessionId\": null,

\"resetSessionExpiresInSeconds\": null,

\"invitationId\": null

}

Links embedded in emails use ProductOptions:FrontendBaseUrl. The actual
path and query parameters are up to your frontend.

**Testing**

**Requirements**

-   **Docker engine** available for Testcontainers

    -   Windows: Docker Desktop (WSL2 or Hyper-V backend)

    -   macOS: Docker Desktop or Colima

    -   Linux: Docker Engine

**Run tests**

dotnet test tests/CleanArch.Api.IntegrationTests -v n

**What the included E2E test proves**

-   POST /v1/auth/register returns 201

-   Identity row exists in identity.asp_net_users

-   Outbox row created in identity.outbox_messages with OTP payload

-   POST /v1/auth/otp/verify with wrong code returns 200 and { success:
    false }

-   OTP challenge attempts increase; consumed_at remains null

The test disables the outbox worker so messages remain available for
assertions and runs **migrations** before the request.

**Extending the starter**

**Add a new feature (vertical slice)**

1.  **Contract**: request/response DTOs in CleanArch.Api.Contracts.

2.  **Use case**: command/query and handler in CleanArch.Application.

    -   Inject ports from Application; implement adapters in
        Infrastructure.

    -   Add **validation** and **metrics** as needed.

3.  **Adapter**: EF repository or external client in
    CleanArch.Infrastructure.

4.  **Endpoint**: controller action in CleanArch.Api invoking the
    handler via the in-process bus.

5.  **Outbox**: publish integration events from the handler if external
    side effects are required.

6.  **Tracing**: ASP.NET Core spans are automatic; add custom
    ActivitySource for long operations.

7.  **Test**: add a focused E2E test for the slice's happy path.

**Add a new option**

-   Create a POCO with data annotations.

-   Bind via
    .AddOptions\<T\>().BindConfiguration(\"Section\").ValidateOnStart().

-   Provide values using User Secrets or environment variables.

**Security and operations**

-   Manage **secrets** via User Secrets or environment variables. Never
    commit secrets.

-   Avoid logging PII such as emails or tokens.

-   Use **ParentBased + TraceIdRatio** sampling in non-dev environments
    (for example 0.05 in Production).

-   Always run **migrations before seeding**; skip seeding in Production
    unless explicitly configured.

-   When scaling, split the outbox worker into a separate
    CleanArch.Worker host without changing the application logic.

**Troubleshooting**

-   **No traces in Grafana**: check Otel:Endpoint =
    http://localhost:4317 and Sampling = 1.0. Generate traffic.

-   **No EF spans**: ensure
    OpenTelemetry.Instrumentation.EntityFrameworkCore is installed and
    AddEntityFrameworkCoreInstrumentation() is enabled.

-   **Prometheus empty**: open http://localhost:9090/targets and ensure
    otel-collector is UP, then generate traffic.

-   **Port conflicts**: only the **collector** binds 4317 on the host;
    Tempo exposes **only 3200**.

-   **Docker on Windows**: confirm your backend (WSL2 or Hyper-V) is
    healthy. docker run \--rm hello-world should succeed.

**License and credit**

MIT (or your preferred license).\
Built for teams that want a **boringly-reliable** .NET foundation to
ship production-ready features **fast**.

**Quickstart TL;DR**

\# 1) Start Postgres (or use your existing one)

docker run \--name pg -e POSTGRES_PASSWORD=postgres -e
POSTGRES_USER=postgres -e POSTGRES_DB=cleanarch -p 5432:5432 -d
postgres:15-alpine

\# 2) Configure secrets (from CleanArch.Api folder)

dotnet user-secrets set \"DbOptions:ConnectionString\"
\"Host=localhost;Port=5432;Database=cleanarch;Username=postgres;Password=postgres\"

dotnet user-secrets set \"DbOptions:DatabaseType\" \"Postgres\"

dotnet user-secrets set \"ProductOptions:Name\" \"CleanArch\"

dotnet user-secrets set \"ProductOptions:WebSite\"
\"https://example.local\"

dotnet user-secrets set \"ProductOptions:SupportEmail\"
\"support@example.local\"

dotnet user-secrets set \"ProductOptions:FrontendBaseUrl\"
\"https://app.example.local\"

dotnet user-secrets set \"SignupOtpOptions:OtpCodeDigits\" \"6\"

dotnet user-secrets set \"SignupOtpOptions:OtpWindowMinutes\" \"10\"

dotnet user-secrets set \"SignupOtpOptions:OtpMaxAttempts\" \"5\"

dotnet user-secrets set \"Otel:Endpoint\" \"http://localhost:4317\"

dotnet user-secrets set \"Otel:Sampling\" \"1.0\"

\# 3) Run API

dotnet run -p src/CleanArch.Api

\# 4) Optional: run observability stack

cd observability && docker compose up -d

\# Grafana http://localhost:3000, Prometheus http://localhost:9090

\# 5) Run tests

dotnet test tests/CleanArch.Api.IntegrationTests -v n
