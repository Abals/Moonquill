using System.Drawing.Drawing2D;

namespace Moonquill;

/// <summary>둥근 모서리의 평평한 버튼. Primary(강조색), Secondary(흰 바탕+테두리), Icon(+ / − 그림).</summary>
internal sealed class ModernButton : Button
{
    public enum Kind { Primary, Secondary, Icon }
    public enum IconGlyph { None, Plus, Minus }

    private bool _hover;
    private bool _pressed;

    [System.ComponentModel.DefaultValue(Kind.Secondary)]
    public Kind Variant { get; set; } = Kind.Secondary;

    [System.ComponentModel.DefaultValue(IconGlyph.None)]
    public IconGlyph Glyph { get; set; } = IconGlyph.None;

    public ModernButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Cursor = Cursors.Hand;
        Font = Theme.UiFont(9.75f, FontStyle.Bold);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Theme.Background);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float radius = LogicalToDeviceUnits(8);
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

        Color fill, border, fore;
        switch (Variant)
        {
            case Kind.Primary:
                fill = !Enabled ? Color.FromArgb(190, 184, 236) : _pressed ? Theme.AccentPressed : _hover ? Theme.AccentHover : Theme.Accent;
                border = fill;
                fore = Color.White;
                break;
            case Kind.Icon:
                fill = !Enabled ? Theme.Background : _pressed ? Theme.AccentSoftHover : _hover ? Theme.AccentSoft : Theme.Background;
                border = !Enabled ? Theme.Divider : _hover ? Color.FromArgb(200, 192, 245) : Theme.Border;
                fore = !Enabled ? Color.FromArgb(200, 200, 212) : _hover ? Theme.Accent : Theme.Text;
                break;
            default:
                fill = _pressed ? Theme.Border : _hover ? Theme.Surface : Theme.Background;
                border = Theme.Border;
                fore = Enabled ? Theme.Text : Theme.TextMuted;
                break;
        }

        using (var path = Theme.RoundedRect(rect, radius))
        {
            using (var b = new SolidBrush(fill)) g.FillPath(b, path);
            using (var p = new Pen(border)) g.DrawPath(p, path);
        }

        if (Focused && ShowFocusCues)
        {
            var ring = RectangleF.Inflate(rect, -2.5f, -2.5f);
            using var path = Theme.RoundedRect(ring, radius - 2);
            using var p = new Pen(Variant == Kind.Primary ? Color.FromArgb(200, Color.White) : Theme.Accent, 1.5f);
            g.DrawPath(p, path);
        }

        if (Glyph != IconGlyph.None)
        {
            float cx = Width / 2f, cy = Height / 2f, half = LogicalToDeviceUnits(6);
            using var pen = new Pen(fore, LogicalToDeviceUnits(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(pen, cx - half, cy, cx + half, cy);
            if (Glyph == IconGlyph.Plus) g.DrawLine(pen, cx, cy - half, cx, cy + half);
        }
        else
        {
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
