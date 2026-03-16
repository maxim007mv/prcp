using System;

namespace NetworkAnalyzer.Models;

/// <summary>
/// Запись в истории проверенных URL.
/// </summary>
public class UrlHistoryEntry
{
    public DateTime Timestamp { get; set; }
    public string OriginalUrl { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public string LastOperation { get; set; } = string.Empty;

    public string Display => $"[{Timestamp:yyyy-MM-dd HH:mm:ss}]  {OriginalUrl}  →  {LastOperation}";
}
