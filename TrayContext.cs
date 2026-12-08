namespace Moonquill;

internal sealed class TrayContext : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu;
    private readonly MenuRenderer _renderer = new();
    private readonly HotkeyManager _hotkeys = new();
    private readonly Icon _iconOn = TrayIcons.Create(true);
    private readonly Icon _iconOff = TrayIcons.Create(false);

    private readonly ToolStripLabel _statusLabel;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly Bitmap _dotOn, _dotOff, _playImage, _pauseImage;

    private AppSettings _settings = AppSettings.Load();
    private SettingsForm? _settingsForm;

    public TrayContext(bool openSettings = false)
    {
        float scale = Theme.SystemScale;
        int Px(float v) => (int)Math.Round(v * scale);
        int glyph = Px(16);

        _dotOn = TrayIcons.MenuGlyph(TrayIcons.Glyph.Dot, glyph, Theme.Success);
        _dotOff = TrayIcons.MenuGlyph(TrayIcons.Glyph.Dot, glyph, Theme.Idle);
        _playImage = TrayIcons.MenuGlyph(TrayIcons.Glyph.Play, glyph, Theme.Accent);
        _pauseImage = TrayIcons.MenuGlyph(TrayIcons.Glyph.Pause, glyph, Theme.Accent);

        // 메뉴 항목 높이를 넉넉하게 (Padding을 쓰면 글자와 아이콘 줄이 어긋나서 크기를 직접 지정)
        var itemSize = new Size(Px(210), Px(34));

        var titleLabel = new ToolStripLabel(AppInfo.Name, TrayIcons.LogoBitmap(glyph))
        {
            Font = Theme.UiFont(10f, FontStyle.Bold),
            Padding = new Padding(0, Px(4), 0, 0),
            ImageScaling = ToolStripItemImageScaling.None,
        };
        // 버전 줄: 아래 상태 줄과 글자 시작 위치를 맞추려고 빈 그림을 같은 크기로 넣는다.
        var versionLabel = new ToolStripLabel($"버전 {AppInfo.Version}", new Bitmap(glyph, glyph))
        {
            Tag = "muted",
            Font = Theme.UiFont(9f),
            ImageScaling = ToolStripItemImageScaling.None,
        };
        _statusLabel = new ToolStripLabel
        {
            Tag = "muted",
            Font = Theme.UiFont(9f),
            Padding = new Padding(0, 0, 0, Px(4)),
            ImageScaling = ToolStripItemImageScaling.None,
        };

        _toggleItem = new ToolStripMenuItem("", null, (_, _) => SetEnabled(!_settings.Enabled)) { AutoSize = false, Size = itemSize };
        var settingsItem = new ToolStripMenuItem("설정", TrayIcons.MenuGlyph(TrayIcons.Glyph.Gear, glyph, Theme.TextMuted), (_, _) => OpenSettings())
        {
            AutoSize = false,
            Size = itemSize,
        };
        var exitItem = new ToolStripMenuItem("종료", TrayIcons.MenuGlyph(TrayIcons.Glyph.Power, glyph, Theme.Danger), (_, _) => ExitThread())
        {
            AutoSize = false,
            Size = itemSize,
        };

        _menu = new ContextMenuStrip
        {
            Renderer = _renderer,
            Font = Theme.UiFont(9.75f),
            ShowCheckMargin = false,
            ShowImageMargin = true,
            ImageScalingSize = new Size(glyph, glyph),
            Padding = new Padding(Px(4), Px(6), Px(4), Px(6)),
            MinimumSize = new Size(Px(200), 0),
        };
        _menu.Items.AddRange(new ToolStripItem[]
        {
            titleLabel,
            versionLabel,
            _statusLabel,
            new ToolStripSeparator(),
            _toggleItem,
            settingsItem,
            new ToolStripSeparator(),
            exitItem,
        });
        // Windows 11에서는 메뉴 모서리를 둥글게 (그때는 시스템이 테두리를 그림)
        _menu.Opening += (_, _) => _renderer.SystemBorder = Theme.RoundPopup(_menu.Handle);

        _tray = new NotifyIcon { ContextMenuStrip = _menu, Visible = true };
        _tray.MouseDoubleClick += (_, e) => { if (e.Button == MouseButtons.Left) OpenSettings(); };

        _hotkeys.HotkeyPressed += entry => _ = TextTyper.TypeAsync(entry.Text);

        ApplyState(showErrors: true);

        if (openSettings)
            OpenSettings();    }

    private void SetEnabled(bool enabled)
    {
        _settings.Enabled = enabled;
        TrySave();
        ApplyState(showErrors: true);
    }

    /// <summary>현재 설정에 맞게 단축키를 등록/해제하고 아이콘·메뉴를 갱신한다.</summary>
    private void ApplyState(bool showErrors)
    {
        bool editing = _settingsForm != null;
        bool running = _settings.Enabled;

        // 설정창이 열려 있는 동안은 단축키 입력을 받을 수 있도록 등록을 잠시 해제한다.
        if (running && !editing)
        {
            var failed = _hotkeys.RegisterAll(_settings.Hotkeys);
            if (failed.Count > 0 && showErrors)
            {
                _tray.ShowBalloonTip(5000, "단축키 등록 실패",
                    "다른 프로그램이 이미 사용 중인 단축키입니다:\n" +
                    string.Join(", ", failed.Select(f => f.Display)),
                    ToolTipIcon.Warning);
            }
        }
        else
        {
            _hotkeys.UnregisterAll();
        }

        int count = _settings.Hotkeys.Count;
        _tray.Icon = running ? _iconOn : _iconOff;
        _tray.Text = running ? $"{AppInfo.Name} · 실행 중 (단축키 {count}개)" : $"{AppInfo.Name} · 중지됨";
        _statusLabel.Text = running ? $"실행 중 · 단축키 {count}개" : "중지됨";
        _statusLabel.Image = running ? _dotOn : _dotOff;
        _toggleItem.Text = running ? "실행 중지" : "실행";
        _toggleItem.Image = running ? _pauseImage : _playImage;
    }

    private void OpenSettings()
    {
        if (_settingsForm != null)
        {
            _settingsForm.Activate();
            return;
        }

        _settingsForm = new SettingsForm(_settings.Hotkeys);
        ApplyState(showErrors: false); // 편집 중에는 단축키 해제

        _settingsForm.FormClosed += (_, _) =>
        {
            var form = _settingsForm!;
            _settingsForm = null;

            if (form.DialogResult == DialogResult.OK)
            {
                _settings.Hotkeys = form.Result;
                TrySave();
            }

            form.Dispose();
            ApplyState(showErrors: true);
        };

        _settingsForm.Show();
        _settingsForm.Activate();
    }

    private void TrySave()
    {
        try
        {
            _settings.Save();
        }
        catch (Exception ex)
        {
            MessageBox.Show("설정을 저장하지 못했습니다.\n" + ex.Message, AppInfo.Name,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void ExitThreadCore()
    {
        _settingsForm?.Close();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _menu.Dispose();
        _iconOn.Dispose();
        _iconOff.Dispose();
        base.ExitThreadCore();
    }
}
