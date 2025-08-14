namespace Application.Common;

public class Result
{
    public bool IsSuccess { get; protected set; }
    public bool IsFailure => !IsSuccess;
    public List<Error> Errors { get; protected set; } = new();

    protected Result(bool isSuccess, Error error)
    {
        IsSuccess = isSuccess;
        Errors = new List<Error> { error };
    }

    protected Result(bool isSuccess, List<Error> errors)
    {
        IsSuccess = isSuccess;
        Errors = errors;
    }

    public static Result Success() => new(true, []);
    public static Result Failure() => new(false, []);
    public static Result Failure(Error error) => new(false, error);
    public static Result Failure(List<Error> errors) => new(false, errors);
}

public class Result<T> : Result
{
    public T Data { get; private set; }

    protected Result(T data, bool isSuccess, Error error) : base(isSuccess, error)
    {
        Data = data;
    }

    protected Result(T data, bool isSuccess, List<Error> errors) : base(isSuccess, errors)
    {
        Data = data;
    }

    public static Result<T> Success(T value) => new(value, true, []);
    public static Result<T> Failure() => new(default!, false, []);
    public static new Result<T> Failure(Error error) => new(default!, false, error);
    public static new Result<T> Failure(List<Error> errors) => new(default!, false, errors);

    public Result<TResult> To<TResult>(Func<T, TResult> mapper)
    {
        if (IsFailure)
        {
            return Result<TResult>.Failure(Errors);
        }

        var mappedValue = mapper(Data);
        return Result<TResult>.Success(mappedValue);
    }

    public Result<TResult> Failure<TResult>()
    {
        if (IsSuccess)
        {
            throw new InvalidOperationException("Cannot create a failure result from a successful result.");
        }

        return Result<TResult>.Failure(Errors);
    }
}