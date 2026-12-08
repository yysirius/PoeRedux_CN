using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PoeRedux.Models;
using PoeRedux.Patches;
using PoeRedux.Services;
using System.Collections.ObjectModel;

namespace PoeRedux.ViewModels;

/// <summary>What the view model needs from the window.</summary>
public interface IWindowServices
{
    Task<string?> PickGameFileAsync(string? currentPath);
    Task<bool> ConfirmAsync(string title, string message, string confirm, string cancel);
    void Open(string pathOrUrl);
}

public enum NoticeKind
{
    Success,
    Warning,
    Error,
}

public sealed record Notice(NoticeKind Kind, string Text);

public partial class MainWindowViewModel : ObservableObject
{
    private readonly AppSettings _settings = AppSettings.Load();
    private List<IPatch> _patches = [];
    private bool _switchingGame;

    public MainWindowViewModel()
    {
        LoadGame(_settings.Game);
        _ = CheckForUpdateAsync();
    }

    public IWindowServices? Window { get; set; }

    public ObservableCollection<PatchGroupViewModel> Groups { get; } = [];
    private IEnumerable<PatchItemViewModel> Items => Groups.SelectMany(g => g.Items);

    public PoeGame Game { get; private set; }

    public bool IsPoe1
    {
        get => Game == PoeGame.PoE1;
        set { if (value) SwitchGame(PoeGame.PoE1); }
    }

