using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Soundboard.Models;
using Soundboard.Services;
using System.Collections.ObjectModel;

namespace Soundboard.ViewModels;

public partial class YoutubeViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private readonly YoutubeService _youtube = new();

    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private ObservableCollection<YoutubeVideoResult> _searchResults = [];
    [ObservableProperty] private bool _isSearching;
    [ObservableProperty] private bool _isDownloading;
    [ObservableProperty] private double _downloadProgress;
    [ObservableProperty] private string _statusMessage = string.Empty;

    private CancellationTokenSource? _searchCts;

    public YoutubeViewModel(MainViewModel main)
    {
        _main = main;
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery)) return;

        _searchCts?.Cancel();
        _searchCts = new CancellationTokenSource();

        IsSearching = true;
        SearchResults.Clear();
        StatusMessage = "Recherche en cours...";

        try
        {
            var results = await _youtube.SearchAsync(SearchQuery, 20, _searchCts.Token);
            foreach (var r in results) SearchResults.Add(r);
            StatusMessage = $"{results.Count} résultat(s) trouvé(s)";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Recherche annulée";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Erreur : {ex.GetType().Name} — {ex.Message}";
            if (ex.InnerException != null)
                StatusMessage += $" | Inner: {ex.InnerException.Message}";
        }
        finally
        {
            IsSearching = false;
        }
    }

    [RelayCommand]
    private async Task DownloadVideoAsync(YoutubeVideoResult video)
    {
        if (IsDownloading) return;

        IsDownloading = true;
        DownloadProgress = 0;
        StatusMessage = $"Téléchargement : {video.Title}...";

        try
        {
            var progress = new Progress<double>(p =>
            {
                DownloadProgress = p * 100;
                StatusMessage = $"Téléchargement : {p:P0}";
            });

            await _youtube.DownloadAsMp3Async(
                video.Id,
                _main.Library.LibraryDirectory,
                progress);

            StatusMessage = $"✓ Téléchargé : {video.Title}";
            _main.Library.LoadTracks(); // Refresh de la bibliothèque
        }
        catch (Exception ex)
        {
            StatusMessage = $"Erreur téléchargement : {ex.Message}";
        }
        finally
        {
            IsDownloading = false;
            DownloadProgress = 0;
        }
    }
}