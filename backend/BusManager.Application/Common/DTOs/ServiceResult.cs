namespace BusManager.Application.Common.DTOs
{
    public enum ServiceResultStatus
    {
        Success,
        NotFound,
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

        public static ServiceResult<T> FailConflict(string message) =>
            new(ServiceResultStatus.Conflict, default, message);

        public static ServiceResult<T> FailValidation(string message) =>
            new(ServiceResultStatus.ValidationError, default, message);
    }
}