    public bool IsPoe2
    {
        get => Game == PoeGame.PoE2;
        set { if (value) SwitchGame(PoeGame.PoE2); }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PathProblem))]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand), nameof(RestoreCommand))]
    public partial string GamePath { get; set; } = "";

    [ObservableProperty]
    public partial PatchItemViewModel? Current { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyCommand), nameof(RestoreCommand), nameof(DeleteBackupCommand), nameof(BrowseCommand))]
    [NotifyPropertyChangedFor(nameof(IsIdle), nameof(StatusText), nameof(StatusKind))]
    public partial bool IsBusy { get; set; }

    public bool IsIdle => !IsBusy;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(StatusText))] public partial string Stage { get; set; } = "";
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial double ProgressMax { get; set; } = 1;
    [ObservableProperty] public partial bool ProgressIsIndeterminate { get; set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(StatusText), nameof(StatusKind))] public partial Notice? Notice { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RestoreCommand), nameof(DeleteBackupCommand))]
    [NotifyPropertyChangedFor(nameof(BackupText), nameof(HasBackup), nameof(StatusText), nameof(StatusKind))]
    public partial int PatchedFiles { get; set; }

    [ObservableProperty] public partial string? UpdateText { get; set; }
    private string? _updateUrl;

    public bool HasBackup => PatchedFiles > 0;

    public string BackupText => PatchedFiles switch
    {
        0 => "游戏文件未被修改",
        1 => "已修改 1 个文件，已备份",
        _ => $"已修改 {PatchedFiles:N0} 个文件，已备份",
    };

    /// <summary>The status bar line: the running stage, else the last result, else the backup state.</summary>
    public string StatusText => IsBusy ? Stage : Notice?.Text ?? BackupText;

    /// <summary>The color of the status dot: busy, success, warning, error or idle.</summary>
    public string StatusKind => IsBusy ? "busy"
        : Notice is { } n ? n.Kind switch { NoticeKind.Warning => "warning", NoticeKind.Error => "error", _ => "success" }
        : HasBackup ? "success" : "idle";

    public int SelectedCount => Items.Count(i => i.IsSelected);

    public string ApplyText => SelectedCount switch
    {
        0 => "应用",
        1 => "应用 1 个补丁",
        _ => $"应用 {SelectedCount} 个补丁",
    };

    /// <summary>Why the game file cannot be used, or null when it can.</summary>
    public string? PathProblem =>
        GamePath.Trim() is var path && path.Length == 0 ? "请选择 Content.ggpk（独立客户端）或 Bundles2\\_.index.bin（Steam / Epic）。"
        : !GameIndex.IsSupported(path) ? "这不是 Content.ggpk 或 _.index.bin。"
        : !File.Exists(path) ? "该路径下没有文件。"
        : null;

    private void SwitchGame(PoeGame game)
    {
        if (game == Game || _switchingGame || IsBusy)
            return;
        SaveSettings();
        LoadGame(game);
    }

    private void LoadGame(PoeGame game)
    {
        _switchingGame = true;
        Game = game;
        _settings.Game = game;
        var saved = _settings.For(game);
        _patches = PatchCatalog.Create(game);
        saved.ApplyTo(_patches);

        foreach (var item in Items)
            item.PropertyChanged -= ItemChanged;
        Groups.Clear();
        foreach (var group in _patches.GroupBy(PatchGroupViewModel.ColumnOf).OrderBy(g => g.Key))
        {
            var items = group.OrderBy(PatchGroupViewModel.OrderOf).Select(p => new PatchItemViewModel(p, SettingsViewModel.For(p, () => PathProblem is null ? GamePath.Trim() : null))
            {
                IsSelected = saved.Selected?.Contains(p.Id) ?? false,
            }).ToList();
            Groups.Add(new PatchGroupViewModel(PatchGroupViewModel.TitleOf(group.Key), items));
        }
        foreach (var item in Items)
            item.PropertyChanged += ItemChanged;

        GamePath = saved.Path;
        Current = Items.FirstOrDefault();
        Notice = null;
        OnPropertyChanged(nameof(IsPoe1));
        OnPropertyChanged(nameof(IsPoe2));
        OnSelectionChanged();
        RefreshBackup();
        _switchingGame = false;
    }

    partial void OnCurrentChanged(PatchItemViewModel? oldValue, PatchItemViewModel? newValue)
    {
        if (oldValue is not null) oldValue.IsCurrent = false;
        if (newValue is not null) newValue.IsCurrent = true;
        if (newValue?.Settings is MonsterIconsViewModel icons)
            _ = icons.LoadIconsAsync();
    }

    private void ItemChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PatchItemViewModel.IsSelected))
            OnSelectionChanged();
        else if (e.PropertyName == nameof(PatchItemViewModel.IsCurrent) && sender is PatchItemViewModel { IsCurrent: true } item)
            Current = item;
    }

    private void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(ApplyText));
        ApplyCommand.NotifyCanExecuteChanged();
    }

    private void RefreshBackup()
    {
        try
        {
            PatchedFiles = BackupStore.HasBackup(Game) ? BackupStore.Open(Game).PatchedCount : 0;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or System.Text.Json.JsonException)
        {
            PatchedFiles = 0;
            Notice = new Notice(NoticeKind.Error, "备份无法读取：" + e.Message);
        }
    }

    public void SaveSettings()
    {
        var saved = _settings.For(Game);
        saved.Path = GamePath.Trim();
        saved.CaptureFrom(_patches, Items.Where(i => i.IsSelected).Select(i => i.Id));
        try { _settings.Save(); }
        catch (IOException) { /* settings are a convenience; never block the user on them */ }
    }

    private bool CanBrowse() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanBrowse))]
    private async Task BrowseAsync()
    {
        if (Window is null)
            return;
        if (await Window.PickGameFileAsync(GamePath) is { } path)
            GamePath = path;
    }

    private bool CanApply() => !IsBusy && SelectedCount > 0 && PathProblem is null;

    [RelayCommand(CanExecute = nameof(CanApply))]
    private async Task ApplyAsync()
    {
        SaveSettings();
        var patches = Items.Where(i => i.IsSelected).Select(i => i.Patch).ToList();
        var path = GamePath.Trim();
        var game = Game;
        using var log = RunLog.Start("apply", game.ToString());
        log.Line("file: " + path);
        log.Line("patches: " + string.Join(", ", patches.Select(p => p.Id)));
        foreach (var patch in patches.OfType<IPatchSettings>())
        {
            if (patch.SaveSettings() is { } options)
                log.Line($"  {((IPatch)patch).Id}: {options.ToJsonString()}");
        }

        await RunAsync(log, async progress =>
        {
            var result = await Task.Run(() => GameIndex.Use(path, parsePaths: true, index => PatchRunner.Run(index, patches, game, progress)));
            log.Line($"result: checked {result.FilesChecked}, written {result.FilesWritten}, restored {result.FilesRestored}, backed up {result.FilesBackedUp}, replaced by game {result.FilesReplacedByGame}");
            foreach (var note in patches.OfType<MonsterIcons>().SelectMany(p => p.Notes))
                log.Line("monster-icons: " + note);

            var foundNothing = result.PatchesThatFoundNothing;
            var applied = patches.Count - foundNothing.Count;
            var text = applied == patches.Count
                ? $"已应用 {Patches(applied)}，修改 {Files(result.FilesWritten)}"
                : $"已应用 {applied} / {Patches(patches.Count)}，修改 {Files(result.FilesWritten)}";
            if (result.FilesRestored > 0)
                text += $"，还原 {result.FilesRestored:N0} 个";
            if (result.FilesReplacedByGame > 0)
                text += $"，游戏更新后重新应用 {result.FilesReplacedByGame:N0} 个";
            if (foundNothing.Count > 0)
            {
                log.Line("found nothing: " + string.Join(", ", foundNothing.Select(p => p.Id)));
                text += $"。未找到：{string.Join(", ", foundNothing.Select(p => p.Name))}：游戏版本不匹配或 PoE Redux 过旧";
                return new Notice(NoticeKind.Warning, text);
            }
            return new Notice(NoticeKind.Success, text);
        });
    }

    private bool CanRestore() => !IsBusy && HasBackup && PathProblem is null;

    [RelayCommand(CanExecute = nameof(CanRestore))]
    private async Task RestoreAsync()
    {
        var path = GamePath.Trim();
        var game = Game;
        using var log = RunLog.Start("restore", game.ToString());
        log.Line("file: " + path);
        await RunAsync(log, async progress =>
        {
            var result = await Task.Run(() => GameIndex.Use(path, parsePaths: false, index => PatchRunner.Restore(index, game, progress)));
            log.Line($"result: restored {result.FilesRestored}, replaced by game {result.FilesReplacedByGame}");
            var text = $"已还原 {Files(result.FilesRestored)}";
            if (result.FilesReplacedByGame > 0)
                text += $"，跳过 {result.FilesReplacedByGame:N0} 个（已被游戏更新）";
            return new Notice(NoticeKind.Success, text);
        });
    }

    private bool CanDeleteBackup() => !IsBusy && HasBackup;

    [RelayCommand(CanExecute = nameof(CanDeleteBackup))]
    private async Task DeleteBackupAsync()
    {
        if (Window is null)
            return;
        var confirmed = await Window.ConfirmAsync(
            "删除备份？",
            $"删除后将无法用「还原原始文件」撤销对 {Files(PatchedFiles)} 的修改。Steam 的验证完整性或 PackCheck.exe 仍可恢复原始文件。",
            "删除备份",
            "保留备份");
        if (!confirmed)
            return;
        BackupStore.Delete(Game);
        RefreshBackup();
        Notice = new Notice(NoticeKind.Success, "备份已删除");
    }

    [RelayCommand]
    private void OpenUpdate()
    {
        if (_updateUrl is not null)
            Window?.Open(_updateUrl);
    }

    private async Task RunAsync(RunLog log, Func<IProgress<PatchProgress>, Task<Notice>> work)
    {
        IsBusy = true;
        Notice = null;
        Stage = "正在读取索引…";
        ProgressIsIndeterminate = true;
        Progress = 0;
        var progress = new Progress<PatchProgress>(ShowProgress);
        try
        {
            Notice = await work(progress);
        }
        catch (Exception e)
        {
            log.Line("error: " + e);
            Notice = new Notice(NoticeKind.Error, $"错误：{e.Message} 请关闭游戏后重试。");
        }
        finally
        {
            IsBusy = false;
            Stage = "";
            RefreshBackup();
        }
    }

    private void ShowProgress(PatchProgress p)
    {
        ProgressIsIndeterminate = p.Total == 0;
        ProgressMax = Math.Max(p.Total, 1);
        Progress = p.Done;
        Stage = p.Stage switch
        {
            PatchStage.Patching => $"正在检查 {p.Done:N0}/{p.Total:N0}",
            PatchStage.Writing => $"正在写入 {p.Done:N0}/{p.Total:N0}",
            PatchStage.Saving => "正在保存索引…",
            _ => "正在查找文件…",
        };
    }

    private static string Files(int count) => count == 1 ? "1 个文件" : $"{count:N0} 个文件";

    private static string Patches(int count) => count == 1 ? "1 个补丁" : $"{count} 个补丁";

    private async Task CheckForUpdateAsync()
    {
        try
        {
            var update = await GitHubUpdateChecker.CheckForUpdatesAsync("Gineticus", "PoeRedux");
            if (update?.IsUpdateAvailable == true)
            {
                _updateUrl = update.DownloadUrl;
                UpdateText = $"更新 {update.LatestVersion?.TrimStart('v', 'V')}";
            }
        }
        catch (Exception)
        {
            // No network or GitHub is down: the check is only a convenience.
        }
    }
}
