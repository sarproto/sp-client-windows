using System.Windows;
using System.Windows.Input;
using TrustTunnel.Core.Models;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App.Dialogs;

public partial class ProfileEditorWindow : Window
{
    private readonly ProfileEditorViewModel _viewModel;

    public ProfileEditorWindow(Profile? existing, string title)
    {
        InitializeComponent();
        _viewModel = new ProfileEditorViewModel(existing, title);
        DataContext = _viewModel;
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
    }

    public Profile? Result { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.TryBuild(out var profile, out var error))
        {
            _viewModel.ShowError(error);
            return;
        }
        Result = profile;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }
}
