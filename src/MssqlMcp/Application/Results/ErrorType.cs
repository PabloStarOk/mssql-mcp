namespace MssqlMcp.Application.Results;

internal enum ErrorType
{
    Validation,
    NotFound,
    Forbidden,
    Timeout,
    Unavailable,
    Unexpected,
}
