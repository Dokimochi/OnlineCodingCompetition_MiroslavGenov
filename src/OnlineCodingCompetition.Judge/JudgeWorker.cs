namespace OnlineCodingCompetition.Judge;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Enums;

/// <summary>
/// Фонова услуга: взима най-старото решение от опашката и го проверява.
/// Решенията се проверяват едно по едно, затова не си пречат за процесора и паметта.
/// </summary>
public class JudgeWorker : BackgroundService
{
    private readonly IServiceScopeFactory scopeFactory;
    private readonly JudgeOptions options;
    private readonly ILogger<JudgeWorker> logger;

    public JudgeWorker(IServiceScopeFactory scopeFactory, IOptions<JudgeOptions> options, ILogger<JudgeWorker> logger)
    {
        this.scopeFactory = scopeFactory;
        this.options = options.Value;
        this.logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!this.options.Enabled)
        {
            this.logger.LogInformation("Автоматичната проверка е изключена (Judge:Enabled = false).");
            return;
        }

        await this.RequeueInterruptedAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            int? submissionId = null;
            try
            {
                using var scope = this.scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                submissionId = await dbContext.Submissions
                    .Where(s => s.Status == SubmissionStatus.Queued)
                    .OrderBy(s => s.SubmittedOn).ThenBy(s => s.Id)
                    .Select(s => (int?)s.Id)
                    .FirstOrDefaultAsync(stoppingToken);

                if (submissionId == null)
                {
                    await Task.Delay(this.options.PollIntervalMs, stoppingToken);
                    continue;
                }

                await scope.ServiceProvider.GetRequiredService<SubmissionJudge>().JudgeAsync(submissionId.Value, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "Грешка в опашката за проверка (решение {SubmissionId}).", submissionId);
                await this.MarkAsSystemErrorAsync(submissionId);
                await Task.Delay(this.options.PollIntervalMs, stoppingToken);
            }
        }
    }

    /// <summary>Решенията, чиято проверка е прекъсната (напр. при рестарт), се връщат в опашката.</summary>
    private async Task RequeueInterruptedAsync(CancellationToken cancellationToken)
    {
        using var scope = this.scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Submissions
            .Where(s => s.Status == SubmissionStatus.Running)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SubmissionStatus.Queued), cancellationToken);
    }

    /// <summary>Решение, което предизвиква грешка, не остава в опашката, за да не я блокира.</summary>
    private async Task MarkAsSystemErrorAsync(int? submissionId)
    {
        if (submissionId == null)
        {
            return;
        }

        try
        {
            using var scope = this.scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await dbContext.Submissions
                .Where(s => s.Id == submissionId && (s.Status == SubmissionStatus.Queued || s.Status == SubmissionStatus.Running))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, SubmissionStatus.SystemError));
        }
        catch (Exception ex)
        {
            this.logger.LogError(ex, "Решение {SubmissionId} не можа да се отбележи като системна грешка.", submissionId);
        }
    }
}
