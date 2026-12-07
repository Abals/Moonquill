using System.Drawing.Drawing2D;

namespace Moonquill;

/// <summary>트레이 우클릭 메뉴를 흰 바탕 + 둥근 강조 표시로 그리는 렌더러.</summary>
internal sealed class MenuRenderer : ToolStripProfessionalRenderer
{
    /// <summary>Windows 11처럼 시스템이 둥근 테두리를 그려 줄 때는 직접 테두리를 그리지 않는다.</summary>
    public bool SystemBorder { get; set; }

    public MenuRenderer() : base(new Colors()) { RoundedEdges = false; }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using var b = new SolidBrush(Theme.Background);
        e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
    {
        // 왼쪽 회색 아이콘 띠 없애기
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (SystemBorder) return;
        using var p = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(p, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected || !e.Item.Enabled) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float pad = e.Item.Height * 0.12f;
        var r = new RectangleF(pad + 2, 1, e.Item.Width - pad * 2 - 4, e.Item.Height - 2);
        using var path = Theme.RoundedRect(r, e.Item.Height * 0.22f);
        using var b = new SolidBrush(Theme.AccentSoft);
        g.FillPath(b, path);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item is ToolStripLabel { Tag: "muted" })
            e.TextColor = Theme.TextMuted;
        else if (e.Item.Selected && e.Item.Enabled)
            e.TextColor = Theme.Accent;
        else
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.TextMuted;

        if (e.Item is ToolStripMenuItem)
        {
            // 높이를 키운 항목에서도 글자가 아이콘과 같은 줄(세로 가운데)에 오도록
            e.TextRectangle = new Rectangle(e.TextRectangle.X, 0, e.TextRectangle.Width, e.Item.Height);
            e.TextFormat = (e.TextFormat & ~(TextFormatFlags.Top | TextFormatFlags.Bottom)) | TextFormatFlags.VerticalCenter;
        }
        base.OnRenderItemText(e);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        int y = e.Item.Height / 2;
        int inset = (int)(10 * Theme.SystemScale);
        using var p = new Pen(Theme.Divider);
        e.Graphics.DrawLine(p, inset, y, e.Item.Width - inset, y);
    }

    private sealed class Colors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Theme.Background;
        public override Color ImageMarginGradientBegin => Theme.Background;
        public override Color ImageMarginGradientMiddle => Theme.Background;
        public override Color ImageMarginGradientEnd => Theme.Background;
        public override Color MenuBorder => Theme.Border;
        public override Color MenuItemBorder => Color.Transparent;
        public override Color MenuItemSelected => Theme.AccentSoft;
        public override Color SeparatorDark => Theme.Divider;
        public override Color SeparatorLight => Theme.Background;
    }
}
