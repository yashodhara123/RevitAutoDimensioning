using System.Collections.Specialized;
using System.Windows;
using RevitAutoDimensioningTool.ViewModels;

namespace RevitAutoDimensioningTool.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Auto-scroll the log panel as new entries arrive
        viewModel.Logs.CollectionChanged += OnLogsChanged;
    }

    private void OnLogsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
            LogScrollViewer.ScrollToBottom();
    }
}
