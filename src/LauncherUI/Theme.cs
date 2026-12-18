using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace BlackBeaconLauncher;

internal static class Theme
{
    // Editorial dark-gilded palette (matte obsidian + antique gold)
    public static readonly Color BgBase = Color.FromArgb(14, 15, 18);        // #0E0F12
    public static readonly Color BgSurface = Color.FromArgb(21, 23, 28);     // #15171C
    public static readonly Color BgElevated = Color.FromArgb(29, 32, 39);    // #1D2027
    public static readonly Color BgInput = Color.FromArgb(17, 19, 24);       // #111318
    public static readonly Color Border = Color.FromArgb(39, 43, 52);        // #272B34
    public static readonly Color BorderStrong = Color.FromArgb(58, 63, 75);  // #3A3F4B

    public static readonly Color TextPrimary = Color.FromArgb(236, 232, 225);   // #ECE8E1 warm bone
    public static readonly Color TextSecondary = Color.FromArgb(148, 154, 166); // #949AA6 muted slate
    public static readonly Color TextDim = Color.FromArgb(98, 104, 116);        // #626874

    public static readonly Color Accent = Color.FromArgb(200, 169, 106);        // #C8A96A antique gold
    public static readonly Color AccentHover = Color.FromArgb(216, 188, 132);   // #D8BC84
    public static readonly Color AccentPressed = Color.FromArgb(176, 146, 84);  // #B09254
    public static readonly Color AccentInk = Color.FromArgb(18, 16, 12);        // dark ink on gold

    public static readonly Color Ok = Color.FromArgb(101, 184, 131);            // #65B883
    public static readonly Color Warn = Color.FromArgb(217, 107, 107);          // #D96B6B

    public static Font UI(float size, FontStyle style = FontStyle.Regular) =>
        new("Segoe UI", size, style);

    public static Font Mono(float size) =>
        new("Consolas", size, FontStyle.Regular);
}

internal sealed class FlatActionButton : Control
{
    private bool _hover;
    private bool _pressed;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsPrimary { get; set; } = true;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Theme.Accent;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get; set; } = Theme.AccentHover;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color PressedColor { get; set; } = Theme.AccentPressed;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color InkColor { get; set; } = Theme.AccentInk;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color OutlineColor { get; set; } = Theme.BorderStrong;

    public FlatActionButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint |
            ControlStyles.Selectable,
            true);
        Cursor = Cursors.Hand;
        Font = Theme.UI(10.5f, FontStyle.Bold);
        Size = new Size(196, 46);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        Invalidate();
        base.OnTextChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color bg;
        Color fg;
        Color border;

        if (!Enabled)
        {
            bg = Theme.BgElevated;
            fg = Theme.TextDim;
            border = Theme.Border;
        }
        else if (IsPrimary)
        {
            bg = _pressed ? PressedColor : (_hover ? HoverColor : FillColor);
            fg = InkColor;
            border = bg;
        }
        else
        {
            bg = _pressed ? Color.FromArgb(40, 44, 54) : (_hover ? Theme.BgElevated : Theme.BgSurface);
            fg = Theme.TextPrimary;
            border = _hover ? Theme.Accent : OutlineColor;
        }

        using (var bgBrush = new SolidBrush(bg))
            g.FillRectangle(bgBrush, ClientRectangle);

        var borderRect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var pen = new Pen(border, 1f))
            g.DrawRectangle(pen, borderRect);

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}

internal sealed class NavTabButton : Control
{
    private bool _hover;
    private bool _active;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Active
    {
        get => _active;
        set
        {
            if (_active == value) return;
            _active = value;
            Invalidate();
        }
    }

    public NavTabButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        Cursor = Cursors.Hand;
        Font = Theme.UI(8.75f, FontStyle.Bold);
        Size = new Size(92, 42);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        using (var bg = new SolidBrush(_hover ? Theme.BgElevated : Theme.BgBase))
            g.FillRectangle(bg, ClientRectangle);

        Color fg = _active ? Theme.TextPrimary : (_hover ? Theme.TextPrimary : Theme.TextSecondary);
        TextRenderer.DrawText(
            g,
            Text,
            Font,
            new Rectangle(0, 0, Width, Height - 2),
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        if (_active)
        {
            using var line = new SolidBrush(Theme.Accent);
            g.FillRectangle(line, 12, Height - 2, Width - 24, 2);
        }
    }
}

internal sealed class HairlineProgressBar : Control
{
    private double _value; // 0.0 to 1.0

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double Value
    {
        get => _value;
        set
        {
            double clamped = Math.Clamp(value, 0.0, 1.0);
            if (Math.Abs(_value - clamped) < 0.0005) return;
            _value = clamped;
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TrackColor { get; set; } = Theme.Border;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Theme.Accent;

    public HairlineProgressBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        Height = 3;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        using (var track = new SolidBrush(TrackColor))
            g.FillRectangle(track, ClientRectangle);

        int fillW = (int)Math.Round(Width * _value);
        if (fillW > 0)
        {
            using var fill = new SolidBrush(FillColor);
            g.FillRectangle(fill, 0, 0, fillW, Height);
        }
    }
}

internal sealed class WindowGlyphButton : Control
{
    private bool _hover;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsDanger { get; set; }

    public WindowGlyphButton()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.UserPaint,
            true);
        Size = new Size(44, 42);
        Font = Theme.UI(10.5f, FontStyle.Regular);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Color bg = _hover
            ? (IsDanger ? Color.FromArgb(182, 62, 62) : Theme.BgElevated)
            : Theme.BgBase;
        Color fg = _hover && IsDanger ? Color.White : (_hover ? Theme.TextPrimary : Theme.TextSecondary);

        using (var b = new SolidBrush(bg))
            g.FillRectangle(b, ClientRectangle);

        TextRenderer.DrawText(
            g,
            Text,
            Font,
            ClientRectangle,
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }
}
