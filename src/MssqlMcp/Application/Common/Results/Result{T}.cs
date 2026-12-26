using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace MssqlMcp.Application.Common.Results;

internal sealed record Result<T> : Result
    where T : notnull
{
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public override bool IsSuccess => base.IsSuccess;

    [MemberNotNullWhen(false, nameof(Value))]
    [MemberNotNullWhen(true, nameof(Error))]
    public new bool IsFailure => base.IsFailure;

    public new Error? Error => base.Error;

    public T? Value => IsSuccess
                ? field
                : throw new InvalidOperationException("No se puede leer el valor de un resultado fallido.");

    private Result(T? value, Error? error)
        : base(error)
    {
        Value = value;
    }

    public static new Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(value, error: null);
    }

    public static new Result<T> Failure(Error error)
    {
        return new Result<T>(value: default, error);
    }

    public static implicit operator Result<T>(T value)
    {
        return Success(value);
    }

    public static implicit operator Result<T>(Error error)
    {
        return Failure(error);
    }

    /// <summary>
    /// El PrintMembers generado leería Value, que lanza excepción en un resultado fallido.
    /// </summary>
    protected override bool PrintMembers(StringBuilder builder)
    {
        if (IsSuccess)
        {
            builder.Append("Value = ").Append(Value);
        }
        else
        {
            builder.Append("Error = ").Append(Error);
        }

        return true;
    }
}
