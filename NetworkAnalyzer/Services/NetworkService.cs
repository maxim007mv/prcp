using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NetworkAnalyzer.Models;

namespace NetworkAnalyzer.Services;

/// <summary>
/// Сервис для работы с сетевыми интерфейсами, Ping, DNS и анализом URL.
/// </summary>
public static class NetworkService
{
    /// <summary>
    /// Получить список всех сетевых интерфейсов с характеристиками.
    /// </summary>
    public static List<NetworkInterfaceInfo> GetAllInterfaces()
    {
        var result = new List<NetworkInterfaceInfo>();

        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            var info = new NetworkInterfaceInfo
            {
                Name = ni.Name,
                Description = ni.Description,
                MacAddress = FormatMac(ni.GetPhysicalAddress(), ni.Name),
                Status = ni.OperationalStatus.ToString(),
                Speed = FormatSpeed(ni.Speed, ni.OperationalStatus),
                InterfaceType = InferInterfaceType(ni)
            };

            // Ищем IPv4-адрес
            try
            {
                var ipProps = ni.GetIPProperties();
                var unicast = ipProps.UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork);

                if (unicast != null)
                {
                    info.IpAddress = unicast.Address.ToString();
                    info.SubnetMask = unicast.IPv4Mask?.ToString() ?? "—";
                }
            }
            catch
            {
                // Некоторые интерфейсы могут не поддерживать GetIPProperties
            }

