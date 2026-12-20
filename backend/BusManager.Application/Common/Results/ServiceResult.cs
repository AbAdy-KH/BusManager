namespace BusManager.Application.Common.Results;

public enum ServiceResultStatus
{
    Success,
    NotFound,
    Forbidden,
    Conflict,
    ValidationError
}

public record ServiceResult(
    ServiceResultStatus Status,
    string? Message = null)
{
    public bool Succeeded => Status == ServiceResultStatus.Success;

    public static ServiceResult Ok(string? message = null) =>
        new(ServiceResultStatus.Success, message);

    public static ServiceResult FailNotFound(string message = "Resource not found.") =>
        new(ServiceResultStatus.NotFound, message);

    public static ServiceResult FailForbidden(string message = "You are not authorized to perform this action.") =>
        new(ServiceResultStatus.Forbidden, message);

    public static ServiceResult FailConflict(string message) =>
        new(ServiceResultStatus.Conflict, message);

    public static ServiceResult FailValidation(string message) =>
        new(ServiceResultStatus.ValidationError, message);
}

public record ServiceResult<T>(
    ServiceResultStatus Status,
    T? Data = default,
    string? Message = null)
{
    public bool Succeeded => Status == ServiceResultStatus.Success;

    public static ServiceResult<T> Ok(T data, string? message = null) =>
        new(ServiceResultStatus.Success, data, message);

    public static ServiceResult<T> FailNotFound(string message = "Resource not found.") =>
        new(ServiceResultStatus.NotFound, default, message);

    public static ServiceResult<T> FailForbidden(string message = "You are not authorized to perform this action.") =>
        new(ServiceResultStatus.Forbidden, default, message);

    public static ServiceResult<T> FailConflict(string message) =>
        new(ServiceResultStatus.Conflict, default, message);

    public static ServiceResult<T> FailValidation(string message) =>
        new(ServiceResultStatus.ValidationError, default, message);
}
