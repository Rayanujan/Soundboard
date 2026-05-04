using System.Windows.Controls;
using System.Windows.Input;
using Soundboard.Models;
using Soundboard.ViewModels;

namespace Soundboard.Views;

public partial class YoutubeView : UserControl
{
    public YoutubeView() => InitializeComponent();

    private void ResultList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is YoutubeViewModel vm &&
            ((ListBox)sender).SelectedItem is YoutubeVideoResult video)
        {
            vm.DownloadVideoCommand.Execute(video);
        }
    }
}