namespace NetworkAnalyzer.Models;

/// <summary>
/// Модель данных сетевого интерфейса.
/// </summary>
public class NetworkInterfaceInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IpAddress { get; set; } = "IPv4 не назначен";
    public string SubnetMask { get; set; } = "—";
    public string MacAddress { get; set; } = "—";
    public string Status { get; set; } = "—";
    public string Speed { get; set; } = "—";
    public string InterfaceType { get; set; } = "—";

    public override string ToString() => $"{Name} ({Description})";
}
