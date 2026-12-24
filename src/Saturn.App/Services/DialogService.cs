using System.Windows;
using Microsoft.Win32;
using Saturn.App.Dialogs;
using Saturn.Core.Models;
using Saturn.Core.Toml;
using Saturn.Presentation.Services;

namespace Saturn.App.Services;

/// <summary>WPF implementation of the toolkit-neutral dialog contract.</summary>
public sealed class DialogService(IClipboardService clipboard) : IDialogService
{
    private static Window? Owner => Application.Current?.MainWindow is { IsVisible: true, IsLoaded: true } w ? w : null;

    public Profile? EditProfile(Profile? existing, string title = "")
    {
        var window = new ProfileEditorWindow(existing, title) { Owner = Owner };
        return window.ShowDialog() == true ? window.Result : null;
    }

    public ImportResult? ImportConfig(string initialText = "", bool subscriptionMode = false)
    {
        var window = new ImportWindow(initialText, subscriptionMode, clipboard) { Owner = Owner };
        return window.ShowDialog() == true ? window.Result : null;
    }

    public RoutingRule? EditRule(RoutingRule? existing)
    {
        var window = new RuleEditorWindow(existing) { Owner = Owner };
        return window.ShowDialog() == true ? window.Result : null;
    }

    public bool Confirm(string title, string message, string primary = "OK", bool danger = false) =>
        MessageDialog.Show(Owner, title, message, primary, "Cancel", danger);

    public void Info(string title, string message) =>
        MessageDialog.Show(Owner, title, message, "Got it");

    public string? OpenFile(string title, IReadOnlyList<FilePickerFilter> filters)
    {
        var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = BuildFilter(filters),
            CheckFileExists = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? SaveFile(string title, IReadOnlyList<FilePickerFilter> filters, string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = BuildFilter(filters),
            FileName = suggestedFileName,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static string BuildFilter(IReadOnlyList<FilePickerFilter> filters)
    {
        var parts = filters.Select(filter => $"{filter.Name} ({filter.Pattern})|{filter.Pattern}").ToList();
        parts.Add("All files (*.*)|*.*");
        return string.Join("|", parts);
    }
}
