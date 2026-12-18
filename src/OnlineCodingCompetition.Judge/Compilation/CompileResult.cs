namespace OnlineCodingCompetition.Judge.Compilation;

/// <summary>Резултат от компилирането.</summary>
/// <param name="Succeeded">Кодът е компилиран.</param>
/// <param name="Output">Съобщенията на компилатора.</param>
/// <param name="SystemFailure">Грешката е в сървъра (напр. липсва компилатор), а не в кода на участника.</param>
public record CompileResult(bool Succeeded, string Output, bool SystemFailure = false)
{
    public static CompileResult Success(string output = "") => new(true, output);
}
