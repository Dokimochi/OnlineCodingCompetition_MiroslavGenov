namespace OnlineCodingCompetition.Services;

using Microsoft.Extensions.DependencyInjection;
using OnlineCodingCompetition.Services.Common;
using OnlineCodingCompetition.Services.Contests;
using OnlineCodingCompetition.Services.Notifications;
using OnlineCodingCompetition.Services.Problems;
using OnlineCodingCompetition.Services.Ranking;
using OnlineCodingCompetition.Services.Submissions;
using OnlineCodingCompetition.Services.Users;

public static class ServiceCollectionExtensions
{
    /// <summary>Регистрира услугите от слоя с бизнес логиката.</summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        services.AddScoped<IContestsService, ContestsService>();
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<IProblemsService, ProblemsService>();
        services.AddScoped<ISubmissionsService, SubmissionsService>();
        services.AddScoped<INotificationsService, NotificationsService>();
        services.AddScoped<IUsersService, UsersService>();

        services.AddSingleton<IScoringStrategy, IoiScoringStrategy>();
        services.AddSingleton<IScoringStrategy, IcpcScoringStrategy>();
        services.AddSingleton<ScoringStrategyFactory>();
        services.AddScoped<IRankingService, RankingService>();

        return services;
    }
}
