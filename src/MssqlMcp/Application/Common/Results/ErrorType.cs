namespace MssqlMcp.Application.Common.Results;

internal enum ErrorType
{
    Validation,
    NotFound,
    Forbidden,
    Timeout,
    Unavailable,
    Unexpected,
}
