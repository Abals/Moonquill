using System.Drawing.Drawing2D;

namespace Moonquill;

/// <summary>Moonquill 로고(인디고 바탕의 초승달)와 메뉴용 작은 아이콘을 코드로 그린다.</summary>
internal static class TrayIcons
{
    /// <summary>로고를 그린다. running=false 이면 회색(중지 상태).</summary>
    public static void DrawLogo(Graphics g, float size, bool running)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        var rect = new RectangleF(size * 0.03f, size * 0.03f, size * 0.94f, size * 0.94f);
        using var bg = new LinearGradientBrush(rect,
            running ? Color.FromArgb(118, 98, 245) : Color.FromArgb(172, 172, 186),
            running ? Color.FromArgb(52, 38, 140) : Color.FromArgb(112, 112, 128),
            LinearGradientMode.ForwardDiagonal);
        using (var path = Theme.RoundedRect(rect, size * 0.24f))
            g.FillPath(bg, path);

        // 초승달: 흰 원 위에 배경 붓으로 원을 하나 더 칠해 깎아 낸다.
        using (var moon = new SolidBrush(running ? Color.White : Color.FromArgb(235, 235, 240)))
            g.FillEllipse(moon, size * 0.19f, size * 0.20f, size * 0.58f, size * 0.58f);
        g.FillEllipse(bg, size * 0.35f, size * 0.12f, size * 0.50f, size * 0.50f);

        // 반짝이는 별 (작은 크기에서는 생략)
        if (running && size >= 24)
            DrawSparkle(g, size * 0.73f, size * 0.70f, size * 0.11f, Color.FromArgb(255, 236, 160));
    }

    private static void DrawSparkle(Graphics g, float cx, float cy, float r, Color color)
    {
        float k = r * 0.28f;
        var pts = new[]
        {
            new PointF(cx, cy - r), new PointF(cx + k, cy - k), new PointF(cx + r, cy), new PointF(cx + k, cy + k),
            new PointF(cx, cy + r), new PointF(cx - k, cy + k), new PointF(cx - r, cy), new PointF(cx - k, cy - k),
        };
        using var brush = new SolidBrush(color);
        g.FillPolygon(brush, pts);
    }

    public static Bitmap LogoBitmap(int size, bool running = true)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        DrawLogo(g, size, running);
        return bmp;
    }

    /// <summary>트레이용 아이콘. 크기를 주지 않으면 현재 화면 배율의 작은 아이콘 크기로 만든다.</summary>
    public static Icon Create(bool running, int size = 0)
    {
        if (size <= 0) size = Math.Max(16, SystemInformation.SmallIconSize.Width);
        using var bmp = LogoBitmap(size, running);
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }

    // ───────── 트레이 메뉴용 작은 그림 ─────────

    public enum Glyph { Play, Pause, Gear, Power, Dot }

    public static Bitmap MenuGlyph(Glyph glyph, int size, Color color)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);
        float s = size;
        using var brush = new SolidBrush(color);
        using var pen = new Pen(color, Math.Max(1.5f, s * 0.11f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };

        switch (glyph)
        {
            case Glyph.Play:
                g.FillPolygon(brush, new[] { new PointF(s * 0.28f, s * 0.18f), new PointF(s * 0.82f, s * 0.5f), new PointF(s * 0.28f, s * 0.82f) });
                break;
            case Glyph.Pause:
                using (var p1 = Theme.RoundedRect(new RectangleF(s * 0.22f, s * 0.18f, s * 0.20f, s * 0.64f), s * 0.05f)) g.FillPath(brush, p1);
                using (var p2 = Theme.RoundedRect(new RectangleF(s * 0.58f, s * 0.18f, s * 0.20f, s * 0.64f), s * 0.05f)) g.FillPath(brush, p2);
                break;
            case Glyph.Gear:
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    float x1 = s / 2 + (float)Math.Cos(a) * s * 0.26f, y1 = s / 2 + (float)Math.Sin(a) * s * 0.26f;
                    float x2 = s / 2 + (float)Math.Cos(a) * s * 0.40f, y2 = s / 2 + (float)Math.Sin(a) * s * 0.40f;
                    g.DrawLine(pen, x1, y1, x2, y2);
                }
                g.DrawEllipse(pen, s * 0.25f, s * 0.25f, s * 0.50f, s * 0.50f);
                break;
            case Glyph.Power:
                g.DrawArc(pen, s * 0.18f, s * 0.20f, s * 0.64f, s * 0.64f, -60, 300);
                g.DrawLine(pen, s / 2, s * 0.10f, s / 2, s * 0.46f);
                break;
            case Glyph.Dot:
                g.FillEllipse(brush, s * 0.25f, s * 0.25f, s * 0.5f, s * 0.5f);
                break;
        }
        return bmp;
    }
}
