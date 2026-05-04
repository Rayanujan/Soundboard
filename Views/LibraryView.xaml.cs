using System.Windows.Controls;
using System.Windows.Input;
using Soundboard.Models;
using Soundboard.ViewModels;

namespace Soundboard.Views;

public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

    private void TrackList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is LibraryViewModel vm &&
            ((ListBox)sender).SelectedItem is AudioTrack track)
        {
            vm.PlayTrackCommand.Execute(track);
        }
    }
}