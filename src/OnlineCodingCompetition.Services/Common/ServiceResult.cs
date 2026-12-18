namespace OnlineCodingCompetition.Services.Common;

public enum ServiceErrorKind
{
    None,
    NotFound,
    Forbidden,
    Validation,
}

/// <summary>Резултат от операция в бизнес логиката: успех или грешка с обяснение за потребителя.</summary>
public class ServiceResult
{
    protected ServiceResult(ServiceErrorKind errorKind, string? error)
    {
        this.ErrorKind = errorKind;
        this.Error = error;
    }

    public ServiceErrorKind ErrorKind { get; }

    public string? Error { get; }

    public bool Succeeded => this.ErrorKind == ServiceErrorKind.None;

    public static ServiceResult Success() => new(ServiceErrorKind.None, null);

    public static ServiceResult NotFound(string error = "Не е намерено.") => new(ServiceErrorKind.NotFound, error);

    public static ServiceResult Forbidden(string error = "Нямате права за това действие.") => new(ServiceErrorKind.Forbidden, error);

    public static ServiceResult Invalid(string error) => new(ServiceErrorKind.Validation, error);
}

public class ServiceResult<T> : ServiceResult
{
    private ServiceResult(ServiceErrorKind errorKind, string? error, T? value)
        : base(errorKind, error)
    {
        this.Value = value;
    }

    public T? Value { get; }

    public static ServiceResult<T> Success(T value) => new(ServiceErrorKind.None, null, value);

    public static new ServiceResult<T> NotFound(string error = "Не е намерено.") => new(ServiceErrorKind.NotFound, error, default);

    public static new ServiceResult<T> Forbidden(string error = "Нямате права за това действие.") => new(ServiceErrorKind.Forbidden, error, default);

    public static new ServiceResult<T> Invalid(string error) => new(ServiceErrorKind.Validation, error, default);

    /// <summary>Пренася грешката от друг резултат.</summary>
    public static ServiceResult<T> From(ServiceResult failed) => new(failed.ErrorKind, failed.Error, default);
}
