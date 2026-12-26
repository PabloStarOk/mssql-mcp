using System.Diagnostics.CodeAnalysis;

namespace MssqlMcp.Application.Common.Results;

internal record Result
{
    public static readonly Result Success = new Result(null);

    [MemberNotNullWhen(false, nameof(Error))]
    public virtual bool IsSuccess => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => Error is not null;

    public Error? Error { get; }

    protected Result(Error? error)
    {
        Error = error;
    }

    public static Result Failure(Error error)
    {
        return new Result(error);
    }

    public static implicit operator Result(Error error) => Failure(error);
}
