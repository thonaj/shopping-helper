using System.Collections.Concurrent;

namespace ShoppingHelper.Api.Services.Scraping;

/// <summary>
/// Thread-safe logger for scraping operations.
/// Stores log entries that can be streamed to the frontend via SSE,
/// and also writes to a rotating log file on disk.
/// </summary>
public class ScrapeLogger
{
    private readonly ConcurrentQueue<ScrapeLogEntry> _logs = new();
    private readonly int _maxEntries = 1000;
    private readonly string _logDirectory;
    private readonly object _fileLock = new();
    private string? _currentLogFile;

    public ScrapeLogger()
    {
        _logDirectory = Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory,
            "..", "..", "..", "..", "scrape-logs");

        // Fall back to temp if project root not available
        if (!Directory.Exists(_logDirectory))
        {
            _logDirectory = Path.Combine(
                Path.GetTempPath(),
                "ShoppingHelper",
                "scrape-logs");
        }

        Directory.CreateDirectory(_logDirectory);
    }

    public string GetLogDirectory() => _logDirectory;

    public void Log(string level, string store, string category, string message)
    {
        var entry = new ScrapeLogEntry
        {
            Timestamp = DateTime.UtcNow,
            Level = level,
            Store = store,
            Category = category,
            Message = message
        };

        _logs.Enqueue(entry);

        // Trim old entries
        while (_logs.Count > _maxEntries)
        {
            _logs.TryDequeue(out _);
        }

        // Write to file
        WriteToFile(entry);
    }

    public void Info(string store, string category, string message) =>
        Log("INFO", store, category, message);

    public void Warn(string store, string category, string message) =>
        Log("WARN", store, category, message);

    public void Error(string store, string category, string message) =>
        Log("ERROR", store, category, message);

    public void Success(string store, string category, string message) =>
        Log("SUCCESS", store, category, message);

    public void ProductFound(string store, string productName, decimal price) =>
        Log("PRODUCT", store, "", $"{productName} - ${price:F2}");

    public void Debug(string store, string category, string message) =>
        Log("DEBUG", store, category, message);

    public List<ScrapeLogEntry> GetRecentLogs(int count = 200)
    {
        return _logs.Reverse().Take(count).Reverse().ToList();
    }

    public void Clear()
    {
        _logs.Clear();
    }

    private void WriteToFile(ScrapeLogEntry entry)
    {
        lock (_fileLock)
        {
            try
            {
                // Rotate log file daily
                var dateStr = DateTime.UtcNow.ToString("yyyy-MM-dd");
                var logFile = Path.Combine(_logDirectory, $"scrape-{dateStr}.log");

                if (_currentLogFile != logFile)
                {
                    _currentLogFile = logFile;
                    // Write header for new file
                    File.AppendAllText(logFile,
                        $"=== Scrape Log Started at {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC ===\n");
                }

                var timestamp = entry.Timestamp.ToString("HH:mm:ss.fff");
                var store = string.IsNullOrEmpty(entry.Store) ? "" : $"[{entry.Store}]";
                var category = string.IsNullOrEmpty(entry.Category) ? "" : $"({entry.Category})";
                var line = $"{timestamp} [{entry.Level,-7}] {store}{category} {entry.Message}\n";

                File.AppendAllText(logFile, line);
            }
            catch
            {
                // Best effort file logging
            }
        }
    }

    /// <summary>
    /// Gets the path to the current log file.
    /// </summary>
    public string? GetCurrentLogFilePath()
    {
        lock (_fileLock)
        {
            return _currentLogFile;
        }
    }

    /// <summary>
    /// Reads the full content of the current log file.
    /// </summary>
    public string ReadLogFile()
    {
        lock (_fileLock)
        {
            if (_currentLogFile != null && File.Exists(_currentLogFile))
            {
                return File.ReadAllText(_currentLogFile);
            }
            return "No log file available.";
        }
    }
}

public class ScrapeLogEntry
{
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "INFO";
    public string Store { get; set; } = "";
    public string Category { get; set; } = "";
    public string Message { get; set; } = "";
}
