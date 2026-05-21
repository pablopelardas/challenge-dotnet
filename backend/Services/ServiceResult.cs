namespace TurnosMedicos.Services;

public record ServiceResult<T>(bool Success, T? Value, string? Error, int StatusCode)
{
    public static ServiceResult<T> Ok(T value) => new(true, value, null, 200);
    public static ServiceResult<T> Fail(string error, int statusCode) => new(false, default, error, statusCode);
}
