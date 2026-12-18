namespace OnlineCodingCompetition.Web.Tests;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineCodingCompetition.Data;

/// <summary>
/// Пуска цялото приложение в паметта: истинските контролери, услуги, Identity и проверката,
/// но с база SQLite в паметта вместо SQL Server. Демо данните се зареждат при старта.
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string DemoPassword = "Demo-Pass-2026";

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public TestWebApplicationFactory()
    {
        this.connection.Open();
        this.ClientOptions.BaseAddress = new Uri("https://localhost");
    }

    /// <summary>Клиент през https: бисквитката за вход е Secure и не се изпраща по http.</summary>
    public HttpClient CreateHttpsClient(bool allowAutoRedirect = true) =>
        this.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = allowAutoRedirect,
        });

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Добавят се последни, затова са с предимство пред appsettings.json.
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Seeding:Enabled"] = "true",
            ["Seeding:DemoPassword"] = DemoPassword,
            ["Judge:PollIntervalMs"] = "100",
            ["Logging:LogLevel:Default"] = "Warning",
            ["Logging:LogLevel:Microsoft.EntityFrameworkCore"] = "Error",
        }));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(this.connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            this.connection.Dispose();
        }
    }
}