            result.Add(info);
        }

        return result;
    }

    /// <summary>
    /// Разобрать URL на компоненты через System.Uri.
    /// </summary>
    public static UriInfo ParseUri(string url)
    {
        if (!TryCreateAbsoluteUri(url, out var uri))
            throw new UriFormatException("Не удалось определить корректный URL.");

        return new UriInfo
        {
            Scheme = uri.Scheme,
            Host = uri.Host,
            Port = uri.Port,
            Path = uri.AbsolutePath,
            Query = uri.Query,
            Fragment = uri.Fragment
        };
    }

    /// <summary>
    /// Выполнить Ping к хосту.
    /// </summary>
    public static async Task<string> PingHostAsync(string host)
    {
        if (!TryExtractHost(host, out var normalizedHost))
            return "Ошибка: не удалось определить хост для Ping.";

        host = normalizedHost;
        string? dotNetPingFailure = null;

        try
        {
            // Попытка через стандартный .NET
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, 2000);
            if (reply.Status == IPStatus.Success)
            {
                return $"[OK] Ping {host}: {reply.RoundtripTime} мс";
            }

            dotNetPingFailure = reply.Status switch
            {
                IPStatus.TimedOut => "таймаут ожидания ICMP-ответа",
                IPStatus.DestinationHostUnreachable => "хост недостижим",
                IPStatus.DestinationNetworkUnreachable => "сеть недоступна",
                IPStatus.BadRoute => "маршрут недоступен",
                _ => $"статус {reply.Status}"
            };
        }
        catch (Exception ex)
        {
            // Игнорируем и переходим к системному вызову (часто нужно на macOS без sudo)
            dotNetPingFailure = ex.Message;
        }

        try
        {
            // Системный вызов утилиты 'ping' (fallback)
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = ResolvePingExecutablePath(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            if (OperatingSystem.IsWindows())
            {
                // 1 пакет, таймаут 2000 мс
                psi.ArgumentList.Add("-n");
                psi.ArgumentList.Add("1");
                psi.ArgumentList.Add("-w");
                psi.ArgumentList.Add("2000");
            }
            else if (OperatingSystem.IsMacOS())
            {
                // BSD ping: -W это ожидание ответа (в мс), -t в macOS = TTL (не таймаут)
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add("1");
                psi.ArgumentList.Add("-W");
                psi.ArgumentList.Add("2000");
            }
            else
            {
                // Linux ping: -W в секундах
                psi.ArgumentList.Add("-c");
                psi.ArgumentList.Add("1");
                psi.ArgumentList.Add("-W");
                psi.ArgumentList.Add("2");
            }

            psi.ArgumentList.Add(host);

            using var proc = new System.Diagnostics.Process
            {
                StartInfo = psi
            };
            proc.Start();
            string output = await proc.StandardOutput.ReadToEndAsync();
            string error = await proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync();
            var fullOutput = string.Join("\n", new[] { output, error }
                .Where(s => !string.IsNullOrWhiteSpace(s)));

            if (proc.ExitCode == 0)
            {
                // Ищем время ответа в выводе 'time=X.X ms'
                var match = Regex.Match(fullOutput, @"time[=<]([\d\.]+)");
                return match.Success 
                    ? $"[System OK] Ping {host}: {match.Groups[1].Value} мс"
                    : $"[System OK] Ping {host}: Успех";
            }

            if (fullOutput.Contains("cannot resolve", StringComparison.OrdinalIgnoreCase) ||
                fullOutput.Contains("unknown host", StringComparison.OrdinalIgnoreCase))
            {
                return $"[DNS Error] Ping {host}: не удалось разрешить имя хоста.";
            }

            if (fullOutput.Contains("Operation not permitted", StringComparison.OrdinalIgnoreCase) ||
                fullOutput.Contains("not permitted", StringComparison.OrdinalIgnoreCase))
            {
                var tcpReachable = await CheckCommonTcpPortsAsync(host);
                return tcpReachable is int port
                    ? $"[ICMP Restricted] Ping {host}: ICMP запрещён текущим окружением, но TCP:{port} доступен."
                    : "[ICMP Restricted] Системе запрещено отправлять ICMP-пакеты. Проверьте права или среду запуска приложения.";
            }

            // Частый кейс в корпоративных/провайдерских сетях: ICMP запрещён, но TCP работает.
            if (fullOutput.Contains("packet loss", StringComparison.OrdinalIgnoreCase))
            {
                var tcpReachable = await CheckCommonTcpPortsAsync(host);
                if (tcpReachable is int port)
                {
                    return $"[ICMP Blocked] Ping {host}: ICMP-пакеты не проходят, но TCP:{port} доступен. Хост доступен, Ping блокируется сетью/фаерволом.";
                }

                return $"[Timeout] Ping {host}: ответ ICMP не получен (возможна блокировка ICMP или недоступность хоста).";
            }

            if (!string.IsNullOrWhiteSpace(fullOutput))
                return $"[Error] Ping {host}: {fullOutput.Trim()}";

            return string.IsNullOrWhiteSpace(dotNetPingFailure)
                ? $"[Error] Хост {host} недоступен или блокирует Ping."
                : $"[Error] Ping {host}: {dotNetPingFailure}";
        }
        catch (Exception ex)
        {
            return $"[System Error] Ошибка вызова ping: {ex.Message}";
        }
    }

    public static bool TryExtractHost(string input, out string host)
    {
        host = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalizedInput = input.Trim();

        if (TryCreateAbsoluteUri(normalizedInput, out var uri))
        {
            host = uri.Host;
            return true;
        }

        var fallbackHost = normalizedInput.Trim('/');
        if (fallbackHost.Length == 0 || fallbackHost.Contains(' ') || fallbackHost.Contains('/'))
            return false;

        host = fallbackHost;
        return true;
    }

    private static async Task<bool> CanConnectTcpAsync(string host, int port, int timeoutMs)
    {
        try
        {
            using var client = new TcpClient();
            var connectTask = client.ConnectAsync(host, port);
            var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs));
            if (completed != connectTask)
                return false;

            await connectTask;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static async Task<int?> CheckCommonTcpPortsAsync(string host)
    {
        foreach (var port in new[] { 443, 80 })
        {
            if (await CanConnectTcpAsync(host, port, 2000))
                return port;
        }

        return null;
    }

    /// <summary>
    /// Получить список активных (прослушиваемых) портов.
    /// </summary>
    public static List<string> GetActivePorts()
    {
        var result = new List<string>();
        try
        {
            var properties = IPGlobalProperties.GetIPGlobalProperties();
            var listeners = properties.GetActiveTcpListeners();
            foreach (var l in listeners)
            {
                result.Add($"TCP: {l.Port} (Слушает)");
            }
            
            var udpListeners = properties.GetActiveUdpListeners();
            foreach (var l in udpListeners)
            {
                result.Add($"UDP: {l.Port} (Занят)");
            }
        }
        catch (Exception ex)
        {
            result.Add($"Ошибка получения портов: {ex.Message}");
        }
        return result.OrderBy(s => s).ToList();
    }

    /// <summary>
    /// Получить информацию о дисках (для удовлетворения запроса "скорость дисков").
    /// </summary>
    public static List<string> GetDiskInfo()
    {
        var result = new List<string>();
        try
        {
            foreach (var drive in System.IO.DriveInfo.GetDrives())
            {
                if (!drive.IsReady) continue;
                double total = drive.TotalSize / 1024.0 / 1024.0 / 1024.0;
                double free = drive.AvailableFreeSpace / 1024.0 / 1024.0 / 1024.0;
                result.Add($"{drive.Name} ({drive.DriveFormat}): {free:F1}ГБ свободно из {total:F1}ГБ");
            }
        }
        catch (Exception ex)
        {
            result.Add($"Ошибка дисков: {ex.Message}");
        }
        return result;
    }

    /// <summary>
    /// Получить DNS-информацию по хосту.
    /// </summary>
    public static async Task<string> DnsLookupAsync(string host)
    {
        try
        {
            var entry = await Dns.GetHostEntryAsync(host);
            var addresses = entry.AddressList.Select(a => a.ToString());
            return $"DNS для {host}:\n  " + string.Join("\n  ", addresses);
        }
        catch (Exception ex)
        {
            return $"Ошибка DNS: {ex.Message}";
        }
    }

    /// <summary>
    /// Определить тип IP-адреса: Loopback / Local / Public.
    /// </summary>
    public static string ClassifyIpAddresses(string host)
    {
        try
        {
            var entry = Dns.GetHostEntry(host);
            var results = new List<string>();

            foreach (var addr in entry.AddressList)
            {
                if (addr.AddressFamily != AddressFamily.InterNetwork)
                    continue;

                string type;
                if (IPAddress.IsLoopback(addr))
                {
                    type = "Loopback";
                }
                else if (IsPrivate(addr))
                {
                    type = "Local";
                }
                else
                {
                    type = "Public";
                }

                results.Add($"{addr} — {type}");
            }

            return results.Count > 0
                ? "Тип IP:\n  " + string.Join("\n  ", results)
                : "IPv4-адресов не найдено";
        }
        catch (Exception ex)
        {
            return $"Ошибка определения типа IP: {ex.Message}";
        }
    }

    // ---------- helpers ----------

    private static bool IsPrivate(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        // 10.x.x.x
        if (bytes[0] == 10) return true;
        // 172.16.x.x – 172.31.x.x
        if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) return true;
        // 192.168.x.x
        if (bytes[0] == 192 && bytes[1] == 168) return true;
        return false;
    }

    private static string FormatMac(PhysicalAddress mac, string interfaceName)
    {
        var bytes = mac.GetAddressBytes();
        if (bytes.Length == 0)
        {
            // На macOS виртуальные интерфейсы (utun, lo) не имеют MAC
            if (interfaceName.StartsWith("utun", StringComparison.OrdinalIgnoreCase)) return "Virtual (No Hardware MAC)";
            if (interfaceName.StartsWith("lo", StringComparison.OrdinalIgnoreCase)) return "Loopback (No MAC)";
            return "—";
        }
        return string.Join(":", bytes.Select(b => b.ToString("X2")));
    }

    private static string FormatSpeed(long speedBps, OperationalStatus status)
    {
        // На macOS/Linux многие интерфейсы не сообщают скорость (или возвращают 0/-1)
        if (speedBps <= 0) 
        {
            return status == OperationalStatus.Up ? "Автоматическая/Не указана" : "—";
        }
        
        if (speedBps >= 1_000_000_000) return $"{speedBps / 1_000_000_000.0:F1} Гбит/с";
        if (speedBps >= 1_000_000) return $"{speedBps / 1_000_000.0:F0} Мбит/с";
        return $"{speedBps / 1_000.0:F0} Кбит/с";
    }

    private static string InferInterfaceType(NetworkInterface ni)
    {
        var type = ni.NetworkInterfaceType;
        if (type != NetworkInterfaceType.Unknown)
        {
            // Перевод на русский для понятности
            return type switch
            {
                NetworkInterfaceType.Ethernet => "Ethernet",
                NetworkInterfaceType.Wireless80211 => "Wi-Fi (Wireless 802.11)",
                NetworkInterfaceType.Loopback => "Loopback (Локальное кольцо)",
                NetworkInterfaceType.Ppp => "PPP (VPN/Mobile)",
                _ => type.ToString()
            };
        }

        // Пытаемся угадать по имени на macOS
        string name = ni.Name.ToLowerInvariant();
        if (name.StartsWith("en")) return "Ethernet / Wi-Fi";
        if (name.StartsWith("utun")) return "Tunnel (VPN)";
        if (name.StartsWith("lo")) return "Loopback";
        if (name.StartsWith("awdl")) return "Apple Wireless Direct Link (Airdrop)";
        if (name.StartsWith("bridge")) return "Bridge (Сетевой мост)";
        if (name.StartsWith("ap")) return "Access Point";

        return "Неизвестно";
    }

    private static bool TryCreateAbsoluteUri(string input, out Uri uri)
    {
        uri = null!;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalizedInput = input.Trim();
        if (Uri.TryCreate(normalizedInput, UriKind.Absolute, out var parsedUri) &&
            !string.IsNullOrWhiteSpace(parsedUri.Host))
        {
            uri = parsedUri;
            return true;
        }

        if (normalizedInput.Contains("://", StringComparison.Ordinal))
            return false;

        if (Uri.TryCreate($"https://{normalizedInput}", UriKind.Absolute, out parsedUri) &&
            !string.IsNullOrWhiteSpace(parsedUri.Host))
        {
            uri = parsedUri;
            return true;
        }

        return false;
    }

    private static string ResolvePingExecutablePath()
    {
        if (OperatingSystem.IsWindows())
            return "ping";

        foreach (var candidate in new[] { "/sbin/ping", "/bin/ping", "/usr/bin/ping", "/usr/sbin/ping" })
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return "ping";
    }
}
