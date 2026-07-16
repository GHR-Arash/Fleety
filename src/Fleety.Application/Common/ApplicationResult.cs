namespace Fleety.Application.Common;

public sealed class ApplicationResult<T>
{
    private readonly T? value;

    private ApplicationResult(T? value, ApplicationError? error)
    {
        this.value = value;
        Error = error;
    }

    public bool IsSuccess => Error is null;

    public T Value => IsSuccess
        ? value!
        : throw new InvalidOperationException("Cannot read the value of a failed application result.");

    public ApplicationError? Error { get; }

    public static ApplicationResult<T> Success(T value) => new(value, null);

    public static ApplicationResult<T> Failure(ApplicationError error) => new(default, error);
}
