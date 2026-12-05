namespace DepositLedger.Application.Common.Models;

public class Result
{
    public bool IsSuccess { get; protected set; }

    public string? Error { get; protected set; }

    public string? ErrorCode { get; protected set; }
    protected Result()
    {
    }

    public static Result Success()
    {
        return new Result
        {
            IsSuccess = true
        };
    }

    public static Result Failure(string error, string errorCode)
    {
        return new Result
        {
            IsSuccess = false,
            Error = error,
            ErrorCode = errorCode
        };
    }
}

public class Result<T> : Result
{
    public T? Data { get; private set; }

    private Result()
    {
    }

    public static Result<T> Success(T data)
    {
        return new Result<T>
        {
            IsSuccess = true,
            Data = data
        };
    }

    public new static Result<T> Failure(
        string error,
        string errorCode)
    {
        return new Result<T>
        {
            IsSuccess = false,
            Error = error,
            ErrorCode = errorCode
        };
    }
}