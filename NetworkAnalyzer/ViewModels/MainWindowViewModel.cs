using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NetworkAnalyzer.Models;
using NetworkAnalyzer.Services;

namespace NetworkAnalyzer.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    // ===== Сетевые интерфейсы =====

    public ObservableCollection<NetworkInterfaceInfo> Interfaces { get; } = new();

    [ObservableProperty]
    private NetworkInterfaceInfo? _selectedInterface;

    [ObservableProperty]
    private string _interfaceDetails = "Выберите интерфейс из списка слева";

    // ===== URL-анализ =====

    [ObservableProperty]
    private string _urlInput = string.Empty;

    [ObservableProperty]
    private string _urlParseResult = string.Empty;

    [ObservableProperty]
    private string _networkResult = string.Empty;

    [ObservableProperty]
    private string _systemInfo = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    // ===== История =====

    public ObservableCollection<UrlHistoryEntry> History { get; } = new();

    [ObservableProperty]
    private string _historyFilePath = string.Empty;

    // ===== Конструктор =====

    public MainWindowViewModel()
    {
        LoadInterfaces();
        LoadHistory();
        HistoryFilePath = HistoryService.GetHistoryFilePath();
    }

    // ===== Загрузка интерфейсов =====

    private void LoadInterfaces()
    {
        Interfaces.Clear();
        foreach (var ni in NetworkService.GetAllInterfaces())
            Interfaces.Add(ni);
    }

    [RelayCommand]
    private void RefreshInterfaces()
    {
        LoadInterfaces();
        SelectedInterface = null;
        InterfaceDetails = "Выберите интерфейс из списка слева";
    }

    partial void OnSelectedInterfaceChanged(NetworkInterfaceInfo? value)
    {
        if (value is null)
        {
            InterfaceDetails = "Выберите интерфейс из списка слева";
            return;
        }

        InterfaceDetails =
            $"IP-адрес:          {value.IpAddress}\n" +
            $"Маска подсети:     {value.SubnetMask}\n" +
            $"MAC-адрес:         {value.MacAddress}\n" +
            $"Состояние:         {value.Status}\n" +
            $"Скорость:          {value.Speed}\n" +
            $"Тип интерфейса:    {value.InterfaceType}";
    }

    // ===== Разбор URL =====

    [RelayCommand]
    private void ParseUrl()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            UrlParseResult = "Введите URL для разбора.";
            return;
        }

        try
        {
            var info = NetworkService.ParseUri(UrlInput);
            UrlParseResult =
                $"Схема (протокол):    {info.Scheme}\n" +
                $"Хост:                {info.Host}\n" +
                $"Порт:                {info.Port}\n" +
                $"Путь:                {info.Path}\n" +
                $"Параметры запроса:   {info.Query}\n" +
                $"Фрагмент:           {info.Fragment}";

            AddHistoryEntry("Разбор URL");
        }
        catch (UriFormatException)
        {
            UrlParseResult = "Ошибка: неверный формат URL. Пример: https://site.com:8080/page?q=1#top";
        }
        catch (Exception ex)
        {
            UrlParseResult = $"Ошибка: {ex.Message}";
        }
    }

    // ===== Ping =====

    [RelayCommand]
    private async Task PingAsync()
    {
        var host = ExtractHost();
        if (host is null) return;

        IsBusy = true;
        NetworkResult = $"Ping {host} ...";

        try
        {
            NetworkResult = await NetworkService.PingHostAsync(host);
            var isSuccessfulPing =
                NetworkResult.Contains("OK", StringComparison.OrdinalIgnoreCase) ||
                NetworkResult.Contains("ICMP Blocked", StringComparison.OrdinalIgnoreCase) ||
                NetworkResult.Contains("ICMP Restricted", StringComparison.OrdinalIgnoreCase);

            AddHistoryEntry($"Ping → {(isSuccessfulPing ? "OK" : "Fail")}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ===== DNS =====

    [RelayCommand]
    private async Task DnsLookupAsync()
    {
        var host = ExtractHost();
        if (host is null) return;

        IsBusy = true;
        NetworkResult = $"DNS lookup {host} ...";

        try
        {
            NetworkResult = await NetworkService.DnsLookupAsync(host);
            AddHistoryEntry("DNS lookup");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ===== Тип IP =====

    [RelayCommand]
    private void ClassifyIp()
    {
        var host = ExtractHost();
        if (host is null) return;

        try
        {
            NetworkResult = NetworkService.ClassifyIpAddresses(host);
            AddHistoryEntry("Тип IP");
        }
        catch (Exception ex)
        {
            NetworkResult = $"Ошибка: {ex.Message}";
        }
    }

    [RelayCommand]
    private void ShowSystemDetails()
    {
        var ports = NetworkService.GetActivePorts();
        var disks = NetworkService.GetDiskInfo();

        SystemInfo = "Занятые TCP/UDP порты:\n  " + 
                     (ports.Count > 0 ? string.Join("\n  ", ports.Take(15)) + (ports.Count > 15 ? "\n  ... (еще " + (ports.Count - 15) + ")" : "") : "Нет данных") +
                     "\n\nИнформация о дисках:\n  " + 
                     (disks.Count > 0 ? string.Join("\n  ", disks) : "Нет данных");
    }

    // ===== История =====

    private void LoadHistory()
    {
        History.Clear();
        var entries = HistoryService.Load();
        // Новые сверху
        entries.Reverse();
        foreach (var e in entries)
            History.Add(e);
    }

    [RelayCommand]
    private void ClearHistory()
    {
        History.Clear();
        HistoryService.Save(new System.Collections.Generic.List<UrlHistoryEntry>());
    }

    private void AddHistoryEntry(string operation)
    {
        string host;
        if (!NetworkService.TryExtractHost(UrlInput, out host))
        {
            host = UrlInput;
        }

        var entry = new UrlHistoryEntry
        {
            Timestamp = DateTime.Now,
            OriginalUrl = UrlInput,
            Host = host,
            LastOperation = operation
        };

        History.Insert(0, entry); // новые сверху

        // Сохраняем (переворачиваем обратно в хронологический порядок)
        var list = new System.Collections.Generic.List<UrlHistoryEntry>();
        foreach (var h in History) list.Add(h);
        list.Reverse();
        HistoryService.Save(list);
    }

    // ===== Helpers =====

    private string? ExtractHost()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
        {
            NetworkResult = "Введите URL или хост.";
            return null;
        }

        if (NetworkService.TryExtractHost(UrlInput, out var host))
            return host;

        NetworkResult = "Ошибка: не удалось определить хост из введённой строки.";
        return null;
    }
}
