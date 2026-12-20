using System.Windows;
using System.Windows.Controls;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;
using Application = System.Windows.Application;

namespace Cliperino.UI.Shell;

static class ShellDialog
{
    public static bool Ask(Window? owner, string title, string text, string confirm) =>
        Show(owner, title, text, confirm, Text.Cancel, null) != null;

    public static void Tell(Window? owner, string title, string text) => Show(owner, title, text, Text.Ok, null, null);

    public static string? Prompt(Window? owner, string title, string text, string value, string hint) =>
        Show(owner, title, text, Text.Ok, Text.Cancel, new TextBox { Text = value, Style = (Style)Application.Current.FindResource("Field") }, hint);

    static string? Show(Window? owner, string title, string text, string confirm, string? cancel, TextBox? input, string? hint = null)
    {
        var body = new StackPanel { Width = 380, Margin = new Thickness(24, 22, 24, 20) };
        body.Children.Add(new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeights.SemiBold });
        var message = new TextBlock { Text = text, Margin = new Thickness(0, 8, 0, 0), TextWrapping = TextWrapping.Wrap, FontSize = 13.5 };
        message.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
        body.Children.Add(message);
        if (input != null)
        {
            input.Margin = new Thickness(0, 16, 0, 0);
            body.Children.Add(input);
        }
        if (hint != null)
        {
            var note = new TextBlock { Text = hint, Margin = new Thickness(0, 6, 0, 0), FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
            note.SetResourceReference(TextBlock.ForegroundProperty, "Faint");
            body.Children.Add(note);
        }

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
        var ok = new Button { Content = confirm, Style = (Style)Application.Current.FindResource("Primary"), IsDefault = true, Padding = new Thickness(18, 8, 18, 8) };
        if (cancel != null)
        {
            var no = new Button { Content = cancel, Style = (Style)Application.Current.FindResource("Ghost"), IsCancel = true, Margin = new Thickness(0, 0, 8, 0) };
            buttons.Children.Add(no);
        }
        buttons.Children.Add(ok);
        body.Children.Add(buttons);

        var window = new Window
        {
            Title = "Cliperino",
            Content = body,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = owner == null,
            WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
            Owner = owner,
            UseLayoutRounding = true,
        };
        window.SetResourceReference(Window.BackgroundProperty, "Bg");
        window.SetResourceReference(Window.ForegroundProperty, "Text");
        window.SetResourceReference(Window.FontFamilyProperty, "UiFont");
        ok.Click += (_, _) => window.DialogResult = true;
        ShellHost.Track(window);
        window.Loaded += (_, _) =>
        {
            if (input == null) return;
            input.Focus();
            input.SelectAll();
        };
        return window.ShowDialog() == true ? input?.Text ?? "" : null;
    }
}
