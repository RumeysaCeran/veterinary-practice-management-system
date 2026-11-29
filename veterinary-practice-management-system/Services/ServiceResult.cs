namespace VeterinaryPracticeManagementSystem.Services;

/// <summary>İş kuralı başarısızlıklarının kategori bilgisini taşır.</summary>
public enum ServiceErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Forbidden = 4
}

/// <summary>Servis katmanı işlemlerinin standart dönüş modeli.</summary>
public class ServiceResult
{
    public bool Succeeded { get; protected init; }
    public string? ErrorMessage { get; protected init; }
    public ServiceErrorType ErrorType { get; protected init; }

    public static ServiceResult Ok() => new()
    {
        Succeeded = true,
        ErrorType = ServiceErrorType.None
    };

    public static ServiceResult Fail(string message, ServiceErrorType errorType = ServiceErrorType.Validation) => new()
    {
        Succeeded = false,
        ErrorMessage = message,
        ErrorType = errorType
    };

    public static ServiceResult NotFound(string message) => Fail(message, ServiceErrorType.NotFound);
    public static ServiceResult Conflict(string message) => Fail(message, ServiceErrorType.Conflict);
    public static ServiceResult Forbidden(string message) => Fail(message, ServiceErrorType.Forbidden);
}

/// <summary>Veri döndüren servis katmanı işlemleri için jenerik dönüş modeli.</summary>
public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private init; }

    public static ServiceResult<T> Ok(T data) => new()
    {
        Succeeded = true,
        ErrorType = ServiceErrorType.None,
        Data = data
    };

    public new static ServiceResult<T> Fail(string message, ServiceErrorType errorType = ServiceErrorType.Validation) => new()
    {
        Succeeded = false,
        ErrorMessage = message,
        ErrorType = errorType
    };

    public new static ServiceResult<T> NotFound(string message) => Fail(message, ServiceErrorType.NotFound);
    public new static ServiceResult<T> Conflict(string message) => Fail(message, ServiceErrorType.Conflict);
    public new static ServiceResult<T> Forbidden(string message) => Fail(message, ServiceErrorType.Forbidden);
}
