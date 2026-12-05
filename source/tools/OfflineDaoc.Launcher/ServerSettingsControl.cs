using System.Globalization;

namespace OfflineDaoc.Launcher;

/// <summary>
/// DR-212: the launcher's Server settings page. Player-facing server properties (ServerSettings.All) in cards by
/// group, each with a plain description, the value it shipped with and a RESET link when it differs. Saved like the
/// Living Server tab: only while the server is stopped, used at the next server start. Drawn like that tab (same
/// fonts, inset cards, dark parchment inputs); MainForm's UiScale pass scales it with the window.
/// </summary>
internal sealed class ServerSettingsControl : UserControl
{
    private const int LabelColumn = 210, ControlColumn = 135, ResetColumn = 70, TitleRow = 48, Row = 40, CardPadding = 20;
    private static readonly Font LabelFont = new("Georgia", 9f, FontStyle.Bold);
    private static readonly Font DescriptionFont = new("Georgia", 9.25f, FontStyle.Bold);
    private static readonly Font TitleFont = new("Georgia", 13f, FontStyle.Bold);
    private static readonly Font InputFont = new("Georgia", 8.25f);
    private static readonly Font StatusFont = new("Georgia", 8.5f, FontStyle.Italic);

    private readonly string _database;
    private readonly Func<bool> _serverStopped;
    private readonly Dictionary<string, Control> _inputs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Label> _descriptions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LinkLabel> _resets = new(StringComparer.Ordinal);
    private Dictionary<string, ServerSettingState> _states = new(StringComparer.Ordinal);
    private readonly Label _status = new()
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = StatusFont, ForeColor = DaocTheme.Muted,
    };
    private readonly RuneButton _save = Action("SAVE SETTINGS", DaocTheme.Gold);
    private readonly RuneButton _undo = Action("UNDO EDITS", DaocTheme.Iron);
    private readonly RuneButton _resetAll = Action("RESET ALL", DaocTheme.Albion);
    private readonly System.Windows.Forms.Timer _poll = new() { Interval = 2000 };
    private bool _loading;
    private bool _loadFailed;
    private bool _lastStopped = true;
    private string _notice = "";
    private bool _noticeIsError;

    /// <summary>The player changed something and hasn't saved it (what MainForm's start guard asks about).</summary>
    public bool HasUnsavedChanges => !_loadFailed && Edits().Count > 0;

    public ServerSettingsControl(string database, Func<bool> serverStopped)
    {
        _database = database;
        _serverStopped = serverStopped;
        Dock = DockStyle.Fill;
        BackColor = DaocTheme.Panel;
        ForeColor = DaocTheme.Text;

        var parts = new List<(Control Control, int Height)> { (Intro(), 40) };
        foreach (string group in ServerSettings.Groups)
        {
            var definitions = ServerSettings.All.Where(d => d.Group == group).ToArray();
            var (panel, grid, height) = Card(group, definitions.Length);
            int row = 1;
            foreach (var definition in definitions)
                AddRow(grid, row++, definition);
            parts.Add((panel, height));
        }

        var footer = new InsetPanel { Dock = DockStyle.Bottom, Height = 64, Accent = DaocTheme.Gold, Padding = new Padding(CardPadding, 8, CardPadding, 8) };
        var footerGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        footerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, BackColor = Color.Transparent, Margin = Padding.Empty };
        buttons.Controls.AddRange([_undo, _resetAll, _save]);
        footerGrid.Controls.Add(_status, 0, 0);
        footerGrid.Controls.Add(buttons, 1, 0);
        footer.Controls.Add(footerGrid);

        var page = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, BackColor = Color.Transparent, RowCount = parts.Count };
        page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        int total = 0;
        foreach (var (control, height) in parts)
        {
            int rowHeight = height + control.Margin.Vertical;
            page.RowStyles.Add(new RowStyle(SizeType.Absolute, rowHeight));
            page.Controls.Add(control);
            total += rowHeight;
        }
        page.Height = total;
        var scroller = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = DaocTheme.Panel };
        scroller.Controls.Add(page);
        Controls.Add(footer);
        Controls.Add(scroller);
        scroller.BringToFront();

        _save.Click += (_, _) => SaveSettings();
        _undo.Click += (_, _) => LoadSettings();
        _resetAll.Click += (_, _) =>
        {
            foreach (var state in _states.Values) SetInput(state.Definition, state.Shipped);
            SetNotice("EVERY SETTING SET BACK TO ITS SHIPPED VALUE HERE. Click SAVE SETTINGS to apply it.", error: false);
            UpdateState();
        };
        LoadSettings();
        _poll.Tick += (_, _) => UpdateState();
        _poll.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _poll.Dispose();
        base.Dispose(disposing);
    }

    private void AddRow(TableLayoutPanel grid, int row, ServerSettingDefinition definition)
    {
        Control input;
        if (definition.Kind == ServerSettingKind.Switch)
        {
            var box = new CheckBox
            {
                Text = definition.Label, AutoSize = true, Anchor = AnchorStyles.Left, Font = LabelFont, ForeColor = DaocTheme.Parchment,
                AccessibleName = definition.Label,
            };
            box.CheckedChanged += (_, _) => Edited();
            grid.Controls.Add(box, 0, row);
            grid.SetColumnSpan(box, 2);
            input = box;
        }
        else
        {
            var number = new NumericUpDown
            {
                Minimum = (decimal)definition.Min, Maximum = (decimal)definition.Max, Width = 72, AccessibleName = definition.Label,
                TextAlign = HorizontalAlignment.Right,
                DecimalPlaces = definition.Kind == ServerSettingKind.Rate ? 2 : 0,
                Increment = definition.Kind == ServerSettingKind.Rate ? 0.25m : definition.Max > 1000 ? 100 : definition.Max > 100 ? 10 : 1,
            };
            StyleInput(number);
            number.ValueChanged += (_, _) => Edited();
            grid.Controls.Add(new Label
            {
                Dock = DockStyle.Fill, Text = definition.Label.ToUpperInvariant(), Font = LabelFont, ForeColor = DaocTheme.Parchment,
                TextAlign = ContentAlignment.MiddleLeft,
            }, 0, row);
            grid.Controls.Add(number, 1, row);
            input = number;
        }
        var description = new Label
        {
            Dock = DockStyle.Fill, Font = DescriptionFont, ForeColor = DaocTheme.Parchment, TextAlign = ContentAlignment.MiddleLeft,
        };
        grid.Controls.Add(description, 2, row);
        var reset = new LinkLabel
        {
            Text = "RESET", AutoSize = true, Anchor = AnchorStyles.Left, Font = LabelFont, Visible = false,
            LinkColor = DaocTheme.GoldLight, ActiveLinkColor = DaocTheme.Gold, AccessibleName = "Reset " + definition.Label,
        };
        reset.LinkClicked += (_, _) =>
        {
            if (_states.TryGetValue(definition.Key, out var state)) SetInput(definition, state.Shipped);
            UpdateState();
        };
        grid.Controls.Add(reset, 3, row);
        _inputs[definition.Key] = input;
        _descriptions[definition.Key] = description;
        _resets[definition.Key] = reset;
    }

    /// <summary>The value an input shows, as the server would store it.</summary>
    private string InputValue(ServerSettingDefinition definition) => _inputs[definition.Key] switch
    {
        CheckBox box => box.Checked ? "True" : "False",
        NumericUpDown number => ServerSettings.Normalize(definition,
            ((double)number.Value).ToString(CultureInfo.InvariantCulture), out _) ?? definition.ServerDefault,
        _ => definition.ServerDefault,
    };

    private void SetInput(ServerSettingDefinition definition, string value)
    {
        bool wasLoading = _loading;
        _loading = true;
        switch (_inputs[definition.Key])
        {
            case CheckBox box:
                box.Checked = value == "True";
                break;
            case NumericUpDown number:
                if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
                    number.Value = Math.Clamp((decimal)parsed, number.Minimum, number.Maximum);
                break;
        }
        _loading = wasLoading;
    }

    /// <summary>Settings to write: what the player changed, plus rows the server can't read as stored.</summary>
    private Dictionary<string, string> Edits()
    {
        var edits = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var state in _states.Values)
        {
            string value = InputValue(state.Definition);
            if (value != state.Value || state.Problem is not null) edits[state.Definition.Key] = value;
        }
        return edits;
    }

    private void Edited()
    {
        if (_loading) return;
        SetNotice("", error: false);
        UpdateState();
    }

    private void SetNotice(string text, bool error)
    {
        _notice = text;
        _noticeIsError = error;
    }

    private void LoadSettings()
    {
        try
        {
            var states = ServerSettings.Load(_database);
            _states = states.ToDictionary(s => s.Definition.Key, StringComparer.Ordinal);
            _loadFailed = false;
            _loading = true;
            foreach (var state in states) SetInput(state.Definition, state.Value);
            _loading = false;
            var problems = states.Where(s => s.Problem is not null).Select(s => s.Problem!).ToList();
            SetNotice(problems.Count == 0 ? "" : string.Join(" ", problems), error: problems.Count > 0);
        }
        catch (Exception ex)
        {
            _loading = false;
            _loadFailed = true;
            _states = new(StringComparer.Ordinal);
            SetNotice("CANNOT READ THE SERVER SETTINGS, so nothing can be saved here: " + ex.Message +
                " Close other programs using the game's database, then click UNDO EDITS to read them again.", error: true);
        }
        UpdateState();
    }

    private void SaveSettings()
    {
        try
        {
            if (_loadFailed) throw new InvalidOperationException("the settings couldn't be read, so saving could overwrite them.");
            ServerSettings.Save(_database, Edits(), _serverStopped);
            LoadSettings();
            SetNotice("SAVED. These settings will be used on the next server startup.", error: false);
        }
        catch (Exception ex) { SetNotice("NOT SAVED: " + ex.Message, error: true); }
        UpdateState();
    }

    public void UpdateState()
    {
        bool stopped = _serverStopped();
        if (stopped && !_lastStopped && !HasUnsavedChanges && !_loadFailed)
        {
            _lastStopped = true;
            LoadSettings();
            return;
        }
        _lastStopped = stopped;
        int edits = 0, changed = 0;
        foreach (var definition in ServerSettings.All)
        {
            var description = _descriptions[definition.Key];
            var reset = _resets[definition.Key];
            if (!_states.TryGetValue(definition.Key, out var state))
            {
                description.Text = definition.Description;
                reset.Visible = false;
                continue;
            }
            string value = InputValue(definition);
            if (value != state.Value) edits++;
            bool differs = value != state.Shipped;
            if (differs) changed++;
            description.Text = definition.Description + "  Shipped: " + Shown(definition, state.Shipped) + ".";
            description.ForeColor = differs ? DaocTheme.GoldLight : DaocTheme.Parchment;
            reset.Visible = differs;
        }
        bool needsSave = !_loadFailed && Edits().Count > 0;
        _save.Enabled = stopped && needsSave;
        _undo.Enabled = edits > 0 || _loadFailed;
        _resetAll.Enabled = !_loadFailed && changed > 0;
        if (!stopped)
            Status("SERVER RUNNING. You can make edits, but stop the server to save them." + (_notice == "" ? "" : "  " + _notice), DaocTheme.Muted);
        else if (_notice != "")
            Status(_notice, _noticeIsError ? DaocTheme.Danger : DaocTheme.Success);
        else if (edits > 0)
            Status("UNSAVED EDITS. Click SAVE SETTINGS; they will be used on the next server startup.", DaocTheme.GoldLight);
        else if (changed > 0)
            Status($"{changed} setting(s) differ from how the world shipped (gold). They are listed in data\\{ServerSettings.ChangesFileName} for bug reports.", DaocTheme.Muted);
        else
            Status("Every setting here is as the world shipped.", DaocTheme.Muted);
    }

    private static string Shown(ServerSettingDefinition definition, string value) =>
        definition.Kind == ServerSettingKind.Switch ? (value == "True" ? "on" : "off") : value;

    private void Status(string text, Color color)
    {
        _status.Text = text;
        _status.ForeColor = color;
    }

    private static (InsetPanel Panel, TableLayoutPanel Grid, int Height) Card(string title, int rows)
    {
        var panel = new InsetPanel
        {
            Dock = DockStyle.Fill, Accent = DaocTheme.Gold, Margin = new Padding(18, 0, 18, 14),
            Padding = new Padding(CardPadding, CardPadding / 2, CardPadding, CardPadding / 2),
        };
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = rows + 1, BackColor = Color.Transparent };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LabelColumn));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ControlColumn));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, ResetColumn));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, TitleRow));
        for (int i = 0; i < rows; i++) grid.RowStyles.Add(new RowStyle(SizeType.Absolute, Row));
        var heading = new Label
        {
            AutoSize = true, Text = title, Font = TitleFont, ForeColor = DaocTheme.GoldLight,
            Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 0, 0),
        };
        grid.Controls.Add(heading, 0, 0);
        grid.SetColumnSpan(heading, 4);
        panel.Controls.Add(grid);
        return (panel, grid, TitleRow + rows * Row + CardPadding);
    }

    private static Control Intro() => new Label
    {
        Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = StatusFont, ForeColor = DaocTheme.Muted,
        Margin = new Padding(20, 6, 18, 0),
        Text = "Server rules for this world. \"Shipped\" is the value the world came with; RESET puts it back. " +
               "Saved settings are used on the next server startup. XP rates are on the Game page, power regeneration on Living Server.",
    };

    private static void StyleInput(Control input)
    {
        input.BackColor = Color.FromArgb(59, 53, 43);
        input.ForeColor = DaocTheme.Text;
        input.Font = InputFont;
        input.Anchor = AnchorStyles.Left;
        input.Margin = new Padding(0, 0, 8, 0);
    }

    private static RuneButton Action(string text, Color accent) => new()
    {
        Text = text, Accent = accent, AutoSize = true, MinimumSize = new Size(124, 32), Margin = new Padding(6, 0, 0, 0),
    };
}
