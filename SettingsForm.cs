using System.Drawing.Drawing2D;
using static Moonquill.NativeMethods;

namespace Moonquill;

/// <summary>
/// 단축키 목록을 표에서 바로 편집하는 설정창.
/// 각 행의 Tag = 단축키 조합(HotkeyEntry, 없으면 null), 두 번째 칸 = 입력할 텍스트.
/// </summary>
internal sealed class SettingsForm : Form
{
    private const int ColKey = 0;
    private const int ColText = 1;

    private readonly DataGridView _grid;
    private readonly ModernButton _removeButton;
    private readonly PictureBox _logo;
    private readonly Font _chipFont = Theme.UiFont(9f, FontStyle.Bold);
    private readonly Font _placeholderFont = Theme.UiFont(9.75f);
    private readonly KeyboardHook _hook;
    private bool _dirty;

    /// <summary>저장(OK)으로 닫혔을 때의 단축키 목록.</summary>
    public List<HotkeyEntry> Result { get; private set; } = new();

    public SettingsForm(IEnumerable<HotkeyEntry> entries)
    {
        SuspendLayout();

        // 96 DPI 기준으로 크기를 적고, 실제 화면 배율(125%, 150% …)에 맞게 자동으로 키운다.
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = Theme.UiFont(9.75f);
        ForeColor = Theme.Text;
        BackColor = Theme.Background;
        Text = $"{AppInfo.Name} 설정";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(640, 470);
        MinimumSize = new Size(520, 380);
        MaximizeBox = false;
        Icon = TrayIcons.Create(true, 32);

        // ── 머리말: 로고 + 이름 + 소개 ─────────────────────────────
        _logo = new PictureBox { Size = new Size(44, 44), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0) };
        var title = new Label { Text = AppInfo.Name, AutoSize = true, Font = Theme.UiFont(15f, FontStyle.Bold), ForeColor = Theme.Text, Margin = new Padding(0) };
        var tagline = new Label { Text = AppInfo.Tagline, AutoSize = true, Font = Theme.UiFont(9.25f), ForeColor = Theme.TextMuted, Margin = new Padding(1, 0, 0, 0) };
        var titles = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(12, 0, 0, 0),
        };
        titles.Controls.AddRange(new Control[] { title, tagline });

        var header = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 16) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.Controls.Add(_logo, 0, 0);
        header.Controls.Add(titles, 1, 0);

        // ── 단축키 표 ─────────────────────────────
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            BackgroundColor = Theme.Background,
            GridColor = Theme.Divider,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            EnableHeadersVisualStyles = false,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,     // 행 추가는 + 버튼
            AllowUserToDeleteRows = false,  // 행 삭제는 − 버튼
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            EditMode = DataGridViewEditMode.EditOnEnter,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            Margin = new Padding(0),
        };
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Surface,
            ForeColor = Theme.TextMuted,
            SelectionBackColor = Theme.Surface,
            SelectionForeColor = Theme.TextMuted,
            Font = Theme.UiFont(9f, FontStyle.Bold),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Background,
            ForeColor = Theme.Text,
            SelectionBackColor = Theme.AccentSoft,
            SelectionForeColor = Theme.Text,
            Font = Theme.UiFont(10f),
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            WrapMode = DataGridViewTriState.False,
        };
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "단축키",
            ReadOnly = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 40,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "입력할 텍스트",
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            FillWeight = 60,
            SortMode = DataGridViewColumnSortMode.NotSortable,
        });
        _grid.CellPainting += OnCellPainting;
        _grid.CellValueChanged += (_, e) => { if (e.RowIndex >= 0) _dirty = true; };
        _grid.CurrentCellChanged += (_, _) => { UpdateButtons(); _grid.InvalidateColumn(ColKey); };
        _grid.Enter += (_, _) => _grid.InvalidateColumn(ColKey);
        _grid.Leave += (_, _) => _grid.InvalidateColumn(ColKey);
        _grid.EditingControlShowing += (_, e) =>
        {
            if (e.Control is TextBox tb)
            {
                tb.BackColor = Theme.Background;
                tb.ForeColor = Theme.Text;
                tb.Multiline = false; // Enter = 입력 완료
            }
        };

        // 표를 1px 테두리 카드처럼 감싼다
        var card = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = Theme.Border, Margin = new Padding(0) };
        card.Controls.Add(_grid);

        // ── + / − 버튼과 안내 ─────────────────────────────
        var addButton = new ModernButton { Variant = ModernButton.Kind.Icon, Glyph = ModernButton.IconGlyph.Plus, Size = new Size(34, 34), Margin = new Padding(0, 0, 6, 0) };
        _removeButton = new ModernButton { Variant = ModernButton.Kind.Icon, Glyph = ModernButton.IconGlyph.Minus, Size = new Size(34, 34), Margin = new Padding(0) };
        addButton.Click += (_, _) => AddNewRow();
        _removeButton.Click += (_, _) => { if (_grid.CurrentRow != null) DeleteRow(_grid.CurrentRow); };
        var tips = new ToolTip();
        tips.SetToolTip(addButton, "단축키 추가");
        tips.SetToolTip(_removeButton, "선택한 단축키 삭제");

        var rowButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Anchor = AnchorStyles.Left };
        rowButtons.Controls.AddRange(new Control[] { addButton, _removeButton });

        var hint = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.TextMuted,
            Font = Theme.UiFont(9f),
            Margin = new Padding(12, 0, 0, 0),
            Text = "단축키 칸을 선택하고 키 조합을 누르세요  ·  Backspace로 지우기",
        };

        var toolbar = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 10, 0, 0) };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.Controls.Add(rowButtons, 0, 0);
        toolbar.Controls.Add(hint, 1, 0);

        // ── 저장 / 닫기 ─────────────────────────────
        var saveButton = new ModernButton { Text = "저장", Variant = ModernButton.Kind.Primary, Size = new Size(100, 38), Margin = new Padding(8, 0, 0, 0) };
        var closeButton = new ModernButton { Text = "닫기", Variant = ModernButton.Kind.Secondary, Size = new Size(100, 38), Margin = new Padding(0) };
        saveButton.Click += (_, _) => Save();
        closeButton.Click += (_, _) => Close();

        var footer = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            FlowDirection = FlowDirection.LeftToRight,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, 20, 0, 0),
        };
        footer.Controls.AddRange(new Control[] { closeButton, saveButton });

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(24, 20, 24, 20),
            BackColor = Theme.Background,
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // 창 너비를 넘지 않도록
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(header, 0, 0);
        root.Controls.Add(card, 0, 1);
        root.Controls.Add(toolbar, 0, 2);
        root.Controls.Add(footer, 0, 3);
        Controls.Add(root);

        foreach (var entry in entries)
            AddRow(entry.Clone(), entry.Text);
        if (_grid.Rows.Count == 0)
            AddRow(null, "");
        _dirty = false;

        ResumeLayout(false);
        PerformLayout();

        _hook = new KeyboardHook(OnHookKeyDown);
    }

    private int S(int logical) => LogicalToDeviceUnits(logical);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.StyleWindow(Handle, Theme.Background);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        // 픽셀 단위 값들은 자동 배율 조정이 안 되므로 여기서 직접 맞춘다.
        _logo.Image = TrayIcons.LogoBitmap(_logo.Width);
        _grid.ColumnHeadersHeight = S(38);
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(S(12), 0, 0, 0);
        _grid.DefaultCellStyle.Padding = new Padding(S(12), 0, S(12), 0);
        _grid.RowTemplate.Height = S(46);
        foreach (DataGridViewRow row in _grid.Rows) row.Height = S(46);

        // 배율이 커서 창이 화면보다 커지면 화면 안에 들어오게 줄인다.
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;

        if (_grid.Rows.Count > 0)
            _grid.CurrentCell = _grid.Rows[0].Cells[ColKey];
        UpdateButtons();
    }

    protected override void OnActivated(EventArgs e) { base.OnActivated(e); _grid.InvalidateColumn(ColKey); }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); _grid.InvalidateColumn(ColKey); }

    // ───────────────────────── 행 관리 ─────────────────────────

    private DataGridViewRow AddRow(HotkeyEntry? combo, string text)
    {
        int i = _grid.Rows.Add("", text); // 단축키 칸은 CellPainting에서 Tag를 보고 그린다
        var row = _grid.Rows[i];
        row.Tag = combo;
        if (IsHandleCreated) row.Height = S(46);
        return row;
    }

    private void AddNewRow()
    {
        _grid.EndEdit();
        var row = AddRow(null, "");
        _dirty = true;
        _grid.CurrentCell = row.Cells[ColKey];
        _grid.Focus();
    }

    private static string RowText(DataGridViewRow row) => row.Cells[ColText].Value as string ?? "";

    private static bool IsBlank(DataGridViewRow row) => row.Tag == null && RowText(row).Length == 0;

    private void SetHotkey(DataGridViewRow row, Keys mods, bool win, Keys key)
    {
        if (row.Index < 0) return; // 그 사이 삭제된 행
        row.Tag = new HotkeyEntry { Modifiers = mods, Win = win, Key = key };
        _grid.InvalidateRow(row.Index);
        _dirty = true;
    }

    private void ClearHotkey(DataGridViewRow row)
    {
        if (row.Index < 0 || row.Tag == null) return;
        row.Tag = null;
        _grid.InvalidateRow(row.Index);
        _dirty = true;
    }

    private void DeleteRow(DataGridViewRow row)
    {
        if (row.Index < 0) return;
        _grid.EndEdit();
        _grid.Rows.Remove(row);
        _dirty = true;
        UpdateButtons();
        _grid.Focus();
    }

    private void UpdateButtons() => _removeButton.Enabled = _grid.CurrentRow != null;

    // ───────────────────────── 그리기 ─────────────────────────

    private bool IsListening(int rowIndex) =>
        _grid.ContainsFocus && Form.ActiveForm == this &&
        _grid.CurrentCell is { ColumnIndex: ColKey } c && c.RowIndex == rowIndex;

    private void OnCellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        var g = e.Graphics;
        if (g == null) return;

        // 머리글: 아래쪽에 얇은 구분선
        if (e.RowIndex < 0)
        {
            e.Paint(e.CellBounds, DataGridViewPaintParts.All);
            using var p = new Pen(Theme.Border);
            g.DrawLine(p, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
            e.Handled = true;
            return;
        }

        bool selected = (e.State & DataGridViewElementStates.Selected) != 0;

        // 비어 있는 텍스트 칸에는 흐린 안내 문구
        if (e.ColumnIndex == ColText)
        {
            if (RowText(_grid.Rows[e.RowIndex]).Length > 0) return;
            e.PaintBackground(e.CellBounds, selected);
            var r = new Rectangle(e.CellBounds.X + S(12), e.CellBounds.Y, e.CellBounds.Width - S(24), e.CellBounds.Height - 1);
            TextRenderer.DrawText(g, "입력할 문구를 적으세요", _placeholderFont, r, Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            e.Handled = true;
            return;
        }

        if (e.ColumnIndex != ColKey) return;

        e.PaintBackground(e.CellBounds, selected);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = e.CellBounds;
        bool listening = IsListening(e.RowIndex);
        var combo = _grid.Rows[e.RowIndex].Tag as HotkeyEntry;
        int x = bounds.X + S(12);

        if (listening)
        {
            // "지금 키를 기다리는 중" 표시: 강조색 둥근 테두리
            var ring = new RectangleF(bounds.X + S(5), bounds.Y + S(6), bounds.Width - S(10), bounds.Height - S(13));
            using var path = Theme.RoundedRect(ring, S(8));
            using var b = new SolidBrush(Theme.Background);
            using var p = new Pen(Theme.Accent, S(2) * 0.75f);
            g.FillPath(b, path);
            g.DrawPath(p, path);
        }

        if (combo == null)
        {
            string text = listening ? "키 조합을 눌러 주세요…" : "단축키 없음";
            var rect = new Rectangle(x, bounds.Y, bounds.Width - S(20), bounds.Height - 1);
            TextRenderer.DrawText(g, text, _placeholderFont, rect, listening ? Theme.Accent : Theme.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        }
        else
        {
            DrawKeyChips(g, combo.Parts, x, bounds);
        }

        e.Handled = true;
    }

    /// <summary>각 키를 키보드 자판처럼 생긴 칩으로 그린다: [Ctrl] + [1]</summary>
    private void DrawKeyChips(Graphics g, List<string> parts, int x, Rectangle bounds)
    {
        int h = S(26), depth = S(2), radius = S(6);
        int y = bounds.Y + (bounds.Height - h) / 2;
        int plusWidth = S(16);
        const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        using var face = new SolidBrush(Theme.Background);
        using var edge = new SolidBrush(Theme.ChipBorder);
        using var outline = new Pen(Theme.ChipBorder);

        for (int i = 0; i < parts.Count; i++)
        {
            if (i > 0)
            {
                TextRenderer.DrawText(g, "+", _chipFont, new Rectangle(x, y, plusWidth, h), Theme.TextMuted, flags);
                x += plusWidth;
            }

            int w = Math.Max(h, TextRenderer.MeasureText(g, parts[i], _chipFont, Size.Empty, flags).Width + S(18));
            if (x + w > bounds.Right - S(8)) break; // 칸을 넘어가면 그만 그림

            using (var bottom = Theme.RoundedRect(new RectangleF(x, y + depth, w, h - depth), radius))
                g.FillPath(edge, bottom);                     // 자판 아래쪽 두께
            using (var top = Theme.RoundedRect(new RectangleF(x, y, w, h - depth), radius))
            {
                g.FillPath(face, top);
                g.DrawPath(outline, top);
            }
            TextRenderer.DrawText(g, parts[i], _chipFont, new Rectangle(x, y, w, h - depth), Theme.Text, flags);
            x += w;
        }
    }

    // ───────────────────────── 단축키 입력 ─────────────────────────

    /// <summary>설정창이 앞에 있고 표의 단축키 칸이 선택돼 있을 때만 키를 가로챈다.</summary>
    private bool IsCaptureActive() =>
        IsHandleCreated &&
        GetForegroundWindow() == Handle &&
        _grid.ContainsFocus &&
        !_grid.IsCurrentCellInEditMode &&
        _grid.CurrentCell is { ColumnIndex: ColKey };

    private static bool IsDown(int vk) => (GetAsyncKeyState(vk) & 0x8000) != 0;

    /// <summary>저수준 훅 콜백. true를 돌려주면 키 입력을 삼킨다 (Win+D 같은 시스템 동작도 막힘).</summary>
    private bool OnHookKeyDown(Keys key)
    {
        if (!IsCaptureActive() || HotkeyText.IsModifierKey(key)) return false;

        // 수식키 자체는 통과시키므로 시스템 키 상태에 정확히 반영돼 있다.
        bool ctrl = IsDown(0x11), shift = IsDown(0x10), alt = IsDown(0x12);
        bool win = IsDown(0x5B) || IsDown(0x5C);
        var mods = (ctrl ? Keys.Control : Keys.None) | (shift ? Keys.Shift : Keys.None) | (alt ? Keys.Alt : Keys.None);
        var row = _grid.CurrentRow;
        if (row == null) return false;

        if (mods == Keys.None && !win)
        {
            if (key == Keys.Back)
            {
                BeginInvoke(() => ClearHotkey(row));
                return true;
            }
            if (!HotkeyText.IsFunctionKey(key)) return false; // 방향키, Enter, Tab 등은 표 이동에 사용
        }

        // 창 전환(Alt+Tab)과 거꾸로 이동(Shift+Tab)은 그대로 둔다.
        if (key == Keys.Tab && !win && !ctrl) return false;

        BeginInvoke(() =>
        {
            // Alt/Win을 뗄 때 메뉴 모드나 시작 메뉴가 열리지 않도록 의미 없는 키를 하나 끼워 넣는다.
            if (alt || win) SendDummyKey();
            SetHotkey(row, mods, win, key);
        });
        return true;
    }

    private static void SendDummyKey()
    {
        const ushort VK_UNASSIGNED = 0xE8;
        var inputs = new[]
        {
            new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = VK_UNASSIGNED } } },
            new INPUT { type = INPUT_KEYBOARD, U = new InputUnion { ki = new KEYBDINPUT { wVk = VK_UNASSIGNED, dwFlags = KEYEVENTF_KEYUP } } },
        };
        SendInput((uint)inputs.Length, inputs, System.Runtime.InteropServices.Marshal.SizeOf<INPUT>());
    }

    // ───────────────────────── 저장 / 닫기 ─────────────────────────

    private void Save()
    {
        _grid.EndEdit();

        var result = new List<HotkeyEntry>();
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (IsBlank(row)) continue; // 아무것도 안 적은 행은 무시
            var combo = row.Tag as HotkeyEntry;
            string text = RowText(row);

            if (combo == null) { Fail(row, ColKey, "단축키를 지정하세요."); return; }
            if (text.Length == 0) { Fail(row, ColText, $"'{combo.Display}'에 입력할 텍스트를 적으세요."); return; }

            bool hasMod = combo.Modifiers != Keys.None || combo.Win;
            if (!hasMod && !HotkeyText.IsFunctionKey(combo.Key))
            { Fail(row, ColKey, "Ctrl, Alt, Shift, Windows 키 중 하나 이상과 함께 눌러야 합니다.\n(F1~F24 키는 단독 사용 가능)"); return; }
            if (combo.Modifiers == Keys.Shift && !combo.Win && !HotkeyText.IsFunctionKey(combo.Key))
            { Fail(row, ColKey, "Shift만 쓰는 조합은 일반 글자 입력과 겹칩니다. Ctrl, Alt 또는 Windows 키를 함께 쓰세요."); return; }
            if (result.Any(r => r.SameCombo(combo)))
            { Fail(row, ColKey, $"'{combo.Display}' 단축키가 두 번 들어 있습니다."); return; }

            result.Add(new HotkeyEntry { Modifiers = combo.Modifiers, Win = combo.Win, Key = combo.Key, Text = text });
        }

        // 설정창이 열린 동안 이 프로그램의 단축키는 해제돼 있으므로, 실패하면 Windows나 다른 프로그램이 쓰는 것이다.
        var taken = result.Where(r => !HotkeyManager.CanRegister(Handle, r)).Select(r => r.Display).ToList();
        if (taken.Count > 0)
        {
            var answer = MessageBox.Show(this,
                "다음 단축키는 Windows나 다른 프로그램이 이미 쓰고 있어서 동작하지 않습니다:\n\n" +
                string.Join("\n", taken) + "\n\n그래도 저장할까요?",
                AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes) return;
        }

        Result = result;
        _dirty = false;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Fail(DataGridViewRow row, int column, string message)
    {
        _grid.CurrentCell = row.Cells[column];
        _grid.Focus();
        MessageBox.Show(this, message, AppInfo.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _grid.EndEdit();
        if (DialogResult != DialogResult.OK && _dirty && e.CloseReason == CloseReason.UserClosing)
        {
            var answer = MessageBox.Show(this, "저장하지 않은 변경 내용이 있습니다.\n저장하지 않고 닫을까요?",
                AppInfo.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _hook.Dispose();
        _chipFont.Dispose();
        _placeholderFont.Dispose();
        _logo.Image?.Dispose();
        base.OnFormClosed(e);
    }
}
