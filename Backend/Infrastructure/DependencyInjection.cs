using Infrastructure.Data;
using Infrastructure.Email;
using Infrastructure.Background;
using Infrastructure.Identity;
using Infrastructure.Messaging;
using Infrastructure.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MediatR;
using Service.Features.Orders.Events;
using Service.Interfaces;





namespace Infrastructure
{
    public  static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration,
            IHostEnvironment environment)
        {
            services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection"),
            b => b.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

            services.AddDataProtection();

            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 3;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

            })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            services.AddScoped<IUnitOfWork, Infrastructure.UnitOfWork.UnitOfWork>();
            services.AddScoped<IIdentityService, IdentityService>();

            services.AddOptions<JwtSettings>()
                .Bind(configuration.GetSection(JwtSettings.SectionName))
                .Validate(settings => !string.IsNullOrWhiteSpace(settings.SecretKey) && settings.SecretKey.Length >= 32,
                    "Jwt:SecretKey must be configured with at least 32 characters.")
                .Validate(settings => !string.IsNullOrWhiteSpace(settings.Issuer),
                    "Jwt:Issuer must be configured.")
                .Validate(settings => !string.IsNullOrWhiteSpace(settings.Audience),
                    "Jwt:Audience must be configured.")
                .Validate(settings => settings.AccessTokenMinutes > 0,
                    "Jwt:AccessTokenMinutes must be greater than zero.")
                .ValidateOnStart();
            services.AddSingleton<IJwtTokenService, JwtTokenService>();

            services.AddScoped<IUserLookupService, UserLookupService>();

            services.AddScoped<IProfileService, ProfileService>();


            services.AddOptions<FrontendSettings>()
                .Bind(configuration.GetSection(FrontendSettings.SectionName))
                .Configure(options =>
                {
                    if (environment.IsDevelopment() && string.IsNullOrWhiteSpace(options.BaseUrl))
                        options.BaseUrl = "http://localhost:4200";
                });

            services.AddSingleton<BackgroundJobQueue>();
            services.AddHostedService<BackgroundJobWorker>();

            var emailProvider = configuration["Email:Provider"] ?? "Console";

            if (emailProvider.Equals("Smtp", StringComparison.OrdinalIgnoreCase))
            {
                services.AddOptions<SmtpSettings>()
                    .Bind(configuration.GetSection(SmtpSettings.SectionName))
                    .ValidateDataAnnotations()
                    .ValidateOnStart();                       // fail at startup if a required value is missing

                services.AddKeyedScoped<IEmailService, SmtpEmailService>(EmailSenderKey.Value);
            }
            else if (emailProvider.Equals("Console", StringComparison.OrdinalIgnoreCase))
            {
                services.AddKeyedScoped<IEmailService, ConsoleEmailService>(EmailSenderKey.Value);
            }
            else
            {
                throw new InvalidOperationException($"Unknown Email:Provider '{emailProvider}'. Use 'Console' or 'Smtp'.");
            }
            services.AddScoped<IEmailService, QueuedEmailService>();

            var messagingProvider = configuration["Messaging:Provider"] ?? "Console";
            if (messagingProvider.Equals("Twilio", StringComparison.OrdinalIgnoreCase))
            {
                services.AddOptions<TwilioSettings>()
                    .Bind(configuration.GetSection(TwilioSettings.SectionName))
                    .ValidateDataAnnotations()
                    .ValidateOnStart();

                services.AddHttpClient<TwilioMessageSender>(client =>
                {
                    client.BaseAddress = new Uri("https://api.twilio.com/");
                    client.Timeout = TimeSpan.FromSeconds(15);
                });
                services.AddKeyedTransient<IMessageSender>(MessageSenderKey.Value,
                    (provider, _) => provider.GetRequiredService<TwilioMessageSender>());
            }
            else if (messagingProvider.Equals("Console", StringComparison.OrdinalIgnoreCase))
            {
                services.AddKeyedScoped<IMessageSender, ConsoleMessageSender>(MessageSenderKey.Value);
            }
            else
            {
                throw new InvalidOperationException($"Unknown Messaging:Provider '{messagingProvider}'. Use 'Console' or 'Twilio'.");
            }
            services.AddScoped<IMessageSender, QueuedMessageSender>();

            services.AddTransient<INotificationHandler<OrderPlacedEvent>, CustomerEmailHandler>();
            services.AddTransient<INotificationHandler<OrderPlacedEvent>, CustomerMessageHandler>();
            services.AddTransient<INotificationHandler<OrderPlacedEvent>, AdminNotificationHandler>();
            services.AddTransient<INotificationHandler<OrderStatusChangedEvent>, CustomerEmailHandler>();
            services.AddTransient<INotificationHandler<OrderStatusChangedEvent>, CustomerMessageHandler>();

            services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(24));

            return services;
        }

    }
}
