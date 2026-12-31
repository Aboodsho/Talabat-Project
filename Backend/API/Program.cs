
using API.RateLimiting;
using Infrastructure;
using Infrastructure.Identity;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Service;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;

namespace API
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Serilog
            builder.Host.UseSerilog((context, services, configuration) => configuration
                    .ReadFrom.Configuration(context.Configuration)
                    .ReadFrom.Services(services)
                    .Enrich.FromLogContext());

            // Add services to the container.

            builder.Services.AddControllers()
                .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddEndpointsApiExplorer();
            
            // authorize for swagger
            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Paste the JWT token only (no 'Bearer ' prefix)."
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                     Array.Empty<string>()
        }
    });
            });

            builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
            builder.Services.AddService();

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = 2;
            });

            //ICurrentUserService
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<ICurrentUserService, API.Services.CurrentUserService>();

            var jwt = builder.Configuration
                            .GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;

            if (string.IsNullOrWhiteSpace(jwt.SecretKey) || jwt.SecretKey.Length < 32)
                throw new InvalidOperationException("Jwt:SecretKey must be configured with at least 32 characters (use user-secrets locally or Jwt__SecretKey in production).");

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwt.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwt.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwt.SecretKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero,
                        RoleClaimType = ClaimTypes.Role
                    };
                });

            builder.Services.AddAuthorization();
            // exception handler
            builder.Services.AddExceptionHandler<API.Middleware.GlobalExceptionHandler>();
            builder.Services.AddProblemDetails();

            const string CorsPolicy = "Frontend";

            var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? (builder.Environment.IsDevelopment() ? ["http://localhost:4200"] : []);

            builder.Services.AddCors(options =>
                options.AddPolicy(CorsPolicy, policy => policy
                    .WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()));

            // with the other services (before builder.Build())
            builder.Services.AddApiRateLimiting();


            var app = builder.Build();

            if (!app.Environment.IsDevelopment() &&
                string.Equals(app.Configuration["Email:Provider"] ?? "Console", "Console", StringComparison.OrdinalIgnoreCase))
            {
                app.Logger.LogWarning(
                    "Email:Provider is missing or set to Console in {Environment}. Outbound emails will only be logged; set Email__Provider=Smtp and configure Email__Smtp__* in production.",
                    app.Environment.EnvironmentName);
            }

            app.UseForwardedHeaders();

            app.UseSerilogRequestLogging(options =>
            {
                options.MessageTemplate =
                    "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms by {UserId}";

                options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
                {
                    // MapInboundClaims = false, so the claim type is "sub"
                    var userId = httpContext.User.FindFirst("sub")?.Value ?? "anonymous";
                    diagnosticContext.Set("UserId", userId);
                };
            });

            // exception handler [IExceptionHandler]
            app.UseExceptionHandler();

            // pipeline: right AFTER UseCors, so the 429 response keeps the CORS headers
            app.UseCors(CorsPolicy);
            app.UseRateLimiter();

            // Apply additive catalog schema changes before running idempotent seeders.
            await using (var databaseScope = app.Services.CreateAsyncScope())
            {
                var database = databaseScope.ServiceProvider.GetRequiredService<AppDbContext>();
                await database.Database.MigrateAsync();
                try
                {
                    await database.Database.ExecuteSqlRawAsync(
                        "SELECT TOP (0) [Id], [NotificationChannel] FROM [AspNetUsers]");
                }
                catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number is 207 or 208)
                {
                    app.Logger.LogCritical(exception,
                        "The database schema is missing the AddNotificationChannelToUsers migration. Apply pending migrations before serving auth requests.");
                    throw;
                }
                try
                {
                    await database.Database.ExecuteSqlRawAsync(
                        "SELECT TOP (0) [Carrier], [TrackingNumber] FROM [Orders]");
                }
                catch (Microsoft.Data.SqlClient.SqlException exception) when (exception.Number is 207 or 208)
                {
                    app.Logger.LogCritical(exception,
                        "The database schema is missing the AddMissingOrderTrackingColumns migration. Apply pending migrations before serving order requests.");
                    throw;
                }
            }

            // seeding role and admin
            await IdentitySeeder.SeedRoleAsync(app.Services);
            await IdentitySeeder.SeedAdminAsync(app.Services, app.Configuration);
            await StoreCatalogSeeder.SeedAsync(app.Services);

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
               
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}


