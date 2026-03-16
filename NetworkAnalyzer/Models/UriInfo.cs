namespace NetworkAnalyzer.Models;

/// <summary>
/// Результат разбора URI на компоненты.
/// </summary>
public class UriInfo
{
    public string Scheme { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string Path { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public string Fragment { get; set; } = string.Empty;
}
