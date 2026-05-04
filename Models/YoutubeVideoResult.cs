namespace Soundboard.Models;

public class YoutubeVideoResult
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public TimeSpan? Duration { get; set; }
    public string ThumbnailUrl { get; set; } = string.Empty;

    public string DurationDisplay =>
        Duration.HasValue ? Duration.Value.ToString(@"mm\:ss") : "N/A";
}