namespace MssqlMcp.Application.Results;

internal sealed record Error(ErrorType Type, string Code, string Message);
