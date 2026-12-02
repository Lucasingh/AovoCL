using System.Text;
using System.Text.Json;
using AovoCL.Core;
using AovoCL.Core.VersionManagement;
using AovoCL.Desktop.ViewModels;

namespace AovoCL.Desktop.Services;

/// <summary>UI 侧的全局设置，启动页 / 下载页 / 设置页共享同一份实例。</summary>
public sealed class AppSettings : ObservableObject
{
    public const double MinMemoryMb = 1024;
    public const double MaxMemoryMb = 16384;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static string SettingsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AovoCL");

    private static string SettingsPath => Path.Combine(SettingsDir, "settings.json");

    private string _gameRoot;
    private string _username = "Steve";
    private string _javaPath = "";
    private double _memoryMb = 4096;
    private bool _useMirror = true;
    private double _downloadConcurrency = DownloadOptions.DefaultMaxConcurrency;
    private bool _useSlicedDownload = true;

    public AppSettings()
    {
        var saved = LoadSettings();

        // ===== 版本管理子系统（多文件夹 / 自动分类 / 隔离 / 收藏） =====
        VersionHub = new VersionHub();
        if (saved?.GlobalIsolation is bool isolation)
            VersionHub.Folders.SetGlobalIsolation(isolation);

        // 全局隔离默认值
        GlobalIsolationDefault = VersionHub.Folders.GlobalIsolationDefault;

        // 恢复上次保存的偏好（缺省值保持构造函数里的默认）
        if (saved != null)
        {
            if (!string.IsNullOrWhiteSpace(saved.Username)) _username = saved.Username.Trim();
            _javaPath = saved.JavaPath ?? "";
            if (saved.MemoryMb is double memory) _memoryMb = ClampMemory(memory);
            if (saved.UseMirror is bool mirror) _useMirror = mirror;
            if (saved.DownloadConcurrency is double concurrency)
                _downloadConcurrency = ClampConcurrency(concurrency);
            if (saved.UseSlicedDownload is bool sliced) _useSlicedDownload = sliced;
        }

        // LauncherContext 跟随活动文件夹
        var activePath = VersionHub.ActiveFolder?.FolderPath
            ?? GameFolder.DetectDefaultPath();
        _gameRoot = activePath;
        Context = new LauncherContext(_gameRoot, _useMirror);
        Context.SetDownloadOptions((int)_downloadConcurrency, _useSlicedDownload);
        Theme = new ThemeManager();

        // 活动文件夹变化 → 重建 LauncherContext 根目录
        VersionHub.Folders.ActiveFolderChanged += (_, folder) =>
        {
            if (folder == null) return;
            GameRoot = folder.FolderPath;
        };
    }

    // ===== 版本管理总门面 =====
    public VersionHub VersionHub { get; }

    public bool GlobalIsolationDefault
    {
        get => _globalIsolationDefault;
        set
        {
            if (!SetProperty(ref _globalIsolationDefault, value)) return;
            VersionHub.Folders.SetGlobalIsolation(value);
            SaveSettings();
        }
    }
    private bool _globalIsolationDefault;

    public LauncherContext Context { get; }

    public ThemeManager Theme { get; }

    public string GameRoot
    {
        get => _gameRoot;
        set
        {
            var text = (value ?? "").Trim();
            if (text.Length == 0 || text == _gameRoot) return;
            _gameRoot = text;
            Context.SetRoot(text);
            OnPropertyChanged();
        }
    }

    public string Username
    {
        get => _username;
        set
        {
            if (!SetProperty(ref _username, value ?? "")) return;
            SaveSettings();
        }
    }

    public string JavaPath
    {
        get => _javaPath;
        set
        {
            if (!SetProperty(ref _javaPath, value ?? "")) return;
            SaveSettings();
        }
    }

    public double MemoryMb
    {
        get => _memoryMb;
        set
        {
            if (!SetProperty(ref _memoryMb, ClampMemory(value))) return;
            OnPropertyChanged(nameof(MemoryText));
            SaveSettings();
        }
    }

    public string MemoryText => $"{(int)_memoryMb} MB";

    public bool UseMirror
    {
        get => _useMirror;
        set
        {
            if (!SetProperty(ref _useMirror, value)) return;
            Context.SetMirror(value);
            SaveSettings();
        }
    }

    /// <summary>全局下载连接上限（单文件与分片共享）。</summary>
    public double DownloadConcurrency
    {
        get => _downloadConcurrency;
        set
        {
            if (!SetProperty(ref _downloadConcurrency, ClampConcurrency(value))) return;
            OnPropertyChanged(nameof(DownloadConcurrencyText));
            Context.SetDownloadOptions((int)_downloadConcurrency, _useSlicedDownload);
            SaveSettings();
        }
    }

    public string DownloadConcurrencyText => $"{(int)_downloadConcurrency} 个连接";

    /// <summary>是否对 ≥4 MB 的文件启用 Range 分片。</summary>
    public bool UseSlicedDownload
    {
        get => _useSlicedDownload;
        set
        {
            if (!SetProperty(ref _useSlicedDownload, value)) return;
            Context.SetDownloadOptions((int)_downloadConcurrency, value);
            SaveSettings();
        }
    }

    private static double ClampMemory(double value) =>
        Math.Clamp(Math.Round(value / 512) * 512, MinMemoryMb, MaxMemoryMb);

    private static double ClampConcurrency(double value) =>
        Math.Clamp(Math.Round(value / 4) * 4, 4, 32);

    // ===== 持久化 =====

    private sealed class SettingsFile
    {
        public string? Username { get; set; }
        public string? JavaPath { get; set; }
        public double? MemoryMb { get; set; }
        public bool? UseMirror { get; set; }
        public double? DownloadConcurrency { get; set; }
        public bool? UseSlicedDownload { get; set; }
        public bool? GlobalIsolation { get; set; }
    }

    private static SettingsFile? LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return null;
            var json = File.ReadAllText(SettingsPath, Encoding.UTF8);
            return JsonSerializer.Deserialize<SettingsFile>(json, JsonOptions);
        }
        catch
        {
            // 配置损坏时退回默认值，不影响启动
            return null;
        }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(SettingsDir);
            var dto = new SettingsFile
            {
                Username = _username,
                JavaPath = _javaPath,
                MemoryMb = _memoryMb,
                UseMirror = _useMirror,
                DownloadConcurrency = _downloadConcurrency,
                UseSlicedDownload = _useSlicedDownload,
                GlobalIsolation = _globalIsolationDefault,
            };
            var json = JsonSerializer.Serialize(dto, JsonOptions);
            var tmp = SettingsPath + ".tmp";
            File.WriteAllText(tmp, json, new UTF8Encoding(false));
            File.Move(tmp, SettingsPath, overwrite: true);
        }
        catch
        {
            // 保存失败不打断用户操作
        }
    }
}
