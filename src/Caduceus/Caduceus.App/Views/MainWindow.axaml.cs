using Avalonia.Controls;
using Faruq.ViewModels.Panels;

namespace Caduceus.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(DualPanelViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}