using static Moonquill.NativeMethods;

namespace Moonquill;

/// <summary>
/// 보이지 않는 메시지 전용 창으로 전역 단축키(RegisterHotKey)를 등록하고 WM_HOTKEY를 받는다.
/// </summary>
internal sealed class HotkeyManager : NativeWindow, IDisposable
{
    private static readonly IntPtr HWND_MESSAGE = new(-3);
    private readonly Dictionary<int, HotkeyEntry> _registered = new();
    private int _nextId = 1;

    public event Action<HotkeyEntry>? HotkeyPressed;

    public HotkeyManager()
    {
        CreateHandle(new CreateParams { Parent = HWND_MESSAGE });
    }

    /// <summary>모든 단축키를 등록하고, 등록에 실패한 항목(다른 프로그램이 사용 중 등)을 돌려준다.</summary>
    public List<HotkeyEntry> RegisterAll(IEnumerable<HotkeyEntry> entries)
    {
        UnregisterAll();
        var failed = new List<HotkeyEntry>();

        foreach (var entry in entries)
        {
            int id = _nextId++;
            if (RegisterHotKey(Handle, id, ToNativeModifiers(entry), (uint)entry.Key))
                _registered[id] = entry;
            else
                failed.Add(entry);
        }

        return failed;
    }

    public static uint ToNativeModifiers(HotkeyEntry entry)
    {
        uint mods = MOD_NOREPEAT;
        if (entry.Modifiers.HasFlag(Keys.Control)) mods |= MOD_CONTROL;
        if (entry.Modifiers.HasFlag(Keys.Shift)) mods |= MOD_SHIFT;
        if (entry.Modifiers.HasFlag(Keys.Alt)) mods |= MOD_ALT;
        if (entry.Win) mods |= MOD_WIN;
        return mods;
    }

    /// <summary>지금 이 조합을 등록할 수 있는지(Windows나 다른 프로그램이 쓰고 있지 않은지) 확인한다.</summary>
    public static bool CanRegister(IntPtr hWnd, HotkeyEntry entry)
    {
        const int testId = 0xBFFF;
        if (!RegisterHotKey(hWnd, testId, ToNativeModifiers(entry), (uint)entry.Key)) return false;
        UnregisterHotKey(hWnd, testId);
        return true;
    }

    public void UnregisterAll()
    {
        foreach (int id in _registered.Keys)
            UnregisterHotKey(Handle, id);
        _registered.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && _registered.TryGetValue((int)m.WParam, out var entry))
        {
            HotkeyPressed?.Invoke(entry);
            return;
        }
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
