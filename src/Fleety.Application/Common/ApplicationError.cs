namespace Fleety.Application.Common;

public sealed record ApplicationError(string Code, string Message)
{
    public static ApplicationError Validation(string message) => new("validation_error", message);

    public static ApplicationError Conflict(string message) => new("conflict", message);

    public static ApplicationError NotFound(string message) => new("not_found", message);

    public static ApplicationError Forbidden(string message) => new("forbidden", message);
}
