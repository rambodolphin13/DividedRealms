namespace OfflineDaoc.Launcher;

/// <summary>
/// DR-535 / DR-575: the Game page's LOOT card, under the XP rates. "Loot drop rate" (Live, 1x, 2x, 5x, 10x) and
/// "Random item bonus lines" (Standard, up to 8, up to 10), written to runtime/server/loot-rules.json by LootSettings.
/// Like the XP rates, a choice is saved at once and only while the server is stopped; each row shows what the file
/// holds now and a RESET link back to the default (Live, Standard). Drawn like the Server rules page.
/// </summary>
internal sealed class LootSettingsControl : UserControl
{
    private const int LabelColumn = 210, ControlColumn = 135, ResetColumn = 70, TitleRow = 48, Row = 48, StatusRow = 40;
    private static readonly Font LabelFont = new("Georgia", 9f, FontStyle.Bold);
    private static readonly Font DescriptionFont = new("Georgia", 9.25f, FontStyle.Bold);
    private static readonly Font TitleFont = new("Georgia", 13f, FontStyle.Bold);
    private static readonly Font InputFont = new("Georgia", 8.25f);
    private static readonly Font StatusFont = new("Georgia", 9f, FontStyle.Bold | FontStyle.Italic);

    private readonly string _path;
    private readonly Func<bool> _serverStopped;
    private readonly ComboBox _rate = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 108, AccessibleName = "Loot drop rate" };
    private readonly ComboBox _lines = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 108, AccessibleName = "Random item bonus lines" };
    private readonly Label _rateText = Description(), _linesText = Description();
    private readonly LinkLabel _rateReset = Reset("Reset loot drop rate"), _linesReset = Reset("Reset random item bonus lines");
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = StatusFont };
    private readonly System.Windows.Forms.Timer _poll = new() { Interval = 2000 };
    private LootSettingsState? _state;
    private string? _loadError;
    private string _notice = "";
    private bool _noticeIsError, _loading, _lastStopped = true;

    public static int CardHeight => TitleRow + 2 * Row + StatusRow + 40;

    public LootSettingsControl(string path, Func<bool> serverStopped)
    {
        _path = path;
        _serverStopped = serverStopped;
        Dock = DockStyle.Top;
        Height = CardHeight;
        BackColor = DaocTheme.Panel;
        Padding = Padding.Empty;  // full width, like the docked OPTIONS card above it
        var card = new InsetPanel { Dock = DockStyle.Fill, Padding = new Padding(20), Accent = DaocTheme.Gold };
        Controls.Add(card);

        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumn));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ControlColumn));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ResetColumn));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, TitleRow));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Row));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Row));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var title = new Label { AutoSize = true, Text = "LOOT", Font = TitleFont, ForeColor = DaocTheme.GoldLight, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 0) };
        grid.Controls.Add(title, 0, 0);
        grid.SetColumnSpan(title, 4);

        StyleInput(_rate);
        _rate.Items.AddRange(LootSettings.Rates.Cast<object>().ToArray());
        StyleInput(_lines);
        _lines.Items.AddRange(LootSettings.Lines.Cast<object>().ToArray());
        AddRow(grid, 1, "LOOT DROP RATE", _rate, _rateText, _rateReset);
        AddRow(grid, 2, "RANDOM ITEM BONUS LINES", _lines, _linesText, _linesReset);
        grid.Controls.Add(_status, 0, 3);
        grid.SetColumnSpan(_status, 4);
        card.Controls.Add(grid);

        _rate.SelectedIndexChanged += (_, _) => Chosen();
        _lines.SelectedIndexChanged += (_, _) => Chosen();
        _rateReset.LinkClicked += (_, _) => { _rate.SelectedItem = LootSettings.LiveRate; };
        _linesReset.LinkClicked += (_, _) => { _lines.SelectedItem = LootSettings.StandardLines; };

        LoadSettings();
        _poll.Tick += (_, _) => UpdateState();
        _poll.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _poll.Dispose();
        base.Dispose(disposing);
    }

    /// <summary>What the file holds (null when it could not be read).</summary>
    internal LootSettingsState? State => _state;

    internal string StatusText => _status.Text;

    private void LoadSettings()
    {
        try
        {
            _state = LootSettings.Load(_path);
            _loadError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            _state = null;
            _loadError = "CANNOT READ " + LootSettings.FileName + ", so the loot settings can't be changed here: " + ex.Message;
        }
        _loading = true;
        try
        {
            Select(_rate, _state?.Rate);
            Select(_lines, _state?.Lines);
        }
        finally { _loading = false; }
        UpdateState();
    }

    /// <summary>A custom value (no preset) shows as no selection, with its numbers in the description.</summary>
    private static void Select(ComboBox box, object? item) => box.SelectedIndex = item == null ? -1 : box.Items.IndexOf(item);

    private void Chosen()
    {
        if (_loading || _state == null) return;
        var rate = _rate.SelectedItem as LootRatePreset ?? _state.Rate;
        var lines = _lines.SelectedItem as BonusLinesPreset ?? _state.Lines;
        // a row left custom keeps its own values: write it only when the player picked a preset for it
        if ((rate == null || rate == _state.Rate) && (lines == null || lines == _state.Lines)) return;
        try
        {
            if (rate == null || lines == null)
                SaveKeepingCustom(rate, lines);
            else
                LootSettings.Save(_path, rate, lines, _serverStopped);
            _notice = "SAVED. The server uses it at its next start.";
            _noticeIsError = false;
        }
        catch (Exception ex)
        {
            _notice = "NOT SAVED: " + ex.Message;
            _noticeIsError = true;
        }
        LoadSettings();
    }

    /// <summary>One row is custom (a hand edit): write the other row's choice and leave the custom values as they are.</summary>
    private void SaveKeepingCustom(LootRatePreset? rate, BonusLinesPreset? lines)
    {
        var state = _state!;
        var keepRate = rate ?? new LootRatePreset("custom", "Custom", state.ChanceMultiplier, state.XpLink, state.XpMax, "");
        var keepLines = lines ?? new BonusLinesPreset(state.MaxBonusLines, "Custom", "");
        LootSettings.Save(_path, keepRate, keepLines, _serverStopped);
    }

    internal void UpdateState()
    {
        bool stopped = _serverStopped();
        if (stopped && !_lastStopped)
        {
            _lastStopped = true;
            LoadSettings();
            return;
        }
        _lastStopped = stopped;
        bool editable = stopped && _state != null;
        _rate.Enabled = _lines.Enabled = editable;

        var rate = _state?.Rate;
        var lines = _state?.Lines;
        _rateText.Text = _state == null ? "" : rate != null
            ? $"Now: {rate.Label}. {rate.Description}"
            : "Now: " + LootSettings.DescribeCustom(_state) + " RESET sets Live.";
        _linesText.Text = _state == null ? "" : lines != null
            ? $"Now: {lines.Label}. {lines.Description}"
            : $"Now: Custom, up to {_state.MaxBonusLines} lines. RESET sets Standard.";
        _rateText.ForeColor = rate == LootSettings.LiveRate ? DaocTheme.Parchment : DaocTheme.GoldLight;
        _linesText.ForeColor = lines == LootSettings.StandardLines ? DaocTheme.Parchment : DaocTheme.GoldLight;
        _rateReset.Visible = editable && rate != LootSettings.LiveRate;
        _linesReset.Visible = editable && lines != LootSettings.StandardLines;

        if (_loadError != null)
            Status(_loadError, DaocTheme.Danger);
        else if (!stopped)
            Status("LOOT OPTIONS LOCKED — stop the server before changing them.", DaocTheme.Muted);
        else if (_notice != "")
            Status(_notice, _noticeIsError ? DaocTheme.Danger : DaocTheme.Success);
        else
            Status("Saved to server\\" + LootSettings.FileName + " at once; used on the next server startup. Chances are for a solo even-con kill.", DaocTheme.Muted);
    }

    private void Status(string text, Color color)
    {
        _status.Text = text;
        _status.ForeColor = color;
    }

    private static void AddRow(TableLayoutPanel grid, int row, string label, ComboBox input, Label description, LinkLabel reset)
    {
        grid.Controls.Add(new Label
        {
            Dock = DockStyle.Fill, Text = label, Font = LabelFont, ForeColor = DaocTheme.Parchment, TextAlign = ContentAlignment.MiddleLeft,
        }, 0, row);
        grid.Controls.Add(input, 1, row);
        grid.Controls.Add(description, 2, row);
        grid.Controls.Add(reset, 3, row);
    }

    private static Label Description() => new()
    {
        Dock = DockStyle.Fill, Font = DescriptionFont, ForeColor = DaocTheme.Parchment, TextAlign = ContentAlignment.MiddleLeft,
    };

    private static LinkLabel Reset(string name) => new()
    {
        Text = "RESET", AutoSize = true, Anchor = AnchorStyles.Left, Font = LabelFont, Visible = false,
        LinkColor = DaocTheme.GoldLight, ActiveLinkColor = DaocTheme.Gold, AccessibleName = name,
    };

    private static void StyleInput(Control input)
    {
        input.BackColor = Color.FromArgb(59, 53, 43);
        input.ForeColor = DaocTheme.Text;
        input.Font = InputFont;
        input.Anchor = AnchorStyles.Left;
        input.Margin = new Padding(0, 10, 8, 9);
    }
}
