using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace SubmittalTracker.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Logs SQL commands at Debug level. Enabled only in Development via configuration.
/// Does not log parameter values (may contain business data).
/// </summary>
public sealed class LoggingInterceptor : DbCommandInterceptor
{
    private readonly ILogger<LoggingInterceptor> _logger;

    public LoggingInterceptor(ILogger<LoggingInterceptor> logger) => _logger = logger;

    public override InterceptionResult<System.Data.Common.DbDataReader> ReaderExecuting(
        System.Data.Common.DbCommand command,
        CommandEventData eventData,
        InterceptionResult<System.Data.Common.DbDataReader> result)
    {
        LogCommand(command, eventData);
        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
        System.Data.Common.DbCommand command,
        CommandEventData eventData,
        InterceptionResult<System.Data.Common.DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        LogCommand(command, eventData);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void LogCommand(System.Data.Common.DbCommand command, CommandEventData eventData)
    {
        if (!_logger.IsEnabled(LogLevel.Debug)) return;
        // Log command text but not parameters (may contain business data)
        _logger.LogDebug("EF SQL ({CommandId}): {CommandText}",
            eventData.CommandId,
            command.CommandText);
    }
}