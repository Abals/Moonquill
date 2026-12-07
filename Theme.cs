using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Moonquill;

/// <summary>앱 전체에서 쓰는 색·글꼴·도형 도우미.</summary>
internal static class Theme
{
    // 밤하늘 느낌의 인디고 계열 강조색
    public static readonly Color Accent = Color.FromArgb(91, 75, 219);
    public static readonly Color AccentHover = Color.FromArgb(78, 62, 204);
    public static readonly Color AccentPressed = Color.FromArgb(64, 50, 178);
    public static readonly Color AccentSoft = Color.FromArgb(240, 237, 254);
    public static readonly Color AccentSoftHover = Color.FromArgb(229, 224, 252);

    public static readonly Color Background = Color.White;
    public static readonly Color Surface = Color.FromArgb(248, 248, 252);
    public static readonly Color Border = Color.FromArgb(229, 229, 239);
    public static readonly Color Divider = Color.FromArgb(240, 240, 246);
    public static readonly Color Text = Color.FromArgb(28, 27, 45);
    public static readonly Color TextMuted = Color.FromArgb(112, 112, 134);

    public static readonly Color Success = Color.FromArgb(32, 170, 104);
    public static readonly Color Idle = Color.FromArgb(160, 160, 176);
    public static readonly Color Danger = Color.FromArgb(214, 64, 69);

    public static readonly Color ChipBack = Color.FromArgb(245, 244, 251);
    public static readonly Color ChipBorder = Color.FromArgb(214, 210, 236);

    public const string FontFamily = "Segoe UI";

    public static Font UiFont(float size, FontStyle style = FontStyle.Regular) => new(FontFamily, size, style);

    public static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        var path = new GraphicsPath();
        if (d <= 0)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>시스템(주 모니터) DPI 배율. 부모 창이 없는 트레이 메뉴 크기 계산용.</summary>
    public static float SystemScale
    {
        get
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return g.DpiX / 96f;
        }
    }

    // ───────── Windows 11 창 꾸미기 (지원하지 않는 Windows에서는 조용히 무시됨) ─────────

    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWCP_ROUND = 2;
    private const int DWMWCP_ROUNDSMALL = 3;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    /// <summary>제목 표시줄을 창 배경색과 같게 칠해서 한 덩어리처럼 보이게 한다.</summary>
    public static void StyleWindow(IntPtr hwnd, Color caption)
    {
        int color = ToColorRef(caption);
        DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref color, sizeof(int));
        int border = ToColorRef(Border);
        DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref border, sizeof(int));
        int corner = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
    }

    /// <summary>팝업 메뉴 모서리를 둥글게. 성공하면 true (Windows 11).</summary>
    public static bool RoundPopup(IntPtr hwnd)
    {
        int corner = DWMWCP_ROUNDSMALL;
        return DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int)) == 0;
    }
}
