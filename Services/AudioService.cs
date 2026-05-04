using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NAudio.CoreAudioApi;

namespace Soundboard.Services;

public class AudioService : IDisposable
{
    // ─── Playback devices ─────────────────────────────────────────
    private WasapiOut? _primaryOut;    // casque
    private WasapiOut? _secondaryOut;  // virtual cable / voicemeeter

    // ─── Audio graph ──────────────────────────────────────────────
    private AudioFileReader? _reader;
    private VolumeSampleProvider? _volumeProvider;

    // Pour le second device, on relit le même fichier depuis un reader séparé
    private AudioFileReader? _readerSecondary;
    private VolumeSampleProvider? _volumeProviderSecondary;

    // ─── State ────────────────────────────────────────────────────
    public bool IsPlaying { get; private set; }
    public float Volume
    {
        get => _volumeProvider?.Volume ?? 1f;
        set
        {
            if (_volumeProvider != null) _volumeProvider.Volume = value;
            if (_volumeProviderSecondary != null) _volumeProviderSecondary.Volume = value;
        }
    }

    public TimeSpan CurrentPosition =>
        _reader?.CurrentTime ?? TimeSpan.Zero;

    public TimeSpan TotalDuration =>
        _reader?.TotalTime ?? TimeSpan.Zero;

    public event Action? PlaybackStopped;

    // ─── Device helpers ───────────────────────────────────────────

    /// <summary>Retourne tous les devices de playback WASAPI disponibles.</summary>
    public static IReadOnlyList<(string Id, string Name)> GetPlaybackDevices()
    {
        var enumerator = new MMDeviceEnumerator();
        return enumerator
            .EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
            .Select(d => (d.ID, d.FriendlyName))
            .ToList();
    }

    // ─── Load & play ──────────────────────────────────────────────

    /// <param name="filePath">Chemin du fichier audio</param>
    /// <param name="primaryDeviceId">ID WASAPI du casque (null = default)</param>
    /// <param name="secondaryDeviceId">ID WASAPI du virtual cable (null = désactivé)</param>
    public void Load(string filePath, string? primaryDeviceId, string? secondaryDeviceId)
    {
        Stop();
        DisposeOutputs();

        _reader = new AudioFileReader(filePath);
        _volumeProvider = new VolumeSampleProvider(_reader);

        var enumerator = new MMDeviceEnumerator();

        // Primary (casque)
        MMDevice? primaryDevice = primaryDeviceId != null
            ? enumerator.GetDevice(primaryDeviceId)
            : enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

        _primaryOut = new WasapiOut(primaryDevice, AudioClientShareMode.Shared, true, 100);
        _primaryOut.Init(_volumeProvider);
        _primaryOut.PlaybackStopped += OnPlaybackStopped;

        // Secondary (virtual cable) — lecture d'un second reader synchronisé
        if (secondaryDeviceId != null)
        {
            var secondaryDevice = enumerator.GetDevice(secondaryDeviceId);

            _readerSecondary = new AudioFileReader(filePath);
            _volumeProviderSecondary = new VolumeSampleProvider(_readerSecondary);

            _secondaryOut = new WasapiOut(secondaryDevice, AudioClientShareMode.Shared, true, 100);
            _secondaryOut.Init(_volumeProviderSecondary);
        }
    }

    public void Play()
    {
        if (_primaryOut == null) return;
        _primaryOut.Play();
        _secondaryOut?.Play();
        IsPlaying = true;
    }

    public void Pause()
    {
        _primaryOut?.Pause();
        _secondaryOut?.Pause();
        IsPlaying = false;
    }

    public void Stop()
    {
        _primaryOut?.Stop();
        _secondaryOut?.Stop();
        IsPlaying = false;
    }

    public void Seek(TimeSpan position)
    {
        if (_reader != null) _reader.CurrentTime = position;
        if (_readerSecondary != null) _readerSecondary.CurrentTime = position;
    }

    // ─── Events ───────────────────────────────────────────────────

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        IsPlaying = false;
        PlaybackStopped?.Invoke();
    }

    // ─── Dispose ──────────────────────────────────────────────────

    private void DisposeOutputs()
    {
        _primaryOut?.Dispose();
        _secondaryOut?.Dispose();
        _reader?.Dispose();
        _readerSecondary?.Dispose();
        _primaryOut = null;
        _secondaryOut = null;
        _reader = null;
        _readerSecondary = null;
    }

    public void Dispose()
    {
        Stop();
        DisposeOutputs();
    }
}