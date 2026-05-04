namespace Soundboard.Models;

public class AudioTrack
{
    public string Title { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }

    public override string ToString() => Title;
}