using System.Windows;
using System.Windows.Controls;
using Soundboard.ViewModels;

namespace Soundboard.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Seek : on seekait en continu, on n'applique que au MouseUp
        SeekSlider.PreviewMouseUp += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
                vm.SeekTo(SeekSlider.Value);
        };
    }
}