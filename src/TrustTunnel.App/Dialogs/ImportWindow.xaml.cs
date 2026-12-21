using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using TrustTunnel.Core.Toml;
using TrustTunnel.Presentation.Services;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App.Dialogs;

public partial class ImportWindow : Window
{
    private readonly ImportViewModel _viewModel;

    public ImportWindow(string initialText = "", bool subscriptionMode = false, IClipboardService? clipboard = null)
    {
        InitializeComponent();
        _viewModel = new ImportViewModel(initialText, clipboard);
        DataContext = _viewModel;
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
        if (subscriptionMode) _viewModel.Text = "https://";
    }

    public ImportResult? Result => _viewModel.Result;

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Result == null)
        {
            _viewModel.Parse();
            if (_viewModel.Result == null) return;
        }
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void FromFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите конфигурацию",
            Filter = "Конфигурации (*.toml;*.json;*.txt;*.conf;*.link)|*.toml;*.json;*.txt;*.conf;*.link|Все файлы (*.*)|*.*",
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _viewModel.Text = File.ReadAllText(dialog.FileName);
        }
        catch (Exception ex)
        {
            _viewModel.Text = "";
            MessageBox.Show(ex.Message, "Ошибка чтения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
