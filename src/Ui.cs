using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public static class Theme
{
    public static readonly Color Background = ColorTranslator.FromHtml("#0b0b0d");
    public static readonly Color Surface = ColorTranslator.FromHtml("#17171b");
    public static readonly Color Raised = ColorTranslator.FromHtml("#26262d");
    public static readonly Color TextColor = ColorTranslator.FromHtml("#f5f5f7");
    public static readonly Color Muted = ColorTranslator.FromHtml("#9a9aa3");
    public static readonly Color Accent = ColorTranslator.FromHtml("#5b58f0");
    public static readonly Color AccentText = ColorTranslator.FromHtml("#a5a3ff");
    public static readonly Color On = ColorTranslator.FromHtml("#3ecf8e");
    public static readonly Color Waiting = ColorTranslator.FromHtml("#f0b429");
    public static readonly Color Failed = ColorTranslator.FromHtml("#ff6b6b");

    public static void FillRound(Graphics graphics, RectangleF area, float radius, Color color)
    {
        using (GraphicsPath path = Round(area, radius))
        using (SolidBrush brush = new SolidBrush(color)) graphics.FillPath(brush, path);
    }

    public static void DrawRound(Graphics graphics, RectangleF area, float radius, Color color, float width)
    {
        using (GraphicsPath path = Round(area, radius))
        using (Pen pen = new Pen(color, width)) graphics.DrawPath(pen, path);
    }

    static GraphicsPath Round(RectangleF area, float radius)
    {
        float size = Math.Min(radius * 2, Math.Min(area.Width, area.Height));
        GraphicsPath path = new GraphicsPath();
        path.AddArc(area.Left, area.Top, size, size, 180, 90);
        path.AddArc(area.Right - size, area.Top, size, size, 270, 90);
        path.AddArc(area.Right - size, area.Bottom - size, size, size, 0, 90);
        path.AddArc(area.Left, area.Bottom - size, size, size, 90, 90);
        path.CloseFigure();
        return path;
    }
}

public class Card : Panel
{
    public Card()
    {
        DoubleBuffered = true;
        BackColor = Theme.Surface;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent.BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Theme.FillRound(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), 10 * e.Graphics.DpiX / 96, BackColor);
    }
}

public class Dot : Control
{
    public Dot()
    {
        DoubleBuffered = true;
        TabStop = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (SolidBrush brush = new SolidBrush(ForeColor)) e.Graphics.FillEllipse(brush, 0, 0, Width - 1, Height - 1);
    }
}

public class RoundButton : Button
{
    bool isHovered, isPressed, isSelected;

    public bool IsSelected
    {
        get { return isSelected; }
        set { isSelected = value; Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e) { isHovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { isHovered = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { isPressed = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { isPressed = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        float scale = graphics.DpiX / 96;
        graphics.Clear(Parent.BackColor);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Color fill = BackColor;
        if (Enabled && isPressed) fill = ControlPaint.Dark(BackColor, 0.05f);
        else if (Enabled && isHovered) fill = Blend(BackColor, Color.White, 0.1f);
        RectangleF area = new RectangleF(1, 1, Width - 3, Height - 3);
        Theme.FillRound(graphics, area, 8 * scale, fill);
        if (Focused && ShowFocusCues) Theme.DrawRound(graphics, area, 8 * scale, Theme.TextColor, 1.5f * scale);
        else if (isSelected) Theme.DrawRound(graphics, area, 8 * scale, Theme.AccentText, 1.5f * scale);
        TextRenderer.DrawText(graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Blend(BackColor, ForeColor, 0.4f),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    static Color Blend(Color from, Color to, float amount)
    {
        return Color.FromArgb(
            (int)(from.R + (to.R - from.R) * amount),
            (int)(from.G + (to.G - from.G) * amount),
            (int)(from.B + (to.B - from.B) * amount));
    }
}

public class Switch : CheckBox
{
    public Switch()
    {
        AutoSize = false;
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics graphics = e.Graphics;
        float scale = graphics.DpiX / 96;
        graphics.Clear(Parent.BackColor);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float width = 36 * scale, height = 20 * scale, knob = 14 * scale, gap = 3 * scale;
        RectangleF track = new RectangleF(Width - width - 2, (Height - height) / 2, width, height);
        Theme.FillRound(graphics, track, height / 2, Checked ? Theme.Accent : Theme.Raised);
        float left = Checked ? track.Right - knob - gap : track.Left + gap;
        using (SolidBrush brush = new SolidBrush(Checked ? Color.White : Theme.Muted))
            graphics.FillEllipse(brush, left, track.Top + gap, knob, knob);
        if (Focused && ShowFocusCues) Theme.DrawRound(graphics, track, height / 2, Theme.TextColor, 1.5f * scale);
        TextRenderer.DrawText(graphics, Text, Font, new Rectangle(0, 0, (int)track.Left, Height), ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }
}
