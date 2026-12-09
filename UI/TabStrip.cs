using System.ComponentModel;

namespace Cliperino.UI;

sealed class TabStrip : Control
{
    readonly List<string> titles = [];
    int selected;
    int hover = -1;

    public event EventHandler? SelectedIndexChanged;

    public TabStrip()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.UserPaint | ControlStyles.Selectable | ControlStyles.SupportsTransparentBackColor, true);
        TabStop = true;
        AccessibleRole = AccessibleRole.PageTabList;
        Margin = Padding.Empty;
    }

    public int Count => titles.Count;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => selected;
        set
        {
            if (value == selected || value < 0 || value >= titles.Count) return;
            selected = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Add(string title)
    {
        titles.Add(title);
        Size = GetPreferredSize(Size.Empty);
        Invalidate();
    }

    int Gap => LogicalToDeviceUnits(24);
    int TextPadding => LogicalToDeviceUnits(4);
    int Underline => LogicalToDeviceUnits(3);
    int TextHeight => TextRenderer.MeasureText("Ag", Font).Height;

    int TitleWidth(int index) => TextRenderer.MeasureText(titles[index], Font, Size.Empty, TextFormatFlags.NoPadding).Width + 2 * TextPadding;

    public override Size GetPreferredSize(Size proposedSize)
    {
        int width = 0;
        for (int i = 0; i < titles.Count; i++) width += TitleWidth(i) + (i > 0 ? Gap : 0);
        return new Size(width, TextHeight + LogicalToDeviceUnits(14) + Underline);
    }

    Rectangle TitleBounds(int index)
    {
        int x = 0;
        for (int i = 0; i < index; i++) x += TitleWidth(i) + Gap;
        return new Rectangle(x, 0, TitleWidth(index), Height);
    }

    int IndexAt(Point point)
    {
        for (int i = 0; i < titles.Count; i++)
            if (TitleBounds(i).Contains(point)) return i;
        return -1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? SystemColors.Control);
        using (var line = new SolidBrush(Color.FromArgb(48, SystemColors.ControlText)))
            g.FillRectangle(line, 0, Height - 1, Width, 1);
        int textTop = (Height - Underline - TextHeight) / 2;
        for (int i = 0; i < titles.Count; i++)
        {
            var box = TitleBounds(i);
            var color = i == selected || i == hover ? SystemColors.ControlText : SystemColors.GrayText;
            var text = new Rectangle(box.X, textTop, box.Width, TextHeight);
            TextRenderer.DrawText(g, titles[i], Font, text, color, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
            if (i == selected)
            {
                using var accent = new SolidBrush(Theme.Accent);
                g.FillRectangle(accent, box.X, Height - Underline, box.Width, Underline);
                if (Focused && ShowFocusCues)
                    ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(text, LogicalToDeviceUnits(2), LogicalToDeviceUnits(2)));
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexAt(e.Location);
        Cursor = index >= 0 ? Cursors.Hand : Cursors.Default;
        if (index == hover) return;
        hover = index;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        int index = IndexAt(e.Location);
        if (index >= 0) SelectedIndex = index;
    }

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left) SelectedIndex = Math.Max(0, selected - 1);
        else if (e.KeyCode == Keys.Right) SelectedIndex = Math.Min(titles.Count - 1, selected + 1);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
}
