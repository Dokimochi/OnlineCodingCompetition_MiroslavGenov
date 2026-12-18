namespace OnlineCodingCompetition.Judge;

using Microsoft.Extensions.DependencyInjection;
using OnlineCodingCompetition.Judge.Checkers;
using OnlineCodingCompetition.Judge.Compilation;
using OnlineCodingCompetition.Judge.Execution;

public static class ServiceCollectionExtensions
{
    /// <summary>Регистрира проверката. Настройките JudgeOptions се задават отделно.</summary>
    public static IServiceCollection AddJudge(this IServiceCollection services, bool runWorker = true)
    {
        services.AddSingleton<ProcessRunner>();

        services.AddSingleton<IOutputChecker, ExactChecker>();
        services.AddSingleton<IOutputChecker, TokensChecker>();
        services.AddSingleton<CheckerFactory>();

        services.AddSingleton<CommandCompiler>();
        services.AddSingleton<ICompiler, CSharpRoslynCompiler>();
        services.AddSingleton<CompilerFactory>();

        services.AddScoped<SubmissionJudge>();

        if (runWorker)
        {
            services.AddHostedService<JudgeWorker>();
        }

        return services;
    }
}
