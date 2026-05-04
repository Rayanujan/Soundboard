using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Soundboard.Models;
using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Win32;

namespace Soundboard.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    [ObservableProperty] private ObservableCollection<AudioTrack> _tracks = [];
    [ObservableProperty] private string _libraryDirectory = string.Empty;

    private static readonly string[] SupportedExtensions =
        [".mp3", ".wav", ".ogg", ".m4a", ".flac", ".wma", ".aac"];

    public LibraryViewModel(MainViewModel main)
    {
        _main = main;

        // Répertoire par défaut : Musique de l'utilisateur
        LibraryDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyMusic),
            "Soundboard");

        Directory.CreateDirectory(LibraryDirectory);
        LoadTracks();
    }

    [RelayCommand]
    private void BrowseDirectory()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Choisir le répertoire de musique"
        };
        if (dialog.ShowDialog() == true)
        {
            LibraryDirectory = dialog.FolderName;
            LoadTracks();
        }
    }

    [RelayCommand]
    private void Refresh() => LoadTracks();

    public void LoadTracks()
    {
        Tracks.Clear();
        if (!Directory.Exists(LibraryDirectory)) return;

        foreach (var file in Directory.GetFiles(LibraryDirectory)
            .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLower()))
            .OrderBy(f => f))
        {
            Tracks.Add(new AudioTrack
            {
                Title = Path.GetFileNameWithoutExtension(file),
                FilePath = file
            });
        }
    }

    [RelayCommand]
    private void PlayTrack(AudioTrack track) =>
        _main.PlayTrack(track.FilePath, track.Title);
}