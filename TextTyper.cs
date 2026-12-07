using System.Diagnostics;
using System.Runtime.InteropServices;
using static Moonquill.NativeMethods;

namespace Moonquill;

/// <summary>SendInput(KEYEVENTF_UNICODE)으로 현재 포커스된 창에 텍스트를 입력한다.</summary>
internal static class TextTyper
{
    private static readonly int[] ModifierVks =
    {
        0x10, // VK_SHIFT
        0x11, // VK_CONTROL
        0x12, // VK_MENU (Alt)
        0x5B, // VK_LWIN
        0x5C, // VK_RWIN
    };

    private const ushort VK_RETURN = 0x0D;
    private const ushort VK_TAB = 0x09;

    private static bool _busy;

    public static async Task TypeAsync(string text)
    {
        if (_busy || string.IsNullOrEmpty(text)) return;
        _busy = true;
        try
        {
            // 사용자가 Ctrl 등을 아직 누르고 있으면 "Ctrl+H" 처럼 해석되므로 손을 뗄 때까지 잠시 기다린다.
            var sw = Stopwatch.StartNew();
            while (AnyModifierDown() && sw.ElapsedMilliseconds < 2000)
                await Task.Delay(10);

            var inputs = new List<INPUT>();

            // 그래도 눌린 상태로 남은 수식키는 강제로 뗀다.
            foreach (int vk in ModifierVks)
                if (IsDown(vk))
                    inputs.Add(Key((ushort)vk, 0, KEYEVENTF_KEYUP));

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                    inputs.Add(Key(VK_RETURN, 0, 0));
                    inputs.Add(Key(VK_RETURN, 0, KEYEVENTF_KEYUP));
                }
                else if (c == '\t')
                {
                    inputs.Add(Key(VK_TAB, 0, 0));
                    inputs.Add(Key(VK_TAB, 0, KEYEVENTF_KEYUP));
                }
                else
                {
                    // 서로게이트 쌍(이모지 등)도 UTF-16 단위로 그대로 보내면 된다.
                    inputs.Add(Key(0, c, KEYEVENTF_UNICODE));
                    inputs.Add(Key(0, c, KEYEVENTF_UNICODE | KEYEVENTF_KEYUP));
                }
            }

            var array = inputs.ToArray();
            SendInput((uint)array.Length, array, Marshal.SizeOf<INPUT>());
        }
        finally
        {
            _busy = false;
        }
    }

    private static INPUT Key(ushort vk, ushort scan, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        U = new InputUnion { ki = new KEYBDINPUT { wVk = vk, wScan = scan, dwFlags = flags } },
    };

    private static bool IsDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    private static bool AnyModifierDown() => ModifierVks.Any(IsDown);
}
