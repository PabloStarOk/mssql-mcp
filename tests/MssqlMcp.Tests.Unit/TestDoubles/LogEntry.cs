using Microsoft.Extensions.Logging;

namespace MssqlMcp.Tests.Unit.TestDoubles;

internal sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);
