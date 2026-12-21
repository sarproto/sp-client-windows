using System.Windows;
using System.Windows.Input;
using TrustTunnel.Core.Models;
using TrustTunnel.Presentation.ViewModels;

namespace TrustTunnel.App.Dialogs;

public partial class RuleEditorWindow : Window
{
    private readonly RuleEditorViewModel _viewModel;

    public RuleEditorWindow(RoutingRule? existing)
    {
        InitializeComponent();
        _viewModel = new RuleEditorViewModel(existing);
        DataContext = _viewModel;
        SourceInitialized += (_, _) => WindowTheme.Apply(this);
    }

    public RoutingRule? Result { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.TryBuild(out var rule, out var error))
        {
            _viewModel.ShowError(error);
            return;
        }
        Result = rule;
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
