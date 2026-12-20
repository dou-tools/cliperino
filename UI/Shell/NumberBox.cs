using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Button = System.Windows.Controls.Button;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using TextBox = System.Windows.Controls.TextBox;
using UserControl = System.Windows.Controls.UserControl;

namespace Cliperino.UI.Shell;

sealed class NumberBox : UserControl
{
    readonly TextBox box;
    double value;

    public double Minimum { get; set; }
    public double Maximum { get; set; } = 100;
    public double Step { get; set; } = 1;

    public event EventHandler? ValueChanged;

    public NumberBox()
    {
        box = new TextBox
        {
            Width = 64,
            BorderThickness = new Thickness(0),
            Background = System.Windows.Media.Brushes.Transparent,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            FontSize = 14,
        };
        box.SetResourceReference(TextBox.ForegroundProperty, "Text");
        box.SetResourceReference(TextBox.CaretBrushProperty, "Text");
        box.SetResourceReference(TextBox.SelectionBrushProperty, "Accent");
        box.LostKeyboardFocus += (_, _) => Commit();
        box.PreviewKeyDown += OnKey;
        box.PreviewMouseWheel += (_, e) =>
        {
            if (!box.IsKeyboardFocused) return;
            Value += e.Delta > 0 ? Step : -Step;
            e.Handled = true;
        };

        var panel = new DockPanel();
        var minus = Arrow("\uE738", -1);
        var plus = Arrow("\uE710", 1);
        DockPanel.SetDock(minus, Dock.Left);
        DockPanel.SetDock(plus, Dock.Right);
        panel.Children.Add(minus);
        panel.Children.Add(plus);
        panel.Children.Add(box);

        var border = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1), Height = 36, Child = panel };
        border.SetResourceReference(Border.BackgroundProperty, "Surface");
        border.SetResourceReference(Border.BorderBrushProperty, "Line");
        Content = border;
        IsEnabledChanged += (_, _) => Opacity = IsEnabled ? 1 : 0.45;
        Show();
    }

    public double Value
    {
        get => value;
        set
        {
            var clamped = Math.Clamp(value, Minimum, Maximum);
            bool changed = clamped != this.value;
            this.value = clamped;
            Show();
            if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    Button Arrow(string glyph, int direction)
    {
        var button = new Button
        {
            Style = (Style)FindResource("Ghost"),
            Padding = new Thickness(10, 0, 10, 0),
            Focusable = false,
            Content = new TextBlock { Text = glyph, Style = (Style)FindResource("Icon"), FontSize = 11 },
        };
        button.Click += (_, _) => Value += direction * Step;
        return button;
    }

    void OnKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Up:
                Value += Step;
                break;
            case Key.Down:
                Value -= Step;
                break;
            case Key.Enter:
                Commit();
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    void Commit()
    {
        if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var parsed)) Value = parsed;
        else Show();
    }

    void Show() => box.Text = value.ToString("0", CultureInfo.CurrentCulture);
}
