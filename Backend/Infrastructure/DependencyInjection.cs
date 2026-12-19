using Infrastructure.Data;
using Infrastructure.Email;
using Infrastructure.Background;
using Infrastructure.Identity;
using Infrastructure.Messaging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Service.Interfaces;





namespace Infrastructure
{
    public  static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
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

            services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
            services.AddSingleton<IJwtTokenService, JwtTokenService>();

            services.AddScoped<IUserLookupService, UserLookupService>();

            services.AddScoped<IProfileService, ProfileService>();


            services.Configure<FrontendSettings>(configuration.GetSection(FrontendSettings.SectionName));

            services.AddSingleton<EmailJobQueue>();
            services.AddHostedService<EmailQueueWorker>();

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

                services.AddHttpClient<IMessageSender, TwilioMessageSender>(client =>
                {
                    client.BaseAddress = new Uri("https://api.twilio.com/");
                    client.Timeout = TimeSpan.FromSeconds(15);
                });
            }
            else if (messagingProvider.Equals("Console", StringComparison.OrdinalIgnoreCase))
            {
                services.AddScoped<IMessageSender, ConsoleMessageSender>();
            }
            else
            {
                throw new InvalidOperationException($"Unknown Messaging:Provider '{messagingProvider}'. Use 'Console' or 'Twilio'.");
            }

            services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(24));

            return services;
        }

    }
}
