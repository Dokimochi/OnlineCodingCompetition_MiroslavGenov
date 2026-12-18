using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Seeding;
using OnlineCodingCompetition.Judge;
using OnlineCodingCompetition.Services;
using OnlineCodingCompetition.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Слой за данни: SQL Server + EF Core.
// Низът за връзка за сървъра се задава с User Secrets или с променлива на средата, не в хранилището.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Липсва низ за връзка 'DefaultConnection'.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Потребители и роли (ASP.NET Core Identity).
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<BulgarianIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Защитени сесийни бисквитки.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.AccessDeniedPath = "/Home/AccessDenied";
});

builder.Services.Configure<SeedingOptions>(builder.Configuration.GetSection(SeedingOptions.SectionName));

// Слой с бизнес логиката и автоматичната проверка (фонова услуга).
builder.Services.AddApplicationServices();
builder.Services.Configure<JudgeOptions>(builder.Configuration.GetSection(JudgeOptions.SectionName));
builder.Services.AddJudge();

// Кирилицата се изписва като текст, а не като &#x...; (специалните символи < > & " пак се кодират).
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(
    options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

builder.Services.AddSingleton<AppTime>();
builder.Services.AddSingleton<MarkdownRenderer>();

builder.Services.AddControllersWithViews(options =>
{
    // Всички POST заявки от формите трябва да носят anti-forgery токен.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddRazorPages();

var app = builder.Build();

await app.ApplyMigrationsAndSeedAsync();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Персонализирани страници за 404, 403 и другите кодове за грешка.
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

await app.RunAsync();

/// <summary>Нужно за интеграционните тестове (WebApplicationFactory).</summary>
public partial class Program
{
}
