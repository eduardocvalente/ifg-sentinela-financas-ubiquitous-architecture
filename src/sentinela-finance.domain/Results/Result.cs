namespace Sentinela.Finance.Domain.Results;

public sealed class Result<T>
{
    public T?          Value     { get; }
    public DomainError? Error    { get; }
    public bool        IsSuccess => Error is null;
    public bool        IsFailure => !IsSuccess;

    private Result(T value)           { Value = value; }
    private Result(DomainError error) { Error = error; }

    public static Result<T> Ok(T value)         => new(value);
    public static Result<T> Fail(DomainError e) => new(e);

    public Result<TOut> Map<TOut>(Func<T, TOut> fn)
        => IsSuccess ? Result<TOut>.Ok(fn(Value!)) : Result<TOut>.Fail(Error!);

    public async Task<Result<TOut>> BindAsync<TOut>(Func<T, Task<Result<TOut>>> fn)
        => IsSuccess ? await fn(Value!) : Result<TOut>.Fail(Error!);
}

public sealed class Result
{
    public DomainError? Error     { get; }
    public bool         IsSuccess => Error is null;
    public bool         IsFailure => !IsSuccess;

    private Result() { }
    private Result(DomainError error) { Error = error; }

    public static Result Ok()                => new();
    public static Result Fail(DomainError e) => new(e);
}
