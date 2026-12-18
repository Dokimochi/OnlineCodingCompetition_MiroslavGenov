namespace OnlineCodingCompetition.Judge;

/// <summary>Настройки на проверката (секция "Judge" в конфигурацията).</summary>
public class JudgeOptions
{
    public const string SectionName = "Judge";

    /// <summary>Дали фоновата проверка да работи.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>През колко милисекунди да се проверява опашката, когато е празна.</summary>
    public int PollIntervalMs { get; set; } = 1000;

    /// <summary>Папка за временните файлове. По подразбиране е временната папка на системата.</summary>
    public string? WorkDirectory { get; set; }

    /// <summary>Максимален размер на изхода на решението.</summary>
    public int OutputLimitKb { get; set; } = 1024;

    /// <summary>Максимално време за компилиране.</summary>
    public int CompileTimeLimitMs { get; set; } = 30_000;
}
