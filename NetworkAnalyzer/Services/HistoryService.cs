using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NetworkAnalyzer.Models;

namespace NetworkAnalyzer.Services;

/// <summary>
/// Сервис хранения истории URL в JSON-файле.
/// </summary>
public static class HistoryService
{
    private const int MaxEntries = 200;

    private static readonly string HistoryDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                      "NetworkAnalyzer");

    private static readonly string HistoryFile =
        Path.Combine(HistoryDir, "url_history.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    /// <summary>
    /// Загрузить историю из файла.
    /// </summary>
    public static List<UrlHistoryEntry> Load()
    {
        try
        {
            if (!File.Exists(HistoryFile))
                return new List<UrlHistoryEntry>();

            var json = File.ReadAllText(HistoryFile);
            return JsonSerializer.Deserialize<List<UrlHistoryEntry>>(json, JsonOptions)
                   ?? new List<UrlHistoryEntry>();
        }
        catch
        {
            return new List<UrlHistoryEntry>();
        }
    }

    /// <summary>
    /// Сохранить историю в файл (ограничено MaxEntries записей).
    /// </summary>
    public static void Save(List<UrlHistoryEntry> history)
    {
        try
        {
            Directory.CreateDirectory(HistoryDir);

            // Оставляем только последние MaxEntries записей
            var trimmed = history.Count > MaxEntries
                ? history.Skip(history.Count - MaxEntries).ToList()
                : history;

            var json = JsonSerializer.Serialize(trimmed, JsonOptions);
            File.WriteAllText(HistoryFile, json);
        }
        catch
        {
            // Не падать при ошибке записи
        }
    }

    /// <summary>
    /// Путь к файлу истории (для информации в README/UI).
    /// </summary>
    public static string GetHistoryFilePath() => HistoryFile;
}
