# Анализатор сетевых подключений

Кроссплатформенное GUI-приложение на **Avalonia UI** + **.NET 9** (C#), реализующее анализ сетевых интерфейсов, разбор URL/URI и базовые сетевые проверки.

---

## Запуск

```bash
cd NetworkAnalyzer
dotnet run
```

Или сборка в релизный бинарник:

```bash
dotnet publish -c Release -r osx-arm64 --self-contained
```

---

## Интерфейс и функционал

### 1. Сетевые интерфейсы (левая панель)

- Отображается список всех интерфейсов (Wi-Fi, Ethernet, Loopback и т.д.)
- При выборе интерфейса справа сверху показываются:
  - **IP-адрес** (IPv4)
  - **Маска подсети**
  - **MAC-адрес** (формат `00:1A:2B:3C:4D:5E`)
  - **Состояние** (Up / Down)
  - **Скорость** соединения
  - **Тип** интерфейса
- Кнопка **«⟳ Обновить»** — обновить список

### 2. Анализ URL/URI (правая панель, снизу)

- Поле ввода URL (например `https://site.com:8080/page?q=1#top`)
- Кнопка **«Разобрать»** — парсинг через `System.Uri`, вывод компонентов:
  - Схема, Хост, Порт, Путь, Query, Fragment
- При невалидном URL — сообщение об ошибке (без падения)

### 3. Сетевые проверки

- **Ping** — проверка доступности хоста (`Ping.SendPingAsync`), вывод статуса и времени
- **DNS** — получение IP-адресов хоста через `Dns.GetHostEntryAsync`
- **Тип IP** — определение типа адреса: Loopback / Local / Public

### 4. История проверок

- Автоматически сохраняет каждую операцию с URL
- Показывается списком (новые сверху): дата/время, URL, хост, операция
- Кнопка **«Очистить»** — удалить историю
- История сохраняется между перезапусками

---

## Хранилище истории

JSON-файл, расположение:

```
~/Library/Application Support/NetworkAnalyzer/url_history.json
```

Ограничение: последние **200** записей.

---

## Структура проекта

```
NetworkAnalyzer/
├── Models/
│   ├── NetworkInterfaceInfo.cs   — модель сетевого интерфейса
│   ├── UriInfo.cs                — результат разбора URI
│   └── UrlHistoryEntry.cs        — запись истории
├── Services/
│   ├── NetworkService.cs         — сетевые операции (интерфейсы, Ping, DNS, IP-тип)
│   └── HistoryService.cs         — чтение/запись JSON-истории
├── ViewModels/
│   ├── ViewModelBase.cs          — базовый класс ViewModel
│   └── MainWindowViewModel.cs    — главная ViewModel (MVVM)
├── Views/
│   ├── MainWindow.axaml          — XAML-разметка главного окна
│   └── MainWindow.axaml.cs       — code-behind
├── App.axaml / App.axaml.cs      — точка входа приложения
└── Program.cs                    — Main()
```

---

## Используемые пространства имён

- `System.Net.NetworkInformation` — интерфейсы, Ping
- `System.Net` — DNS, Uri
- `System.Net.Sockets` — AddressFamily (фильтрация IPv4)
- `System.Text.Json` — сериализация истории

## Технологии

- .NET 9
- Avalonia UI 11.3
- CommunityToolkit.Mvvm (MVVM, ObservableProperty, RelayCommand)
