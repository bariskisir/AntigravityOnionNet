using System.Collections.Concurrent;
using AntigravityOnionNet.Domain.Entities;
using AntigravityOnionNet.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AntigravityOnionNet.Infrastructure.Logging
{
    public sealed class SqliteLoggerProvider : ILoggerProvider
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<string, SqliteLogger> _loggers = new();

        public SqliteLoggerProvider(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return _loggers.GetOrAdd(categoryName, name => new SqliteLogger(name, _serviceProvider));
        }

        public void Dispose()
        {
            _loggers.Clear();
        }
    }

    public sealed class SqliteLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly IServiceProvider _serviceProvider;

        public SqliteLogger(string categoryName, IServiceProvider serviceProvider)
        {
            _categoryName = categoryName;
            _serviceProvider = serviceProvider;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= LogLevel.Information;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            // Avoid logging EF Core and own logging operations to prevent recursion
            if (_categoryName.StartsWith("Microsoft.EntityFrameworkCore") ||
                _categoryName.StartsWith("AntigravityOnionNet.Infrastructure.Logging"))
            {
                return;
            }

            try
            {
                using (var scope = _serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var logEntry = new LogEntry
                    {
                        Id = Guid.NewGuid(),
                        Level = logLevel.ToString(),
                        Message = formatter(state, exception),
                        Exception = exception?.ToString(),
                        Timestamp = DateTime.UtcNow,
                        Category = _categoryName
                    };

                    context.LogEntries.Add(logEntry);
                    context.SaveChanges();
                }
            }
            catch
            {
                // Silently fail to prevent logging from crashing the application
            }
        }
    }
}
