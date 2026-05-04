using System.IO;
using YoutubeExplode;
using YoutubeExplode.Common;
using YoutubeExplode.Search;
using YoutubeExplode.Converter;
using Soundboard.Models;

namespace Soundboard.Services;

public class YoutubeService
{
    private readonly YoutubeClient _client = new();

    /// <summary>Recherche des vidéos YouTube par terme.</summary>
    public async Task<List<YoutubeVideoResult>> SearchAsync(
        string query,
        int maxResults = 20,
        CancellationToken ct = default)
    {
        var results = new List<YoutubeVideoResult>();

        await foreach (var batch in _client.Search.GetResultBatchesAsync(query, ct))
        {
            foreach (var item in batch.Items)
            {
                if (item is not VideoSearchResult video) continue;

                results.Add(new YoutubeVideoResult
                {
                    Id = video.Id,
                    Title = video.Title,
                    Author = video.Author.ChannelTitle,
                    Duration = video.Duration,
                    ThumbnailUrl = video.Thumbnails
                        .OrderByDescending(t => t.Resolution.Width)
                        .FirstOrDefault()?.Url ?? string.Empty
                });

                if (results.Count >= maxResults) break;
            }

            if (results.Count >= maxResults) break;
        }

        return results;
    }

    /// <summary>Télécharge une vidéo en MP3 dans le répertoire cible.</summary>
    public async Task DownloadAsMp3Async(
        string videoId,
        string outputDirectory,
        IProgress<double>? progress = null,
        CancellationToken ct = default)
    {
        var video = await _client.Videos.GetAsync(videoId, ct);
        var safeTitle = MakeSafeFileName(video.Title);
        var outputPath = Path.Combine(outputDirectory, $"{safeTitle}.mp3");

        // YoutubeExplode.Converter utilise FFmpeg pour muxer/convertir
        await _client.Videos.DownloadAsync(
            videoId,
            outputPath,
            o => o.SetFormat("mp3").SetPreset(ConversionPreset.Medium),
            progress,
            ct);
    }

    private static string MakeSafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(name.Select(c => invalid.Contains(c) ? '_' : c));
    }
}