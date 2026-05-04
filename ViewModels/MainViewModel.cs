using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NAudio.CoreAudioApi;
using Soundboard.Services;
using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace Soundboard.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly AudioService _audio = new();
    private readonly DispatcherTimer _positionTimer;

    // ─── Tab ViewModels ───────────────────────────────────────────
    public LibraryViewModel Library { get; }
    public YoutubeViewModel Youtube { get; }

    // ─── Device selection ─────────────────────────────────────────
    [ObservableProperty] private ObservableCollection<DeviceItem> _playbackDevices = [];
    [ObservableProperty] private DeviceItem? _selectedPrimaryDevice;
    [ObservableProperty] private DeviceItem? _selectedSecondaryDevice;

    // ─── Player state ─────────────────────────────────────────────
    [ObservableProperty] private string _currentTrackTitle = "Aucun titre";
    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private double _volume = 1.0;
    [ObservableProperty] private double _position; // secondes
    [ObservableProperty] private double _duration;
    [ObservableProperty] private string _positionDisplay = "0:00";
    [ObservableProperty] private string _durationDisplay = "0:00";

    public MainViewModel()
    {
        Library = new LibraryViewModel(this);
        Youtube = new YoutubeViewModel(this);

        LoadDevices();

        _positionTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _positionTimer.Tick += (_, _) => UpdatePosition();

        _audio.PlaybackStopped += OnPlaybackStopped;
    }

    // ─── Devices ──────────────────────────────────────────────────

    private void LoadDevices()
    {
        PlaybackDevices.Clear();
        PlaybackDevices.Add(new DeviceItem(null, "— Désactivé —"));

        foreach (var (id, name) in AudioService.GetPlaybackDevices())
            PlaybackDevices.Add(new DeviceItem(id, name));

        // Sélectionner le device par défaut en primaire
        SelectedPrimaryDevice = PlaybackDevices.Skip(1).FirstOrDefault();
        // Chercher VB-Cable ou Voicemeeter automatiquement en secondaire
        SelectedSecondaryDevice = PlaybackDevices.FirstOrDefault(d =>
            d.Name.Contains("CABLE", StringComparison.OrdinalIgnoreCase) ||
            d.Name.Contains("Voicemeeter", StringComparison.OrdinalIgnoreCase))
            ?? PlaybackDevices[0];
    }

    [RelayCommand]
    private void RefreshDevices() => LoadDevices();

    // ─── Playback control ─────────────────────────────────────────

    public void PlayTrack(string filePath, string title)
    {
        _audio.Load(
            filePath,
            SelectedPrimaryDevice?.Id,
            SelectedSecondaryDevice?.Id);

        CurrentTrackTitle = title;
        Duration = _audio.TotalDuration.TotalSeconds;
        DurationDisplay = FormatTime(_audio.TotalDuration);

        _audio.Play();
        IsPlaying = true;
        _positionTimer.Start();
    }

    [RelayCommand]
    private void PlayPause()
    {
        if (IsPlaying) { _audio.Pause(); _positionTimer.Stop(); }
        else { _audio.Play(); _positionTimer.Start(); }
        IsPlaying = !IsPlaying;
    }

    [RelayCommand]
    private void Stop()
    {
        _audio.Stop();
        IsPlaying = false;
        _positionTimer.Stop();
        Position = 0;
        PositionDisplay = "0:00";
    }

    public void SeekTo(double seconds) =>
        _audio.Seek(TimeSpan.FromSeconds(seconds));

    // ─── Volume ───────────────────────────────────────────────────

    partial void OnVolumeChanged(double value) =>
        _audio.Volume = (float)value;

    // ─── Position update ──────────────────────────────────────────

    private void UpdatePosition()
    {
        var pos = _audio.CurrentPosition;
        Position = pos.TotalSeconds;
        PositionDisplay = FormatTime(pos);
    }

    private void OnPlaybackStopped()
    {
        IsPlaying = false;
        _positionTimer.Stop();
    }

    // ─── Helpers ──────────────────────────────────────────────────

    private static string FormatTime(TimeSpan t) =>
        t.TotalHours >= 1
            ? t.ToString(@"h\:mm\:ss")
            : t.ToString(@"m\:ss");

    public void Dispose()
    {
        _audio.Dispose();
        _positionTimer.Stop();
    }
}

public record DeviceItem(string? Id, string Name)
{
    public override string ToString() => Name;
}