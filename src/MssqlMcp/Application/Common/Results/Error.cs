namespace MssqlMcp.Application.Common.Results;

internal sealed record Error(ErrorType Type, string Code, string Message);
