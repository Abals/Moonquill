using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Moonquill;

/// <summary>
/// 전역 저수준 키보드 훅(WH_KEYBOARD_LL). 설정창에서 Win+D 같은 시스템 단축키까지
/// 가로채서 기록하기 위해 사용한다. 콜백이 true를 돌려주면 그 키 입력은 삼켜진다.
/// </summary>
internal sealed class KeyboardHook : IDisposable
{
    private const int WH_KEYBOARD_LL = 13;
    private const int WM_KEYDOWN = 0x0100;
    private const int WM_SYSKEYDOWN = 0x0104;
    private const uint LLKHF_INJECTED = 0x10;

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KBDLLHOOKSTRUCT
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private readonly LowLevelKeyboardProc _proc; // GC 방지용 참조 유지
    private readonly Func<Keys, bool> _onKeyDown;
    private IntPtr _hook;

    /// <param name="onKeyDown">실제 키를 누를 때(주입된 입력 제외) 호출. true면 입력을 삼킨다.</param>
    public KeyboardHook(Func<Keys, bool> onKeyDown)
    {
        _onKeyDown = onKeyDown;
        _proc = Callback;
        using var module = Process.GetCurrentProcess().MainModule;
        _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(module?.ModuleName), 0);
    }

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            var data = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
            bool injected = (data.flags & LLKHF_INJECTED) != 0;

            if (!injected && (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN))
            {
                try
                {
                    if (_onKeyDown((Keys)data.vkCode)) return 1;
                }
                catch
                {
                    // 훅 안에서 예외가 나면 키보드 전체가 영향을 받으므로 무시
                }
            }
        }
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
