namespace CleanArch.Api.Bootstrap;
public static class ApiConstants
{
    public const string CorsPolicy = "CorsPolicy";
    public const string RateLimitByIp = "rate-limit-by-ip";
}

public static class ApiModule
{
 // --------- Services registration ---------
    public static IServiceCollection AddApiPresentation(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        

        // Controllers + JSON + ModelState → 400 + Global exception filter
        services.AddControllers(o =>
        {
            o.Filters.Add<HttpResponseExceptionFilter>();
        })
        .ConfigureApiBehaviorOptions(api =>
        {
            api.InvalidModelStateResponseFactory = ctx =>
            {
                var errors = new SerializableError(ctx.ModelState);
                var body = new { ErrorCode = "E401", Message = "Model validation error", Errors = errors };
                return new ObjectResult(body) { StatusCode = StatusCodes.Status400BadRequest };
            };
        })
        .AddJsonOptions(opt => opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        // API Versioning
        services.AddApiVersioning(o =>
        {
            o.AssumeDefaultVersionWhenUnspecified = true;
            o.DefaultApiVersion = new ApiVersion(1, 0);
            o.ReportApiVersions = true;
        });

        
        services.AddCors(opt =>
        {
            opt.AddPolicy(ApiConstants.CorsPolicy, b =>
                b.SetIsOriginAllowed(_ => true)
                 .AllowAnyMethod()
                 .AllowAnyHeader()
                 .AllowCredentials());
        });

        // Swagger
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.EnableAnnotations();
            c.DocumentFilter<SwaggerLowerCaseRoutingFilter>();
            c.SwaggerDoc("v1", new OpenApiInfo { Title = "CleanArch Starter API", Version = "v1" });
        });

        // Rate Limiter
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(ApiConstants.RateLimitByIp, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = 6,
                        Window = TimeSpan.FromSeconds(30)
                    }));
        });

        // Forwarded headers (behind proxy)
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                               | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
            o.KnownNetworks.Clear();
            o.KnownProxies.Clear();
        });

        services.AddMemoryCache();
        return services;
    }

    // --------- Pipeline wiring (Program.cs) ---------
    public static IApplicationBuilder UseApiPresentation(this IApplicationBuilder app)
    {
        var env = app.ApplicationServices.GetRequiredService<IHostEnvironment>();
        var cfg = app.ApplicationServices.GetRequiredService<IConfiguration>();

        // Product name for Swagger UI title (fallback to a sensible default)
        var productName = cfg["Product:Name"] ?? "CleanArch Starter";

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.UseRequestLocalization();
        app.UseForwardedHeaders();
        app.UseCors(ApiConstants.CorsPolicy);
        app.UseRouting();

        app.UseAuthentication();
        app.UseAuthorization();

        app.UseRateLimiter();

        if (env.IsDevelopment())
        {
            // Custom route for swagger.json: /api/swagger/v1/swagger.json
            app.UseSwagger(c => c.RouteTemplate = "api/swagger/{documentName}/swagger.json");

            // Swagger UI with custom CSS injected
            app.UseSwaggerUI(c =>
            {
                c.RoutePrefix = ""; 
                // Point to our custom route for the OpenAPI doc
                c.SwaggerEndpoint("/api/swagger/v1/swagger.json", $"{productName} v1");

                // Nice-to-have UI tweaks
                c.DisplayRequestDuration();
                c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.List); // keep it compact
                c.DefaultModelsExpandDepth(-1); // hide schema panel by default

                // Inject your custom CSS (served from wwwroot/swagger-ui/)
                var cacheBust = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                c.InjectStylesheet($"../../swagger-ui-improved.css?v={cacheBust}");
            });
        }

        return app;
    }

    
    public static IServiceCollection AddJwtAuth(this IServiceCollection services, string issuer, string audience, string secret)
    {
        var key = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secret));

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.RequireHttpsMetadata = false;
            options.SaveToken = true;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidIssuer = issuer,
                ValidAudience = audience,
                RoleClaimType = ClaimTypes.Role,
                ClockSkew = TimeSpan.Zero
            };
        });

        services.AddAuthorization();
        return services;
    }
}
