using Afrishop.Payments.Countries;
using Grand.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Afrishop.Payments.Infrastructure;

/// <summary>
///     Services the storefront needs whether or not a gateway plugin is installed.
/// </summary>
public class StartupApplication : IStartupApplication
{
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IBuyerCountryService, BuyerCountryService>();
        services.AddHostedService<PaymentAttemptIndexes>();
    }

    public int Priority => 10;

    public void Configure(WebApplication application, IWebHostEnvironment webHostEnvironment)
    {
    }

    public bool BeforeConfigure => false;
}
