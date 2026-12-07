using System.Text.Json;
using System.Text.Json.Serialization;

namespace Moonquill;

/// <summary>단축키 하나와 그 단축키가 입력할 텍스트.</summary>
public sealed class HotkeyEntry
{
    /// <summary>Keys.Control / Keys.Shift / Keys.Alt 조합.</summary>
    public Keys Modifiers { get; set; }

    /// <summary>수식키를 제외한 실제 키 (예: Keys.D1).</summary>
    public Keys Key { get; set; }

    /// <summary>Windows 키 포함 여부 (Keys 열거형에는 Win 수식키가 없어 따로 저장).</summary>
    public bool Win { get; set; }

    public string Text { get; set; } = "";

    [JsonIgnore]
    public string Display => HotkeyText.Format(Modifiers, Win, Key);

    [JsonIgnore]
    public List<string> Parts => HotkeyText.Parts(Modifiers, Win, Key);

    public HotkeyEntry Clone() => new() { Modifiers = Modifiers, Win = Win, Key = Key, Text = Text };

    public bool SameCombo(HotkeyEntry other) =>
        Modifiers == other.Modifiers && Win == other.Win && Key == other.Key;
}

public sealed class AppSettings
{
    public bool Enabled { get; set; } = true;
    public List<HotkeyEntry> Hotkeys { get; set; } = new();

    private static readonly string AppData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    private static readonly string Dir = Path.Combine(AppData, "Moonquill");

    /// <summary>이전 이름(HotKeys, MoonHotKeys)일 때 쓰던 설정 파일. 새 파일이 없으면 이걸 읽어 온다.</summary>
    private static readonly string[] LegacyFilePaths =
    {
        Path.Combine(AppData, "MoonHotKeys", "settings.json"),
        Path.Combine(AppData, "HotKeys", "settings.json"),
    };

    public static string FilePath { get; } = Path.Combine(Dir, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static AppSettings Load()
    {
        try
        {
            string? path = File.Exists(FilePath) ? FilePath : LegacyFilePaths.FirstOrDefault(File.Exists);
            if (path != null)
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions);
                if (loaded != null) return loaded;
            }
        }
        catch
        {
            // 손상된 설정 파일은 기본값으로 대체
        }

        return new AppSettings
        {
            Hotkeys = { new HotkeyEntry { Modifiers = Keys.Control, Key = Keys.D1, Text = "Hello" } },
        };
    }

    public void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, JsonOptions));
    }
}

public static class HotkeyText
{
    public static string Format(Keys modifiers, bool win, Keys key) => string.Join(" + ", Parts(modifiers, win, key));

    /// <summary>표시용 키 이름 목록 (예: ["Ctrl", "1"]).</summary>
    public static List<string> Parts(Keys modifiers, bool win, Keys key)
    {
        var parts = new List<string>();
        if (win) parts.Add("Win");
        if (modifiers.HasFlag(Keys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(Keys.Shift)) parts.Add("Shift");
        if (modifiers.HasFlag(Keys.Alt)) parts.Add("Alt");
        if (key != Keys.None) parts.Add(KeyName(key));
        return parts;
    }

    public static string KeyName(Keys key) => key switch
    {
        >= Keys.D0 and <= Keys.D9 => ((char)('0' + (key - Keys.D0))).ToString(),
        >= Keys.NumPad0 and <= Keys.NumPad9 => "Num " + (key - Keys.NumPad0),
        Keys.OemMinus => "-",
        Keys.Oemplus => "=",
        Keys.Oemcomma => ",",
        Keys.OemPeriod => ".",
        Keys.OemQuestion => "/",
        Keys.OemSemicolon => ";",
        Keys.OemQuotes => "'",
        Keys.OemOpenBrackets => "[",
        Keys.OemCloseBrackets => "]",
        Keys.OemPipe => "\\",
        Keys.Oemtilde => "`",
        Keys.Multiply => "Num *",
        Keys.Add => "Num +",
        Keys.Subtract => "Num -",
        Keys.Divide => "Num /",
        Keys.Decimal => "Num .",
        Keys.Next => "PageDown",
        Keys.Prior => "PageUp",
        Keys.Return => "Enter",
        _ => key.ToString(),
    };

    public static bool IsModifierKey(Keys key) => key is
        Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey or
        Keys.ControlKey or Keys.LControlKey or Keys.RControlKey or
        Keys.Menu or Keys.LMenu or Keys.RMenu or
        Keys.LWin or Keys.RWin;

    public static bool IsFunctionKey(Keys key) => key is >= Keys.F1 and <= Keys.F24;
}
