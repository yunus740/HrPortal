using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using HrPortal.Services.Logging;
using HrPortal.Services.Payroll;
using HrPortal.Services.Providers;

namespace HrPortal.Services;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHrServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();

        // Resmi tatil web servisi (başka bir sağlayıcı yazarsanız burada değiştirmeniz yeterli).
        services.AddHttpClient<NagerDateHolidayProvider>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("HrPortalOdev/1.0");
        });
        services.AddTransient<IHolidayProvider>(sp => sp.GetRequiredService<NagerDateHolidayProvider>());

        services.AddScoped<LeaveService>();

        // Ek ödemeler (fazla mesai, satış primi, görev primi). Oranlar appsettings.json -> "Payroll".
        services.Configure<PayrollOptions>(configuration.GetSection("Payroll"));
        services.AddScoped<PayrollService>();

        // Log sistemi (kullanıcı ve IP bilgisini HttpContext'ten alır).
        services.AddHttpContextAccessor();
        services.AddSingleton<IAuditLogger, AuditLogger>();
        return services;
    }
}
