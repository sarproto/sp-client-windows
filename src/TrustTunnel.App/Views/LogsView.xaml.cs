using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App.Views;

public partial class LogsView : UserControl
{
    private INotifyCollectionChanged? _collection;

    public LogsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Unloaded += (_, _) => Detach();
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Detach();
        if (e.NewValue is LogsViewModel viewModel)
        {
            _collection = viewModel.Entries;
            _collection.CollectionChanged += OnCollectionChanged;
        }
    }

    private void Detach()
    {
        if (_collection != null) _collection.CollectionChanged -= OnCollectionChanged;
        _collection = null;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (DataContext is not LogsViewModel { AutoScroll: true }) return;
        if (LogList.Items.Count == 0) return;
        Dispatcher.BeginInvoke(() =>
        {
            try
            {
                var last = LogList.Items[^1];
                if (last != null) LogList.ScrollIntoView(last);
            }
            catch { /* ignore */ }
        });
    }

    private void More_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { ContextMenu: { } menu } button) return;
        menu.DataContext = button.DataContext;
        menu.PlacementTarget = button;
        menu.IsOpen = true;
    }
}
