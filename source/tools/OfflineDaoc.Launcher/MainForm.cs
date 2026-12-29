using System.Data.SQLite;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using DOL.GS;

namespace OfflineDaoc.Launcher;

internal sealed partial class MainForm : Form
{
    internal const string DisplayVersion = "0.37";
    internal const int AutoRefreshMilliseconds = 5 * 60 * 1000;
    internal const int RvrSnapshotRefreshMilliseconds = 30 * 1000;
    internal const int LiveBotSnapshotMaxAgeMilliseconds = 20_000;
    internal const int LiveBotSnapshotWaitMilliseconds = 3_000;
    internal const int ServerReadinessPollMilliseconds = 500;
    // The launcher's own folder. In the 0.36c install the new client's launcher lives in new-client\runtime and
    // runs the SAME server as the original client's launcher (named in server_root.txt), so both clients share one
    // account, one bot roster and one world.
    private readonly string _launcherRoot = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
    private readonly string _root = ServerRoot();
    private readonly bool _newClient = IsNewClientLauncher();
    private readonly ModernClientProfile? _modernClient;
    private readonly string _database;
    private readonly string _serverDirectory;
    private readonly string _serverExecutable;
    private readonly string _clientDirectory;
    private readonly string _clientConnector;
    private readonly string _logsDirectory;
    private readonly BindingSource _botSource = new();
    private readonly List<BotRow> _bots = [];
    private readonly BindingSource _auctionSource = new();
    private readonly List<AuctionRow> _auctions = [];
    private readonly List<GroupRow> _groups = [];
    private readonly Label _serverState = CardValue();
    private readonly Label _onlineValue = CardValue();
    private readonly Label _albionValue = CardValue();
    private readonly Label _midgardValue = CardValue();
    private readonly Label _hiberniaValue = CardValue();
    private readonly Label _performanceValue = CardValue();
    private readonly Label _footer = new()
    {
        Dock = DockStyle.Fill,
        ForeColor = DaocTheme.Muted,
        BackColor = DaocTheme.StoneDark,
        Font = new Font("Georgia", 8f),
        Padding = new Padding(8, 0, 0, 0),
        TextAlign = ContentAlignment.MiddleLeft,
    };
    private readonly Label _autoRefreshCountdownCaption = new()
    {
        Dock = DockStyle.Fill,
        ForeColor = DaocTheme.Muted,
        BackColor = DaocTheme.StoneDark,
        Font = new Font("Georgia", 8f),
        Text = "Auto-refresh in",
        TextAlign = ContentAlignment.MiddleRight,
    };
    private readonly Label _autoRefreshCountdownValue = new()
    {
        Dock = DockStyle.Fill,
        ForeColor = DaocTheme.GoldLight,
        BackColor = DaocTheme.StoneDark,
        Font = new Font("Georgia", 8f, FontStyle.Bold),
        Text = "5:00",
        TextAlign = ContentAlignment.MiddleCenter,
    };
    private readonly ComboBox _realmFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130 };
    private readonly TextBox _search = new() { PlaceholderText = "Search name, class, zone or activity", Width = 280 };
    private readonly CheckBox _onlineOnly = new()
    {
        Text = "ONLINE ONLY",
        AutoSize = false,
        Size = new Size(132, 31),
        Margin = new Padding(8, 0, 0, 0),
        Padding = new Padding(4, 0, 0, 0),
        FlatStyle = FlatStyle.Flat,
        ForeColor = DaocTheme.GoldLight,
        BackColor = DaocTheme.Panel,
        Font = new Font("Georgia", 8.25f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
        Cursor = Cursors.Hand,
        AccessibleName = "Show online bots only",
    };
    private readonly TextBox _auctionSearch = new() { PlaceholderText = "Search item, seller or state", Width = 300 };
    private readonly TabControl _auctionRealmTabs = new() { Width = 280, Height = 29, SizeMode = TabSizeMode.Fixed, ItemSize = new Size(87, 22) };
    private readonly TextBox _groupSearch = new() { PlaceholderText = "Search bot, zone or faction", Width = 340 };
    private readonly ComboBox _playerXpRate = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 108 };
    private readonly ComboBox _botXpRate = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 108 };
    private readonly CheckBox _botDiagnostics = new() { Text = "Bot AI diagnostics", AutoSize = true, ForeColor = DaocTheme.Parchment, Font = new Font("Georgia", 9f, FontStyle.Bold) };
    private Button? _accountsEntry;
    private readonly CheckBox _makeMeGm =new() { Text = "Make Me a GM", AutoSize = true, ForeColor = DaocTheme.Parchment, Font = new Font("Georgia", 9f, FontStyle.Bold) };
    private readonly CheckBox _rvrAnnouncements = new() { Text = "RvR and battleground announcements", AutoSize = true, Checked = true, ForeColor = DaocTheme.Parchment, Font = new Font("Georgia", 9f, FontStyle.Bold) };
    private readonly CheckBox _pveAnnouncements = new() { Text = "PvE realm event announcements", AutoSize = true, Checked = true, ForeColor = DaocTheme.Parchment, Font = new Font("Georgia", 9f, FontStyle.Bold) };
    private readonly Label _xpSettingsStatus = new()
    {
        AutoSize = true,
        ForeColor = DaocTheme.Muted,
        Font = new Font("Georgia", 8.5f, FontStyle.Italic),
        Text = "Rates are loaded from the saved server settings.",
    };
    private readonly Label _groupSearchStatus = new() { AutoSize = true, ForeColor = DaocTheme.Muted, Margin = new Padding(10, 7, 0, 0) };
    private readonly List<Label> _groupMemberLabels = [];
    private readonly List<(Label Label, BotRow Bot)> _memberCountdowns = [];
    private readonly List<(Label Label, BotRow Bot)> _taskCountdowns = [];
    private readonly System.Windows.Forms.Timer _displayClock = new() { Interval = 1000 };
    private readonly System.Windows.Forms.Timer _autoRefresh = new() { Interval = AutoRefreshMilliseconds };
    private readonly System.Windows.Forms.Timer _serverReadinessPoll = new() { Interval = ServerReadinessPollMilliseconds };
    private readonly ToolTip _helpTip = new()
    {
        AutomaticDelay = 250,
        AutoPopDelay = 12_000,
        ReshowDelay = 100,
        ShowAlways = true,
    };
    private string? _performanceTip;
    private readonly DataGridView _grid = new();
    private readonly DataGridView _auctionGrid = new();
    private readonly BindingSource _rvrSource = new();
    private readonly DataGridView _rvrGrid = new();
    private readonly DataGridView _rvrObjectivesGrid = new();
    private readonly Label _rvrUpdated = new();
    private readonly ComboBox _rvrRealm = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly TextBox _rvrSearch = new() { Width = 240, PlaceholderText = "Search RvR name, zone or task" };
    private RvrWorldSnapshot? _rvrWorld;
    private readonly BattlegroundsPanel _battlegroundsPanel = new();
    private bool _rvrServerRunning;
    private string _rvrSortProperty = "Name";
    private bool _rvrSortAscending = true;
    private readonly FlowLayoutPanel _groupsPanel = new();
    private Button? _refreshButton;
    private Button? _refreshExchangeButton;
    private Button? _deleteBotButton;
    private Button? _deleteAllBotsButton;
    private readonly List<Button> _realmGenerateButtons = [];
    // The Bots page's own counts, so adding bots does not mean switching back to Home to see them.
    private readonly Dictionary<string, Label> _botsPageRealmCounts = [];
    private readonly Label _botsPageTotal = new() { AutoSize = true, Margin = new Padding(3, 0, 3, 8), Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = DaocTheme.Gold, Text = "—" };
    private readonly Button _startButton;
    private readonly Button _stopButton;
    private readonly Button _playButton;
    private readonly Button _editorButton;
    private readonly Button _joinFriendButton;
    private readonly Button _hostFriendsButton;
    // The redesign: a sidebar picks the page, Home has one Play button, Bots holds bot creation and delete-all.
    private DaocTabControl? _pages;
    private readonly Label _statusPill = new() { AutoSize = true, Font = new Font("Segoe UI", 10f, FontStyle.Bold), BackColor = Color.Transparent };
    private readonly Button _homePlay = ActionButton("PLAY", Color.FromArgb(194, 157, 77));
    private readonly Label _homeTitle = new() { AutoSize = true, Font = new Font("Georgia", 15f, FontStyle.Bold), ForeColor = DaocTheme.GoldLight };
    private readonly Label _homeText = new() { AutoSize = true, MaximumSize = new Size(560, 0), Font = new Font("Segoe UI", 10f), ForeColor = DaocTheme.Text };
    private readonly TextBox _deleteConfirm = new() { Width = 120, Font = new Font("Segoe UI", 10f), BackColor = Color.FromArgb(22, 16, 14), ForeColor = DaocTheme.Text, BorderStyle = BorderStyle.FixedSingle };
    private bool _launchWhenReady;
    private DateTime _launchRequestedUtc;
    private Process? _serverProcess;
    private RollingServerLog? _serverLog;
    private bool _stoppingServer;
    private bool _forceStopOffered;
    private bool _forceStopRequested;
    private const int ForceStopOfferSeconds = 60;
    private bool _refreshing;
    private bool _refreshingExchange;
    private bool _loadingXpRates;
    private bool _savingXpRates;
    private bool _generatingBot;
    private DateTime _nextAutoRefreshUtc;
    private DateTime _nextRvrSnapshotRefreshUtc;
    private string _dashboardFooterSummary = string.Empty;
    private string _botSortProperty = "Name";
    private bool _botSortAscending = true;
    private string _auctionSortProperty = "ItemName";
    private bool _auctionSortAscending = true;
    private ExchangeSalesForm? _salesLedger;

    public MainForm()
    {
        _modernClient = _newClient ? null : ModernClientProfile.Load(_root);
        _database = Path.Combine(_root, "data", "opendaoc.sqlite3.db");
        _serverDirectory = Path.Combine(_root, "server");
        _serverExecutable = Path.Combine(_serverDirectory, "CoreServer.exe");
        // Before anything reads the world: a release copied over an older one brings its world updates (modern test).
        if (FindExactServerProcess() is null)
            PrepareWorld();
        if (_modernClient != null)
        {
            _clientDirectory = _modernClient.ClientDirectory;
            _clientConnector = _modernClient.ConnectorPath;
        }
        else if (_newClient)
        {
            // 0.36c: the new client (new-client\godot, run by new-client\tools\godot_net) instead of game.dll
            _clientDirectory = Path.GetFullPath(Path.Combine(_launcherRoot, "..", "godot"));
            _clientConnector = Path.GetFullPath(Path.Combine(_launcherRoot, "..", "tools", "godot_net", NewClientExecutable));
        }
        else
        {
            string officialClientDirectory = Path.Combine(_root, "client-opendaoc", "app");
            _clientDirectory = File.Exists(Path.Combine(officialClientDirectory, "game.dll"))
                ? officialClientDirectory
                : Path.Combine(_root, "client");
            _clientConnector = Path.Combine(_clientDirectory, "connect.exe");
        }
        _logsDirectory = Path.Combine(_root, "logs");

        Text = _newClient ? $"Divided Realms {DisplayVersion}c — New client" : "Divided Realms";
        if (_modernClient != null) Text = $"Divided Realms {DisplayVersion} — Modern 1.130 Client Test";
        MinimumSize = new Size(1100, 620);
        Size = new Size(1100, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = DaocTheme.Void;
        ForeColor = DaocTheme.Text;
        Font = new Font("Georgia", 8.5f);
        // Built in 96-DPI pixels and scaled once by UiScale (display scaling and text size).
        AutoScaleMode = AutoScaleMode.None;

        var stoneFrame = new StoneSurface { Dock = DockStyle.Fill };
        Controls.Add(stoneFrame);

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(5),
            BackColor = Color.Transparent,
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        stoneFrame.Controls.Add(rootLayout);

        _startButton = ActionButton("START SERVER", Color.FromArgb(110, 128, 70));
        _stopButton = ActionButton("STOP SERVER", Color.FromArgb(151, 67, 57));
        _playButton = ActionButton("ENTER REALM", Color.FromArgb(65, 94, 145));
        _editorButton = ActionButton("WORLD EDITOR", Color.FromArgb(92, 84, 128));
        _joinFriendButton = ActionButton("JOIN FRIEND", Color.FromArgb(104, 111, 77));
        _hostFriendsButton = ActionButton("HOST FOR FRIENDS", Color.FromArgb(150, 112, 52));
        _startButton.Click += (_, _) => StartServer();
        _stopButton.Click += async (_, _) => await StopServerAsync();
        _playButton.Click += (_, _) => LaunchClient();
        _editorButton.Click += (_, _) => OpenWorldEditor();
        _joinFriendButton.Click += (_, _) => OpenJoinFriend();
        _hostFriendsButton.Click += (_, _) => OpenHostForFriends();

        _homePlay.Click += (_, _) => PlayFromHome();
        // Until the first refresh says the server is up, Home offers Play (start), not Enter Realm.
        _playButton.Enabled = false;
        _stopButton.Enabled = false;
        rootLayout.Controls.Add(BuildHeader(), 0, 0);
        rootLayout.Controls.Add(BuildBody(), 0, 1);
        rootLayout.Controls.Add(BuildFooter(), 0, 2);

        _realmFilter.Items.AddRange(["All realms", "Albion", "Midgard", "Hibernia"]);
        _realmFilter.SelectedIndex = 0;
        _realmFilter.SelectedIndexChanged += (_, _) => ApplyFilter();
        _search.TextChanged += (_, _) => ApplyFilter();
        _onlineOnly.CheckedChanged += (_, _) => ApplyFilter();
        _auctionSearch.TextChanged += (_, _) => ApplyAuctionFilter();
        _auctionRealmTabs.SelectedIndexChanged += (_, _) => ApplyAuctionFilter();
        ConfigureXpRateSelector(_playerXpRate);
        ConfigureXpRateSelector(_botXpRate);
        _playerXpRate.SelectedIndexChanged += async (_, _) => await SaveXpRateAsync("xp_rate", _playerXpRate);
        _botXpRate.SelectedIndexChanged += async (_, _) => await SaveXpRateAsync("bot_xp_rate", _botXpRate);
        _groupSearch.TextChanged += (_, _) => ApplyGroupSearch();
        _groupSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) { _groupSearch.Clear(); e.SuppressKeyPress = true; }
            if (e.KeyCode == Keys.Enter) { ApplyGroupSearch(); e.SuppressKeyPress = true; }
        };

        _displayClock.Tick += (_, _) => RefreshVisibleCountdowns();
        _autoRefresh.Tick += async (_, _) =>
        {
            ScheduleNextAutoRefresh();
            await RefreshDashboardAsync();
        };
        _serverReadinessPoll.Tick += async (_, _) => await RefreshWhenServerReadyAsync();
        Shown += async (_, _) =>
        {
            // The modern test package ships without a client: offer to set up the player's own on first start, and bring
            // a copy set up by an older release up to this release's client patch.
            if (_modernClient != null)
                ModernClientSetupForm.EnsureSetUp(this, _modernClient, _root);
            await RefreshDashboardAsync();
            await RefreshRealmExchangeAsync();
            _displayClock.Start();
            ScheduleNextAutoRefresh();
            UpdateAutoRefreshCountdown();
            _autoRefresh.Start();
            // The last update's result once, then one quiet look for a newer release (at most once a day; the player
            // can turn it off; never in a folder that isn't a release package).
            ShowLastUpdateResult();
            await CheckForUpdatesAsync(asked: false);
        };
        FormClosing += (_, _) =>
        {
            _serverReadinessPoll.Stop();
            _serverLog?.Dispose();
        };
        ThemeGrids();
        NameUnlabelledControls(this);
        UiScale.Apply(this);
    }

    /// <summary>Every grid stretches its columns, the Realm Exchange uses the dark style, and empty grids say why.</summary>
    private void ThemeGrids()
    {
        foreach (DataGridView grid in Descendants(this).OfType<DataGridView>())
            GridTheme.FillColumns(grid);
        GridTheme.ApplyDark(_auctionGrid);
        _grid.AccessibleName = "Bot population";
        _rvrGrid.AccessibleName = "Bots in RvR";
        _rvrObjectivesGrid.AccessibleName = "RvR objectives";
        _auctionGrid.AccessibleName = "Realm Exchange listings";
        GridTheme.ShowWhenEmpty(_grid, () => _search.Text.Length > 0
            ? "No bot matches the search."
            : "No bots to show. Add bots on the Bots page, then start the server to watch them play.");
        GridTheme.ShowWhenEmpty(_rvrGrid, () => _rvrSearch.Text.Length > 0
            ? "No RvR bot matches the search."
            : "No bots are in RvR right now. They show here while the server runs.");
        GridTheme.ShowWhenEmpty(_auctionGrid, () => _auctionSearch.Text.Length > 0
            ? "No listing matches the search."
            : "Nothing is for sale on the Realm Exchange right now.");
    }

    /// <summary>Search boxes are named by their placeholder, so screen readers say what they search.</summary>
    internal static void NameUnlabelledControls(Control root)
    {
        foreach (TextBox box in Descendants(root).OfType<TextBox>())
            if (string.IsNullOrEmpty(box.AccessibleName) && !string.IsNullOrEmpty(box.PlaceholderText))
                box.AccessibleName = box.PlaceholderText;
    }

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control grandchild in Descendants(child))
                yield return grandchild;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _displayClock.Dispose();
            _autoRefresh.Dispose();
            _serverReadinessPoll.Dispose();
            _helpTip.Dispose();
            _releaseWeb?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void RefreshVisibleCountdowns()
    {
        // Repaint only visible clock cells/labels from the last manual snapshot.
        // No ResetBindings, resort, card reconstruction, DB reads or server writes.
        UpdateAutoRefreshCountdown();
        UpdateHome();
        RefreshRvrSnapshotIfDue();
        if (_rvrObjectivesGrid.Visible)
            foreach (DataGridViewColumn column in _rvrObjectivesGrid.Columns)
                if (column.DataPropertyName == "PhaseRemainingMilliseconds")
                    _rvrObjectivesGrid.InvalidateColumn(column.Index);
        foreach (DataGridView grid in new[] { _grid, _rvrGrid })
        {
            if (!grid.Visible) continue;
            foreach (DataGridViewColumn column in grid.Columns)
                if (column.DataPropertyName is "TaskRemaining" or "NameWithMeetUpTimer")
                    grid.InvalidateColumn(column.Index);
        }
        if (!_groupsPanel.Visible) return;
        Rectangle viewport = _groupsPanel.RectangleToScreen(_groupsPanel.ClientRectangle);
        foreach (var (label, bot) in _memberCountdowns)
            if (label.Visible && viewport.IntersectsWith(label.RectangleToScreen(label.ClientRectangle)))
                label.Text = GroupMemberText(bot);
        foreach (var (label, bot) in _taskCountdowns)
            if (label.Visible && viewport.IntersectsWith(label.RectangleToScreen(label.ClientRectangle)))
                label.Text = bot.GroupTimerText;
    }

    private void RefreshRvrSnapshotIfDue()
    {
        DateTime nowUtc = DateTime.UtcNow;
        if (_refreshing || nowUtc < _nextRvrSnapshotRefreshUtc)
            return;
        _nextRvrSnapshotRefreshUtc = nowUtc.AddMilliseconds(RvrSnapshotRefreshMilliseconds);
        RvrWorldSnapshot? latest = ReadRvrWorld();
        if (latest == null || _rvrWorld != null && latest.UpdatedUtc <= _rvrWorld.UpdatedUtc)
            return;
        _rvrWorld = latest;
        RenderActiveRvr();
    }

    private void ScheduleNextAutoRefresh() =>
        _nextAutoRefreshUtc = DateTime.UtcNow.AddMilliseconds(AutoRefreshMilliseconds);

    private void UpdateAutoRefreshCountdown()
    {
        TimeSpan remaining = _nextAutoRefreshUtc == default
            ? TimeSpan.FromMilliseconds(AutoRefreshMilliseconds)
            : _nextAutoRefreshUtc - DateTime.UtcNow;
        string text = FormatAutoRefreshRemaining(remaining);
        if (!string.Equals(_autoRefreshCountdownValue.Text, text, StringComparison.Ordinal))
            _autoRefreshCountdownValue.Text = text;
    }

    internal static string FormatAutoRefreshRemaining(TimeSpan remaining)
    {
        int seconds = Math.Max(0, (int)Math.Ceiling(remaining.TotalSeconds));
        return $"{seconds / 60}:{seconds % 60:00}";
    }

    private static string GroupMemberText(BotRow member)
    {
        var badges = new List<string>();
        if (!string.IsNullOrWhiteSpace(member.GroupRole))
            badges.Add(member.GroupRole.ToUpperInvariant());
        if (member.Name.Equals(member.GroupLeaderName, StringComparison.OrdinalIgnoreCase))
            badges.Add("LEADER");
        if (member.Name.Equals(member.GroupPullerName, StringComparison.OrdinalIgnoreCase))
            badges.Add("PULLER");
        string role = badges.Count == 0 ? string.Empty : "  " + string.Join(" ", badges.Select(badge => $"[{badge}]"));
        return $"{member.NameWithMeetUpTimer}{role}   •   Level {member.Level} {member.ClassName}   •   {member.ZoneName}";
    }

    private Control BuildHeader()
    {
        var banner = new FantasyBanner { Dock = DockStyle.Fill, Margin = new Padding(2, 2, 2, 3) };
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent, Padding = new Padding(10, 3, 14, 2) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360));
        header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titlePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        titlePanel.Controls.Add(new RealmShieldPicture { Size = new Size(46, 46), Location = new Point(0, 2) });
        titlePanel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "DIVIDED REALMS",
            Font = new Font("Georgia", 17f, FontStyle.Bold),
            ForeColor = DaocTheme.GoldLight,
            Location = new Point(54, 0),
            BackColor = Color.Transparent,
        });
        titlePanel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = _modernClient != null ? "MODERN CLIENT 1.130 • TEST" : _newClient ? $"VERSION {DisplayVersion}c" : VersionLabel(InstalledEditionHasCustomClass(_database)),
            Font = new Font("Georgia", 12f, FontStyle.Bold),
            ForeColor = Color.FromArgb(196, 160, 100),
            Location = new Point(57, 29),
            BackColor = Color.Transparent,
        });
        header.Controls.Add(titlePanel, 0, 0);

        _statusPill.AutoSize = false;
        _statusPill.Dock = DockStyle.Fill;
        _statusPill.TextAlign = ContentAlignment.MiddleRight;
        _statusPill.ForeColor = DaocTheme.Muted;
        _statusPill.Text = "● SERVER STOPPED";
        header.Controls.Add(_statusPill, 1, 0);
        if (_newClient)
        {
            // Join Friend starts the original or modern client; the new client is not supported yet.
            _joinFriendButton.Enabled = false;
            SetToolTip(_joinFriendButton, "Join Friend is not available for the new client yet. Use the original client's launcher.");
        }
        else
            SetToolTip(_joinFriendButton, "Play in a friend's world over Tailscale or your home network. Your own server and save are not touched.");
        SetToolTip(_hostFriendsButton, "Let friends join this game's server over Tailscale or your home network, and set up the firewall for it.");
        banner.Controls.Add(header);
        return banner;
    }

    // The sidebar on the left picks which page shows; the pages are the old tabs, unchanged, with the strip hidden.
    private Control BuildBody()
    {
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent, Margin = new Padding(0, 3, 0, 3) };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Control pages = BuildTabs();
        body.Controls.Add(BuildSidebar(), 0, 0);
        body.Controls.Add(pages, 1, 0);
        return body;
    }

    private Control BuildSidebar()
    {
        TabPage Page(string text) => _pages!.TabPages.Cast<TabPage>().Single(page => page.Text == text);
        var sidebar = new LauncherSidebar(_pages!) { Dock = DockStyle.Fill, Margin = new Padding(2, 0, 4, 0) };
        sidebar.AddPage("Play", Page("Home"));
        // Start keyboard focus on Play in the sidebar, not on the hidden page control.
        Shown += (_, _) => { if (sidebar.Entries.TryGetValue(Page("Home"), out Button? play)) ActiveControl = play; };
        _accountsEntry = sidebar.AddAction("Accounts", ShowAccounts);
        SetToolTip(_accountsEntry, "Make more accounts and choose the one Play logs in with. Each account has its own characters.");
        ShowAccountInSidebar();
        sidebar.AddSection("World");
        sidebar.AddPage("Population", Page("Active Population"));
        sidebar.AddPage("Groups", Page("Active Groups"));
        sidebar.AddPage("RvR and keeps", Page("Active RvR"));
        sidebar.AddPage("Battlegrounds", Page("Battlegrounds"));
        sidebar.AddPage("Realm events", Page("Realm Events"));
        sidebar.AddPage("Records", Page("Realm Records"));
        sidebar.AddPage("Realm Exchange", Page("Realm Exchange"));
        sidebar.AddSection("Settings");
        sidebar.AddPage("Game", Page("Options"));
        sidebar.AddPage("Living Server", Page("Living Server"));
        sidebar.AddPage("Server rules", Page("Server Settings"));
        sidebar.AddPage("Bot goals", Page("Bot Goals Setting"));
        sidebar.AddPage("Overlay", Page("Overlay"));
        sidebar.AddSection("Tools");
        sidebar.AddPage("Bots", Page("Bots"));
        Button editor = sidebar.AddAction("World Editor  ↗", OpenWorldEditor);
        SetToolTip(editor, "World Workshop: edit the world, NPCs, items, merchants and server settings of this game in your browser. "
            + "Close the game and stop the server before saving changes.");
        return sidebar;
    }

    // Home: one Play button (starts the server when needed, then the game), the world at a glance, and friends.
    private const string NotConfigured = "Not configured", NotSetUp = "NOT SET UP";

    private Control BuildHomePage()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(14, 12, 14, 8), BackColor = DaocTheme.Panel };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var play = new InsetPanel { Dock = DockStyle.Fill, BackColor = DaocTheme.PanelAlt, Accent = DaocTheme.Gold, Margin = new Padding(3) };
        var playLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.Transparent, Padding = new Padding(18, 14, 18, 10) };
        playLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        playLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var words = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent };
        words.Controls.Add(_homeTitle);
        _homeText.Margin = new Padding(3, 8, 3, 3);
        words.Controls.Add(_homeText);
        playLayout.Controls.Add(words, 0, 0);
        var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent, Anchor = AnchorStyles.Right };
        _homePlay.Size = new Size(286, 50);
        _homePlay.Font = new Font("Georgia", 14f, FontStyle.Bold);
        _homePlay.Margin = new Padding(3, 4, 3, 8);
        var secondary = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
        foreach (Button button in new[] { _startButton, _stopButton })
        {
            button.Size = new Size(140, 30);
            button.Margin = new Padding(3, 0, 0, 0);
            secondary.Controls.Add(button);
        }
        _startButton.Text = "SERVER ONLY";
        SetToolTip(_startButton, "Start the server without opening the game, to let bots play or friends join.");
        buttons.Controls.Add(_homePlay);
        buttons.Controls.Add(secondary);
        playLayout.Controls.Add(buttons, 1, 0);
        play.Controls.Add(playLayout);
        layout.Controls.Add(play, 0, 0);

        layout.Controls.Add(BuildCards(), 0, 1);

        var friends = new InsetPanel { Dock = DockStyle.Fill, BackColor = DaocTheme.PanelAlt, Accent = DaocTheme.Iron, Margin = new Padding(3) };
        var friendsLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, BackColor = Color.Transparent, Padding = new Padding(16, 8, 12, 8) };
        friendsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        friendsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        friendsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        friendsLayout.Controls.Add(new Label
        {
            Text = "Play with friends: let them into this world, or visit theirs.",
            AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 10f), ForeColor = DaocTheme.Text, BackColor = Color.Transparent,
        }, 0, 0);
        foreach (Button button in new[] { _hostFriendsButton, _joinFriendButton })
        {
            button.Size = new Size(150, 30);
            button.Anchor = AnchorStyles.Right;
            button.Margin = new Padding(6, 0, 0, 0);
        }
        friendsLayout.Controls.Add(_hostFriendsButton, 1, 0);
        friendsLayout.Controls.Add(_joinFriendButton, 2, 0);
        friends.Controls.Add(friendsLayout);
        layout.Controls.Add(friends, 0, 2);

        layout.Controls.Add(new Label
        {
            Text = "The live world is under World on the left, and how it plays under Settings. Bots, in Tools, adds and removes autonomous bots.",
            AutoSize = true, MaximumSize = new Size(820, 0), Margin = new Padding(6, 14, 3, 3), Font = new Font("Segoe UI", 9.5f), ForeColor = DaocTheme.Muted,
        }, 0, 3);
        UpdateHome();
        return layout;
    }

    // Bots: per realm, roll new autonomous bots at level 1 or 50; and the guarded delete-all.
    private Control BuildBotsPage()
    {
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(16, 14, 16, 8), BackColor = DaocTheme.Panel };
        layout.Controls.Add(new Label { Text = "BOTS", AutoSize = true, Font = new Font("Georgia", 15f, FontStyle.Bold), ForeColor = DaocTheme.GoldLight });
        layout.Controls.Add(new Label
        {
            Text = "Add autonomous bots to a realm, or clear them all out. Your /spawn companions are never touched here. " +
                "Hold Shift to add 10 at once, or Ctrl to add 100.",
            AutoSize = true, MaximumSize = new Size(820, 0), Margin = new Padding(3, 6, 3, 12), Font = new Font("Segoe UI", 10f), ForeColor = DaocTheme.Text,
        });
        layout.Controls.Add(_botsPageTotal);
        var realms = new TableLayoutPanel { Width = 760, Height = 132, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent, Margin = new Padding(0, 0, 0, 18) };
        for (int i = 0; i < 3; i++) realms.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
        realms.Controls.Add(RealmBotsCard(1, "ALBION", DaocTheme.Albion), 0, 0);
        realms.Controls.Add(RealmBotsCard(2, "MIDGARD", DaocTheme.Midgard), 1, 0);
        realms.Controls.Add(RealmBotsCard(3, "HIBERNIA", DaocTheme.Hibernia), 2, 0);
        layout.Controls.Add(realms);

        var danger = new InsetPanel { Width = 760, Height = 132, BackColor = Color.FromArgb(31, 21, 19), Accent = DaocTheme.Danger, Margin = new Padding(3) };
        var dangerLayout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Color.Transparent, Padding = new Padding(16, 12, 16, 8) };
        dangerLayout.Controls.Add(new Label { Text = "Delete all bots", AutoSize = true, Font = new Font("Segoe UI", 11f, FontStyle.Bold), ForeColor = Color.FromArgb(240, 138, 128) });
        dangerLayout.Controls.Add(new Label
        {
            Text = "Removes every autonomous bot with its gear, bank, coins and Realm Exchange records. Your account and characters stay. This cannot be undone.",
            AutoSize = true, MaximumSize = new Size(720, 0), Margin = new Padding(3, 4, 3, 8), Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(216, 199, 189),
        });
        var confirm = new FlowLayoutPanel { AutoSize = true, WrapContents = false, BackColor = Color.Transparent, Margin = Padding.Empty };
        confirm.Controls.Add(new Label { Text = "Type DELETE to confirm", AutoSize = true, Margin = new Padding(3, 6, 8, 3), Font = new Font("Segoe UI", 9.5f), ForeColor = Color.FromArgb(216, 199, 189) });
        _deleteConfirm.AccessibleName = "Type DELETE to confirm";
        _deleteConfirm.TextChanged += (_, _) => UpdateDeleteButton();
        confirm.Controls.Add(_deleteConfirm);
        _deleteAllBotsButton = ActionButton("DELETE ALL BOTS", Color.FromArgb(151, 45, 40));
        _deleteAllBotsButton.Size = new Size(170, 28);
        _deleteAllBotsButton.Margin = new Padding(10, 0, 0, 0);
        _deleteAllBotsButton.Enabled = false;
        _deleteAllBotsButton.Click += async (_, _) =>
        {
            await DeleteAllBotsAsync();
            _deleteConfirm.Clear();
        };
        confirm.Controls.Add(_deleteAllBotsButton);
        dangerLayout.Controls.Add(confirm);
        danger.Controls.Add(dangerLayout);
        layout.Controls.Add(danger);
        FillWidth(layout, 760, realms, danger);
        return layout;
    }

    /// <summary>Keeps <paramref name="controls"/> as wide as the page (never under <paramref name="minimum"/> 96-DPI pixels); wrapped labels inside follow.</summary>
    private static void FillWidth(FlowLayoutPanel page, int minimum, params Control[] controls)
    {
        void Fit()
        {
            int width = Math.Max(UiScale.Px(page, minimum), page.ClientSize.Width - page.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
            foreach (Control control in controls)
            {
                control.Width = width - control.Margin.Horizontal;
                foreach (Label label in control.Controls.OfType<FlowLayoutPanel>().SelectMany(flow => flow.Controls.OfType<Label>()))
                    if (label.MaximumSize.Width > 0)
                        label.MaximumSize = new Size(Math.Max(1, control.Width - UiScale.Px(page, 40)), 0);
            }
        }
        page.ClientSizeChanged += (_, _) => Fit();
    }

    private Panel RealmBotsCard(int realm, string realmName, Color accent)
    {
        var panel = new InsetPanel { Dock = DockStyle.Fill, BackColor = DaocTheme.PanelAlt, Margin = new Padding(3), Accent = accent };
        var inner = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, BackColor = Color.Transparent, Padding = new Padding(10, 8, 10, 10) };
        inner.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        inner.Controls.Add(new Label { Text = realmName, AutoSize = true, Font = new Font("Georgia", 11f, FontStyle.Bold), ForeColor = DaocTheme.GoldLight, BackColor = Color.Transparent }, 0, 0);
        var count = new Label { Text = "—", AutoSize = true, Margin = new Padding(3, 4, 3, 0), Font = new Font("Segoe UI", 10f), ForeColor = DaocTheme.Text, BackColor = Color.Transparent };
        _botsPageRealmCounts[realmName] = count;
        inner.Controls.Add(count, 0, 1);
        inner.Controls.Add(RealmGenerateButton(realm, realmName, accent), 0, 2);
        panel.Controls.Add(inner);
        return panel;
    }

    // Play on Home: enter the realm when the server is up, else start it and enter once it is ready.
    private void PlayFromHome()
    {
        if (_playButton.Enabled)
        {
            LaunchClient();
            return;
        }
        if (!_startButton.Enabled)
            return;
        _launchWhenReady = true;
        _launchRequestedUtc = DateTime.UtcNow;
        StartServer();
        UpdateHome();
    }

    // Called after each dashboard refresh and every second: the Play button's words, and the header's status.
    private void UpdateHome()
    {
        bool running = _serverState.Text.Equals("RUNNING", StringComparison.OrdinalIgnoreCase);
        if (_launchWhenReady && _playButton.Enabled)
        {
            _launchWhenReady = false;
            LaunchClient();
        }
        // A start that never came up (the server stopped again) stops waiting after half a minute.
        if (_launchWhenReady && _startButton.Enabled && DateTime.UtcNow - _launchRequestedUtc > TimeSpan.FromSeconds(30))
            _launchWhenReady = false;

        if (_launchWhenReady)
        {
            _homePlay.Text = "STARTING…";
            _homePlay.Enabled = false;
            _homeTitle.Text = "Opening the realms…";
            _homeText.Text = "The server is starting. The game opens by itself as soon as it is ready.";
        }
        else if (_playButton.Enabled)
        {
            _homePlay.Text = "ENTER REALM";
            _homePlay.Enabled = true;
            _homeTitle.Text = "The realms are open";
            _homeText.Text = "Your world is running. Enter the realm to log in with your character.";
        }
        else
        {
            // The button says what it does; why it can't, and how to fix that, is in the words beside it.
            bool busy = _serverState.Text is "STARTING…" or "STOPPING…";
            bool notSetUp = _serverState.Text == NotSetUp;
            _homePlay.Text = !_startButton.Enabled && busy ? _serverState.Text : "PLAY";
            _homePlay.Enabled = _startButton.Enabled;
            _homeTitle.Text = running ? "The realms are open" : notSetUp ? "The server isn't set up in this folder" : "Ready when you are";
            _homeText.Text = running
                ? "The server is running, but the game client is not set up yet."
                : notSetUp
                    ? "No world was found here. Unpack a Divided Realms release into this folder, then press Play."
                    : "Play starts the server, then opens the game and logs you in. Server only starts the world without the game.";
        }

        // Until the first refresh the server card still shows its placeholder.
        string state = _serverState.Text is { Length: > 0 } text && text != "0" ? text : "STOPPED";
        _statusPill.Text = running ? $"● RUNNING  ·  {_onlineValue.Text} bots online" : $"● SERVER {state}";
        _statusPill.ForeColor = _serverState.ForeColor == default ? DaocTheme.Muted : _serverState.ForeColor;
    }

    private void OpenJoinFriend()
    {
        using var form = new JoinFriendForm(_root, _modernClient);
        form.ShowDialog(this);
    }

    private void OpenHostForFriends()
    {
        using var form = new HostForFriendsForm(_root, IsServerRunning, StartServer);
        form.ShowDialog(this);
    }

    // World Workshop (the world / item / data editor) installed beside the server: runtime\world-workshop.
    private string WorldEditorExecutable => Path.Combine(_root, "world-workshop", "WorldWorkshop.exe");

    private void OpenWorldEditor()
    {
        if (!File.Exists(WorldEditorExecutable))
        {
            MessageBox.Show(this, "World Workshop is not installed in this game.\n\nExpected: " + WorldEditorExecutable,
                "World editor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Process.Start(new ProcessStartInfo(WorldEditorExecutable)
        {
            Arguments = $"--game \"{_root}\"",
            WorkingDirectory = Path.GetDirectoryName(WorldEditorExecutable)!,
            UseShellExecute = false,
        });
    }

    private Control BuildCards()
    {
        var cards = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 6, RowCount = 1, Padding = new Padding(0, 4, 0, 5), BackColor = Color.Transparent };
        // The AI delay card needs room for its two-word caption on one line.
        foreach (float width in new[] { 15f, 16f, 16f, 16f, 16f, 21f })
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cards.Controls.Add(Card("SERVER", _serverState, DaocTheme.Iron), 0, 0);
        _serverState.Font = new Font("Georgia", 12f, FontStyle.Bold);
        cards.Controls.Add(Card("ONLINE BOTS", _onlineValue, DaocTheme.Gold), 1, 0);
        cards.Controls.Add(Card("ALBION", _albionValue, DaocTheme.Albion), 2, 0);
        cards.Controls.Add(Card("MIDGARD", _midgardValue, DaocTheme.Midgard), 3, 0);
        cards.Controls.Add(Card("HIBERNIA", _hiberniaValue, DaocTheme.Hibernia), 4, 0);
        Panel performanceCard = Card("BOT AI DELAY", _performanceValue, DaocTheme.Gold);
        const string performanceHelp = PerformanceHelp;
        SetToolTip(performanceCard, performanceHelp);
        cards.Controls.Add(performanceCard, 5, 0);
        return cards;
    }

    private const string PerformanceHelp = "Average time the server spends on bot and monster AI each game tick, over the last minute. Lower is better. ms means milliseconds; 1,000 ms equals one second.";

    private void SetToolTip(Control root, string text)
    {
        _helpTip.SetToolTip(root, text);
        foreach (Control child in root.Controls)
            SetToolTip(child, text);
    }

    private Control RealmGenerateButton(int realm, string realmName, Color accent)
    {
        int[] levels = [.. BotStartLevels];
        var split = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = levels.Length, RowCount = 1, Margin = Padding.Empty, Padding = Padding.Empty };
        foreach (int _ in levels)
            split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / levels.Length));
        split.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        for (int column = 0; column < levels.Length; column++)
            split.Controls.Add(RealmGenerateLevelButton(realm, realmName, accent, levels[column]), column, 0);
        return split;
    }

    private Button RealmGenerateLevelButton(int realm, string realmName, Color accent, int level)
    {
        Button button = ActionButton($"+ Lv.{level}", accent);
        button.AccessibleName = $"Add {realmName[..1]}{realmName[1..].ToLowerInvariant()} bot at level {level}";
        if (button is RuneButton rune) rune.ShowOrnaments = false;
        button.Margin = new Padding(1, 0, 1, 0);
        button.Font = new Font("Georgia", 8f, FontStyle.Bold);
        button.Height = 22;
        button.Dock = DockStyle.Fill;
        _realmGenerateButtons.Add(button);
        button.Click += async (_, _) =>
        {
            if (_generatingBot)
                return;

            int batchSize = GetGenerationBatchSize();
            _generatingBot = true;
            SetRealmGenerationEnabled(false);
            _footer.Text = batchSize == 1
                ? $"Rolling a new level {level} {realmName[0] + realmName[1..].ToLowerInvariant()} character…"
                : $"Creating {batchSize} level {level} {realmName[0] + realmName[1..].ToLowerInvariant()} characters as one protected batch…";
            try
            {
                IReadOnlyList<BotCharacterGenerator.Identity> identities =
                    await Task.Run(() => GenerateBotCharacters(realm, batchSize, level));
                _realmFilter.SelectedItem = realmName[0] + realmName[1..].ToLowerInvariant();
                await RefreshDashboardAsync();
                BotCharacterGenerator.Identity last = identities[^1];
                SelectBot(last.Name);
                _footer.Text = batchSize == 1
                    ? $"Created {last.Name}, a level {level} {last.RaceName} {last.ClassName}. Queued for staggered login."
                    : $"Created all {batchSize} level {level} {realmName[0] + realmName[1..].ToLowerInvariant()} characters. All are queued for staggered login.";
            }
            catch (Exception exception)
            {
                MessageBox.Show(this, exception.Message, "Unable to generate bot", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _generatingBot = false;
                SetRealmGenerationEnabled(true);
            }
        };
        return button;
    }

    // Ctrl-click makes 100, Shift-click 10. The keys are read as they were when the click arrived (Control.ModifierKeys
    // reads GetKeyState), not as they are now: a fast click from remote-desktop or automation tools releases the key
    // before the click is handled, and GetAsyncKeyState then saw no key (playtest 2026-11-04). Either Ctrl or Shift.
    private static int GetGenerationBatchSize()
    {
        Keys held = Control.ModifierKeys;
        if ((held & Keys.Control) != 0)
            return 100;
        if ((held & Keys.Shift) != 0)
            return 10;
        return 1;
    }

    private void SetRealmGenerationEnabled(bool enabled)
    {
        foreach (Button button in _realmGenerateButtons)
            button.Enabled = enabled;
    }

    private Control BuildTabs()
    {
        // No tab stop: its strip is hidden, so Tab would land on an unnamed control nobody can see.
        var tabs = new DaocTabControl { Dock = DockStyle.Fill, HideStrip = true, TabStop = false };
        _pages = tabs;
        var home = new TabPage("Home") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        home.Controls.Add(BuildHomePage());
        tabs.TabPages.Add(home);
        var population = new TabPage("Active Population") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        var populationLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1 };
        populationLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        populationLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        populationLayout.Controls.Add(BuildFilters(), 0, 0);
        populationLayout.Controls.Add(BuildGrid(), 0, 1);
        population.Controls.Add(populationLayout);

        var auction = new TabPage("Realm Exchange") { BackColor = Color.FromArgb(48, 38, 26), ForeColor = DaocTheme.Parchment };
        auction.Controls.Add(BuildAuctionPanel());
        var groups = new TabPage("Active Groups") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        groups.Controls.Add(BuildActiveGroupsPanel());
        var rvr = new TabPage("Active RvR") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        rvr.Controls.Add(BuildActiveRvrPanel());
        var xpSettings = new TabPage("Options") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        xpSettings.AutoScroll = true;
        xpSettings.Controls.Add(BuildXpSettingsPanel());
        // DR-535 / DR-575: loot drop rate and random item bonus lines (loot-rules.json), under the XP rates. LootSettingsControl.cs.
        var loot = new LootSettingsControl(Path.Combine(_serverDirectory, LootSettings.FileName), BotGoalsServerStopped);
        xpSettings.Controls.Add(loot);
        var updateRepair = BuildUpdateRepairPanel();
        xpSettings.Controls.Add(updateRepair);
        loot.BringToFront();          // docked after the options
        updateRepair.BringToFront();  // docked last, so it sits under the options and the loot card
        tabs.TabPages.Add(population);
        // Living Server fork (chris4aker/OfflineDAoC-SocialExpansion): its settings tab, second in the list (owner
        // 2026-10-28: it was second to last, after the Bot Goals tab). SocialExpansionSettingsControl.cs.
        var socialExpansion = new TabPage("Living Server") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        _socialExpansionSettings = new SocialExpansionSettingsControl(_database, BotGoalsServerStopped);
        socialExpansion.Controls.Add(_socialExpansionSettings);
        tabs.TabPages.Add(socialExpansion);
        // DR-212: player-facing server properties (logout wait, style chains, realm points, rates). ServerSettingsControl.cs.
        var serverSettings = new TabPage("Server Settings") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        _serverSettings = new ServerSettingsControl(_database, BotGoalsServerStopped);
        serverSettings.Controls.Add(_serverSettings);
        tabs.TabPages.Add(serverSettings);
        tabs.TabPages.Add(groups);
        tabs.TabPages.Add(rvr);
        var battlegrounds = new TabPage("Battlegrounds") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        battlegrounds.Controls.Add(_battlegroundsPanel);
        tabs.TabPages.Add(battlegrounds);
        var events = new TabPage("Realm Events") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        events.Controls.Add(BuildRealmEventsPanel());
        tabs.TabPages.Add(events);
        var records = new TabPage("Realm Records") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        var eventRecords = new RealmEventRecordsControl(() => RealmEventRecordStore.Locate(_root));
        // Living Server 1.2: the records and the Bestiary of the Realms (LoreBestiary), side by side.
        var recordTabs = new TabControl { Dock = DockStyle.Fill };
        var recordsPage = new TabPage("Records") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        recordsPage.Controls.Add(eventRecords);
        var bestiaryPage = new TabPage("Bestiary") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        var bestiary = new BestiaryControl(() => RealmEventRecordStore.Locate(_root));
        bestiaryPage.Controls.Add(bestiary);
        recordTabs.TabPages.Add(recordsPage);
        recordTabs.TabPages.Add(bestiaryPage);
        records.Controls.Add(recordTabs);
        records.Enter += async (_, _) => await eventRecords.RefreshAsync();
        bestiaryPage.Enter += async (_, _) => await bestiary.RefreshAsync();
        tabs.TabPages.Add(records);
        tabs.TabPages.Add(xpSettings);
        var overlay = new TabPage("Overlay") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        overlay.Controls.Add(new OverlaySettingsControl(Path.Combine(_root, OverlaySettings.FileName)));
        tabs.TabPages.Add(overlay);
        var botGoals = new TabPage("Bot Goals Setting") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        _botGoalsSettings = new BotGoalsSettingsControl(
            Path.Combine(_serverDirectory, OfflineDaoc.Configuration.BotGoalSettings.FileName), BotGoalsServerStopped);
        botGoals.Controls.Add(_botGoalsSettings);
        tabs.TabPages.Add(botGoals);
        tabs.TabPages.Add(auction);
        var bots = new TabPage("Bots") { BackColor = DaocTheme.Panel, ForeColor = DaocTheme.Text };
        bots.Controls.Add(BuildBotsPage());
        tabs.TabPages.Add(bots);
        return tabs;
    }

    private Control BuildXpSettingsPanel()
    {
        var surface = new InsetPanel
        {
            Dock = DockStyle.Top,
            Height = 394,
            Margin = new Padding(18),
            Padding = new Padding(20),
            Accent = DaocTheme.Gold,
        };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 8,
            BackColor = Color.Transparent,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var titlePanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        titlePanel.Controls.Add(new Label
        {
            AutoSize = true,
            Text = "OPTIONS",
            Font = new Font("Georgia", 13f, FontStyle.Bold),
            ForeColor = DaocTheme.GoldLight,
            Location = new Point(0, 12),
        });
        layout.Controls.Add(titlePanel, 0, 0);
        layout.SetColumnSpan(titlePanel, 3);
        layout.Controls.Add(XpRateLabel("YOUR PLAYER XP"), 0, 1);
        layout.Controls.Add(_playerXpRate, 1, 1);
        layout.Controls.Add(XpRateDescription("Applies to real player characters only."), 2, 1);
        layout.Controls.Add(XpRateLabel("AUTONOMOUS BOT XP"), 0, 2);
        layout.Controls.Add(_botXpRate, 1, 2);
        layout.Controls.Add(XpRateDescription("Applies to persistent player bots only; companion helpers remain XP-neutral."), 2, 2);
        _xpSettingsStatus.Dock = DockStyle.Fill;
        _xpSettingsStatus.TextAlign = ContentAlignment.MiddleLeft;
        _xpSettingsStatus.Font = new Font("Georgia", 9f, FontStyle.Bold | FontStyle.Italic);
        layout.Controls.Add(_makeMeGm, 0, 3);
        layout.SetColumnSpan(_makeMeGm, 2);
        layout.Controls.Add(XpRateDescription("Applies to your account at the next server startup. (Mobs will not attack you with /gmstealth on.)"), 2, 3);
        _makeMeGm.CheckedChanged += async (_, _) => await SaveGmSettingAsync();
        layout.Controls.Add(_rvrAnnouncements, 0, 4);
        layout.SetColumnSpan(_rvrAnnouncements, 2);
        layout.Controls.Add(XpRateDescription("Screen and chat announcements to every realm when frontier or battleground keeps and relics fall, or sieges start."), 2, 4);
        _rvrAnnouncements.CheckedChanged += async (_, _) => await SaveAnnouncementSettingAsync();
        layout.Controls.Add(_pveAnnouncements, 0, 5);
        layout.SetColumnSpan(_pveAnnouncements, 2);
        layout.Controls.Add(XpRateDescription("Screen announcements when realm raids form, and to every realm when a final boss (epic dungeons, Summoner's Hall, Darkness Falls) is defeated."), 2, 5);
        _pveAnnouncements.CheckedChanged += async (_, _) => await SaveAnnouncementSettingAsync();
        layout.Controls.Add(_botDiagnostics, 0, 6);
        layout.SetColumnSpan(_botDiagnostics, 2);
        layout.Controls.Add(XpRateDescription("For testing bot AI: writes every bot decision to the server log. Leave off for normal play (smaller logs, less disk work). Takes effect within 5 seconds, even while the server runs."), 2, 6);
        _botDiagnostics.Checked = File.Exists(BotDiagnosticsFlagPath);
        _botDiagnostics.CheckedChanged += (_, _) => SaveBotDiagnosticsSetting();
        layout.Controls.Add(_xpSettingsStatus, 0, 7);
        layout.SetColumnSpan(_xpSettingsStatus, 3);
        surface.Controls.Add(layout);
        CardRowFit.AttachCard(surface, layout);
        return surface;
    }

    private readonly Label _updateRepairStatus = new() { Dock = DockStyle.Fill, ForeColor = DaocTheme.Parchment, TextAlign = ContentAlignment.MiddleLeft,
        Font = new Font("Georgia", 9f, FontStyle.Bold | FontStyle.Italic) };
    private Button? _importProgressButton;
    private Button? _repairClientButton;

    /// <summary>IMPORT PROGRESS (saves from another folder) and REPAIR CLIENT (the client copy checked and patched again).</summary>
    private Control BuildUpdateRepairPanel()
    {
        var surface = new InsetPanel { Dock = DockStyle.Top, Height = 296, Margin = new Padding(18), Padding = new Padding(20), Accent = DaocTheme.Gold };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, BackColor = Color.Transparent };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var title = new Label
        {
            AutoSize = true,
            Text = "UPDATE AND REPAIR",
            Font = new Font("Georgia", 13f, FontStyle.Bold),
            ForeColor = DaocTheme.GoldLight,
            Margin = new Padding(0, 8, 0, 0),
        };
        layout.Controls.Add(title, 0, 0);
        layout.SetColumnSpan(title, 2);
        // CHECK FOR UPDATES and its "check automatically" setting (MainForm.Updates.cs).
        _checkUpdatesButton = ActionButton("CHECK FOR UPDATES", Color.FromArgb(150, 112, 52));
        _checkUpdatesButton.Dock = DockStyle.Fill;
        _checkUpdatesButton.Margin = new Padding(0, 6, 12, 14);
        _checkUpdatesButton.Click += async (_, _) => await CheckForUpdatesAsync(asked: true);
        layout.Controls.Add(_checkUpdatesButton, 0, 1);
        layout.Controls.Add(BuildUpdateCheckDescription(), 1, 1);
        _importProgressButton = ActionButton("IMPORT PROGRESS", Color.FromArgb(92, 120, 84));
        _importProgressButton.Dock = DockStyle.Fill;
        _importProgressButton.Margin = new Padding(0, 6, 12, 6);
        _importProgressButton.Click += async (_, _) => await ImportProgressAsync();
        layout.Controls.Add(_importProgressButton, 0, 2);
        layout.Controls.Add(XpRateDescription("Installed this release in a new folder? Bring your account, characters, items, bots, houses, guilds, " +
            "fishing and artifacts from your old folder. The old folder is only read, and this folder's world is backed up first."), 1, 2);
        _repairClientButton = ActionButton("REPAIR CLIENT", Color.FromArgb(92, 84, 128));
        _repairClientButton.Dock = DockStyle.Fill;
        _repairClientButton.Margin = new Padding(0, 6, 12, 6);
        _repairClientButton.Click += async (_, _) => await RepairClientAsync();
        layout.Controls.Add(_repairClientButton, 0, 3);
        layout.Controls.Add(XpRateDescription("The game crashes, art is missing, or a file was changed? Checks every file of the game's client copy " +
            "against your Dark Age of Camelot folder, restores what differs and patches Divided Realms in again. Your game settings are kept."), 1, 3);
        layout.Controls.Add(_updateRepairStatus, 0, 4);
        layout.SetColumnSpan(_updateRepairStatus, 2);
        surface.Controls.Add(layout);
        CardRowFit.AttachCard(surface, layout);
        return surface;
    }

    private void SetUpdateRepairBusy(bool busy)
    {
        if (_importProgressButton != null) _importProgressButton.Enabled = !busy;
        if (_repairClientButton != null) _repairClientButton.Enabled = !busy;
        if (_checkUpdatesButton != null) _checkUpdatesButton.Enabled = !busy && !_updating;
    }

    private async Task ImportProgressAsync()
    {
        if (IsServerRunning() || FindExactServerProcess() is not null)
        {
            MessageBox.Show(this, "Stop the server first, then import.", "Import progress", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dialog = new FolderBrowserDialog
        {
            Description = "Choose your OLD Divided Realms or Offline DAoC folder (the one you played in before)",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string old = dialog.SelectedPath;
        OfflineDaoc.ProgressImport.ImportSummary found;
        try
        {
            OfflineDaoc.ProgressImport.ImportEngine.Release = "this version";
            if (string.Equals(OfflineDaoc.ProgressImport.ImportEngine.LocateRuntime(old), Path.GetFullPath(_root), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("That is this folder. Choose the folder you played in before.");
            found = OfflineDaoc.ProgressImport.ImportEngine.Inspect(old);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Can't import from that folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(this, $"Found {found.Accounts:N0} account(s), {found.Characters:N0} character(s), {found.Bots:N0} bots and " +
                $"{found.InventoryItems:N0} items in:\n{old}\n\nThis REPLACES the saved progress in this folder with that save. This folder's world " +
                "is backed up first, and the old folder isn't changed.\n\nImport now?", "Import progress", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        bool leaveBots = false;
        if (found.SluaghbinderBots > 0)
        {
            if (MessageBox.Show(this, $"{found.SluaghbinderBots:N0} of the old bots are Sluaghbinders, a class this game no longer has. They and the " +
                    "items they carry stay behind. Continue?", "Import progress", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            leaveBots = true;
        }
        if (!PrepareWorld()) return;  // this folder needs its own world first, made from the clean one
        SetUpdateRepairBusy(true);
        try
        {
            string backup = await Task.Run(() => OfflineDaoc.ProgressImport.ImportEngine.Import(old, _root,
                line => BeginInvoke(() => _updateRepairStatus.Text = line), leaveBots));
            _updateRepairStatus.Text = "PROGRESS IMPORTED";
            MessageBox.Show(this, "Your progress is in this folder now. Start the server and enter the realm as usual; your login is the old " +
                $"folder's.\n\nThis folder's world from before the import is kept in:\n{backup}", "Progress imported",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _updateRepairStatus.Text = "IMPORT FAILED: nothing was changed";
            MessageBox.Show(this, "The import didn't finish, so this folder was left as it was:\n" + ex.Message, "Import failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetUpdateRepairBusy(false);
        }
    }

    private async Task RepairClientAsync()
    {
        if (_modernClient == null)
        {
            MessageBox.Show(this, "There is no game client to repair here: this folder has no Divided Realms client set up. " +
                "Unpack a Divided Realms release into this folder, then press Play to set up the client.", "Repair client",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        string client = _modernClient.ClientDirectory;
        if (ClientRunningFrom(client))
        {
            MessageBox.Show(this, "Close the game first, then repair.", "Repair client", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ModernClientSetup.Patch patch;
        try { patch = ModernClientSetup.Load(_root); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Client patch missing", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (!ModernClientSetup.IsSetUp(_modernClient))
        {
            ModernClientSetupForm.EnsureSetUp(this, _modernClient, _root);  // never set up: the normal setup does it all
            return;
        }
        string? source = ModernClientSetup.RememberedSource(client);
        if (source == null || ModernClientSetup.CheckSource(source, patch) != null)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = $"Choose your Dark Age of Camelot {patch.ClientVersion} folder (with game.dll and camelot.exe). It is only read.",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false,
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (ModernClientSetup.CheckSource(dialog.SelectedPath, patch) is { } problem)
            {
                MessageBox.Show(this, problem, "Repair client", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            source = dialog.SelectedPath;
        }
        if (MessageBox.Show(this, $"Every game file in this game's client copy is checked against:\n{source}\n\nFiles that differ or are " +
                "missing are copied again and Divided Realms' changes are patched in again. Your settings and character layouts are kept. " +
                "Your own Dark Age of Camelot folder isn't changed. This can take a few minutes.\n\nRepair now?", "Repair client",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        SetUpdateRepairBusy(true);
        var progress = new Progress<(long Done, long Total, string File)>(p => _updateRepairStatus.Text =
            p.File.Length == 0 ? "Checked." : $"Checking {p.Done * 100 / Math.Max(1, p.Total)}%: {p.File}");
        try
        {
            var (repatched, restored) = await Task.Run(() => ModernClientSetup.Repair(client, source, patch, progress, CancellationToken.None));
            _updateRepairStatus.Text = "CLIENT REPAIRED";
            MessageBox.Show(this, repatched + restored == 0
                    ? "Every file checked out: your client copy was already in order."
                    : $"Repaired: {restored} game file(s) copied again and {repatched} Divided Realms file(s) patched again. Use PLAY as usual.",
                "Client repaired", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            _updateRepairStatus.Text = "REPAIR FAILED";
            MessageBox.Show(this, "The repair didn't finish:\n" + ex.Message + "\n\nRun it again; files it already repaired stay repaired.",
                "Repair failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetUpdateRepairBusy(false);
        }
    }

    /// <summary>True while a game process runs from <paramref name="client"/> (its files can't be replaced then).</summary>
    private static bool ClientRunningFrom(string client)
    {
        string root = Path.GetFullPath(client).TrimEnd('\\') + "\\";
        foreach (var process in Process.GetProcesses())
        using (process)
        {
            if (process.ProcessName is not ("game" or "camelot" or "connect-local1130")) continue;
            try
            {
                if (process.MainModule?.FileName is { } file && file.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch (System.ComponentModel.Win32Exception) { }  // another user's or an elevated process: not this game's
        }
        return false;
    }

    private static Label XpRateLabel(string text) => new()
    {
        Dock = DockStyle.Fill,
        Text = text,
        ForeColor = DaocTheme.Parchment,
        Font = new Font("Georgia", 9f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
    };

    private static Label XpRateDescription(string text) => new()
    {
        Dock = DockStyle.Fill,
        Text = text,
        ForeColor = DaocTheme.Parchment,
        Font = new Font("Georgia", 9.25f, FontStyle.Bold),
        TextAlign = ContentAlignment.MiddleLeft,
    };

    private static void ConfigureXpRateSelector(ComboBox selector)
    {
        StyleInput(selector);
        selector.Anchor = AnchorStyles.Left;
        selector.Margin = new Padding(0, 10, 0, 9);
        selector.Items.AddRange(new object[]
        {
            new XpRateOption(1, "1×  Original"),
            new XpRateOption(2, "2×"),
            new XpRateOption(3, "3×"),
            new XpRateOption(5, "5×"),
            new XpRateOption(10, "10×"),
        });
    }

    private Control BuildActiveGroupsPanel()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 3,
            ColumnCount = 1,
            Padding = new Padding(7),
            BackColor = DaocTheme.Panel,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "⚔  ACTIVE GROUPS  •  Name (MM:SS) shows the meet-up deadline",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Georgia", 9.5f, FontStyle.Bold),
            ForeColor = DaocTheme.GoldLight,
            BackColor = DaocTheme.StoneDark,
            Padding = new Padding(11, 0, 0, 0),
            BorderStyle = BorderStyle.Fixed3D,
        }, 0, 0);

        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(3) };
        StyleInput(_groupSearch);
        filters.Controls.Add(_groupSearch);
        var clearSearch = ActionButton("CLEAR", DaocTheme.Panel);
        clearSearch.Width = 80;
        clearSearch.Click += (_, _) => _groupSearch.Clear();
        filters.Controls.Add(clearSearch);
        filters.Controls.Add(_groupSearchStatus);
        layout.Controls.Add(filters, 0, 1);

        _groupsPanel.Dock = DockStyle.Fill;
        _groupsPanel.AutoScroll = true;
        _groupsPanel.FlowDirection = FlowDirection.TopDown;
        _groupsPanel.WrapContents = false;
        _groupsPanel.Padding = new Padding(3, 6, 3, 6);
        _groupsPanel.BackColor = DaocTheme.Panel;
        _groupsPanel.SizeChanged += (_, _) => ResizeGroupCards();
        layout.Controls.Add(_groupsPanel, 0, 2);
        return layout;
    }

    private Control BuildActiveRvrPanel()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 4,
            ColumnCount = 1,
            Padding = new Padding(7),
            BackColor = DaocTheme.Panel,
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _rvrUpdated.Dock = DockStyle.Fill;
        _rvrUpdated.TextAlign = ContentAlignment.MiddleLeft;
        _rvrUpdated.Font = new Font("Georgia", 9f, FontStyle.Bold);
        _rvrUpdated.ForeColor = DaocTheme.GoldLight;
        _rvrUpdated.Padding = new Padding(8, 0, 0, 0);
        layout.Controls.Add(BuildActiveRvrHeader(), 0, 0);

        _rvrGrid.Dock = DockStyle.Fill;
        _rvrGrid.ReadOnly = true;
        _rvrGrid.AllowUserToAddRows = false;
        _rvrGrid.AllowUserToDeleteRows = false;
        _rvrGrid.AllowUserToResizeRows = false;
        _rvrGrid.AutoGenerateColumns = false;
        _rvrGrid.RowHeadersVisible = false;
        _rvrGrid.MultiSelect = false;
        _rvrGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _rvrGrid.BackgroundColor = DaocTheme.StoneDark;
        _rvrGrid.BorderStyle = BorderStyle.Fixed3D;
        _rvrGrid.GridColor = Color.FromArgb(78, 70, 56);
        _rvrGrid.EnableHeadersVisualStyles = false;
        _rvrGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(61, 54, 43),
            ForeColor = DaocTheme.GoldLight,
            SelectionBackColor = Color.FromArgb(61, 54, 43),
            Font = new Font("Georgia", 8.25f, FontStyle.Bold),
            Padding = new Padding(2),
        };
        _rvrGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(35, 31, 26),
            ForeColor = DaocTheme.Text,
            SelectionBackColor = Color.FromArgb(90, 72, 43),
            SelectionForeColor = DaocTheme.GoldLight,
            Padding = new Padding(2),
            Font = new Font("Georgia", 8.25f),
        };
        _rvrGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(42, 37, 30) };
        _rvrGrid.ColumnHeadersHeight = 28;
        _rvrGrid.RowTemplate.Height = 25;
        _rvrGrid.DataSource = _rvrSource;
        _rvrGrid.DataError += IgnoreStaleRowError;
        _rvrGrid.Columns.Add(TextColumn("Name / meet-up", "NameWithMeetUpTimer", 135));
        _rvrGrid.Columns.Add(TextColumn("Realm", "Realm", 70));
        _rvrGrid.Columns.Add(TextColumn("Class", "ClassName", 95));
        _rvrGrid.Columns.Add(TextColumn("Lvl", "Level", 45));
        _rvrGrid.Columns.Add(TextColumn("Zone", "ZoneName", 100));
        _rvrGrid.Columns.Add(TextColumn("Formation", "RvrFormation", 100));
        _rvrGrid.Columns.Add(TextColumn("Phase", "ObjectivePhase", 85));
        _rvrGrid.Columns.Add(TextColumn("Task left", "TaskRemaining", 90));
        _rvrGrid.Columns.Add(TextColumn("Current objective", "Activity", 260, DataGridViewAutoSizeColumnMode.Fill));
        _rvrGrid.CellFormatting += (_, eventArgs) =>
        {
            if (eventArgs.RowIndex < 0 || eventArgs.ColumnIndex < 0 || _rvrGrid.Rows[eventArgs.RowIndex].DataBoundItem is not BotRow bot)
                return;
            if (_rvrGrid.Columns[eventArgs.ColumnIndex].DataPropertyName == "Realm")
            {
                eventArgs.CellStyle.ForeColor = bot.Realm switch
                {
                    "Albion" => Color.FromArgb(225, 116, 105),
                    "Midgard" => Color.FromArgb(124, 161, 215),
                    "Hibernia" => Color.FromArgb(112, 178, 112),
                    _ => Color.White,
                };
            }
        };
        foreach (DataGridViewColumn column in _rvrGrid.Columns)
            column.SortMode = DataGridViewColumnSortMode.Programmatic;
        _rvrGrid.ColumnHeaderMouseClick += (_, e) =>
        {
            string property = _rvrGrid.Columns[e.ColumnIndex].DataPropertyName;
            _rvrSortAscending = property == _rvrSortProperty ? !_rvrSortAscending : true;
            _rvrSortProperty = property;
            RenderActiveRvr();
        };

        _rvrObjectivesGrid.Dock = DockStyle.Fill;
        _rvrObjectivesGrid.ReadOnly = true;
        _rvrObjectivesGrid.AllowUserToAddRows = false;
        _rvrObjectivesGrid.AllowUserToDeleteRows = false;
        _rvrObjectivesGrid.RowHeadersVisible = false;
        _rvrObjectivesGrid.AutoGenerateColumns = false;
        _rvrObjectivesGrid.BackgroundColor = DaocTheme.StoneDark;
        _rvrObjectivesGrid.EnableHeadersVisualStyles = false;
        _rvrObjectivesGrid.ColumnHeadersDefaultCellStyle = _rvrGrid.ColumnHeadersDefaultCellStyle.Clone();
        _rvrObjectivesGrid.DefaultCellStyle = _rvrGrid.DefaultCellStyle.Clone();
        _rvrObjectivesGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        _rvrObjectivesGrid.Columns.Add(TextColumn("Type", "Marker", 110));
        _rvrObjectivesGrid.Columns.Add(TextColumn("Keep / relic", "Name", 165));
        _rvrObjectivesGrid.Columns.Add(TextColumn("Held by", "Owner", 85));
        _rvrObjectivesGrid.Columns.Add(TextColumn("Battle status", "State", 180));
        _rvrObjectivesGrid.Columns[^1].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _rvrObjectivesGrid.Columns.Add(TextColumn("Carrier", "Carrier", 110));
        _rvrObjectivesGrid.Columns.Add(TextColumn("Location", "Location", 110));
        _rvrObjectivesGrid.Columns.Add(TextColumn("Rally attendance / battle", "Forces", 260, DataGridViewAutoSizeColumnMode.Fill));
        _rvrObjectivesGrid.Columns[^1].MinimumWidth = 260;
        _rvrObjectivesGrid.Columns[^1].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _rvrObjectivesGrid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _rvrObjectivesGrid.Rows[e.RowIndex].DataBoundItem is not RvrObjective row) return;
            ApplyRvrStatusStyle(e.CellStyle, row.State);
        };
        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _rvrRealm.Items.AddRange(["All realms", "Albion", "Midgard", "Hibernia"]);
        _rvrRealm.SelectedIndex = 0;
        _rvrRealm.SelectedIndexChanged += (_, _) => RenderActiveRvr();
        _rvrSearch.TextChanged += (_, _) => RenderActiveRvr();
        filters.Controls.Add(new Label { AutoSize = true, Text = "Filter:", ForeColor = DaocTheme.GoldLight, Padding = new Padding(0, 5, 0, 0) });
        filters.Controls.Add(_rvrRealm);
        filters.Controls.Add(_rvrSearch);
        filters.Controls.Add(new Label { AutoSize = true, Text = "Click column headings to sort · uses the main Refresh", ForeColor = DaocTheme.GoldLight, Padding = new Padding(5, 5, 0, 0) });
        layout.Controls.Add(filters, 0, 2);
        layout.Controls.Add(_rvrGrid, 0, 3);
        return layout;
    }

    private void RenderActiveGroups()
    {
        _groupsPanel.SuspendLayout();
        _groupMemberLabels.Clear();
        _memberCountdowns.Clear();
        _taskCountdowns.Clear();
        // Refresh replaces cards; dispose them rather than leaking controls and fonts.
        foreach (Control oldCard in _groupsPanel.Controls.Cast<Control>().ToArray()) oldCard.Dispose();
        _groupsPanel.Controls.Clear();
        if (_groups.Count == 0)
        {
            var empty = new Label
            {
                AutoSize = false,
                Width = Math.Max(400, _groupsPanel.ClientSize.Width - 28),
                Height = 72,
                Text = "No active playerbot groups in the current snapshot.\nGroups appear here after matchmaking and disappear after disbanding.",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = DaocTheme.Muted,
                BackColor = DaocTheme.StoneDark,
                Font = new Font("Georgia", 9f, FontStyle.Italic),
                BorderStyle = BorderStyle.Fixed3D,
            };
            _groupsPanel.Controls.Add(empty);
            UiScale.ApplyToNewControl(empty);
        }
        else
        {
            int number = 1;
            foreach (GroupRow group in _groups.OrderBy(row => row.Realm).ThenBy(row => row.GroupId, StringComparer.OrdinalIgnoreCase))
            {
                Control card = BuildGroupCard(group, number++);
                _groupsPanel.Controls.Add(card);
                UiScale.ApplyToNewControl(card);
            }
        }
        ResizeGroupCards();
        _groupsPanel.ResumeLayout();
        ApplyGroupSearch();
    }

    private void ApplyGroupSearch()
    {
        // Work entirely on the last dashboard snapshot. No DB query, HTTP call,
        // refresh, or new card construction is performed while typing.
        string query = _groupSearch.Text.Trim();
        Control? first = null;
        Control? exact = null;
        int matches = 0;
        _groupsPanel.SuspendLayout();
        foreach (Control card in _groupsPanel.Controls)
        {
            if (card.Tag is not GroupRow group) continue;
            bool visible = query.Length == 0 ||
                group.Realm.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                group.Members.Any(member => member.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    member.ZoneName.Contains(query, StringComparison.OrdinalIgnoreCase));
            card.Visible = visible;
            if (!visible) continue;
            matches++;
            first ??= card;
            if (query.Length > 0 && group.Members.Any(member => member.Name.Equals(query, StringComparison.OrdinalIgnoreCase)))
                exact ??= card;
        }
        foreach (Label label in _groupMemberLabels)
        {
            bool hit = query.Length > 0 && label.Tag is string name && name.Contains(query, StringComparison.OrdinalIgnoreCase);
            label.BackColor = hit ? Color.FromArgb(105, 79, 30) : Color.Transparent;
            label.ForeColor = hit ? DaocTheme.GoldLight : DaocTheme.Text;
        }
        _groupSearchStatus.Text = query.Length == 0 ? $"{matches} groups" : matches == 0
            ? "No group matches that bot, zone or faction in the snapshot."
            : $"{matches} matching group{(matches == 1 ? string.Empty : "s")}";
        _groupsPanel.ResumeLayout(true);
        if (query.Length > 0 && (exact ?? first) is Control target)
            _groupsPanel.ScrollControlIntoView(target);
    }

    private Control BuildGroupCard(GroupRow group, int number)
    {
        // Small parties still need room for phase, shared goal and route status.
        int memberRowsHeight = Math.Max(205, group.Members.Count * 27 + 9);
        var card = new TableLayoutPanel
        {
            Tag = group,
            Width = Math.Max(560, _groupsPanel.ClientSize.Width - 28),
            Height = 43 + memberRowsHeight,
            RowCount = 2,
            ColumnCount = 2,
            Margin = new Padding(0, 0, 0, 9),
            BackColor = Color.FromArgb(35, 31, 26),
            CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
        };
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        card.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        string levels = group.Members.Count == 0 ? "—" : group.Members.Min(member => member.Level) == group.Members.Max(member => member.Level)
            ? group.Members[0].Level.ToString()
            : $"{group.Members.Min(member => member.Level)}–{group.Members.Max(member => member.Level)}";
        var heading = new Label
        {
            Dock = DockStyle.Fill,
            Text = $"GROUP {number}  •  {group.Realm.ToUpperInvariant()}  •  {group.Members.Count} PLAYERBOT{(group.Members.Count == 1 ? string.Empty : "S")}  •  LEVELS {levels}",
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
            BackColor = RealmGroupColor(group.Realm),
            ForeColor = DaocTheme.GoldLight,
            Font = new Font("Georgia", 9f, FontStyle.Bold),
        };
        card.Controls.Add(heading, 0, 0);
        card.SetColumnSpan(heading, 2);

        var roster = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = group.Members.Count + 1, Padding = new Padding(5, 4, 5, 4), BackColor = Color.FromArgb(31, 29, 25) };
        foreach (BotRow member in group.Members.OrderBy(member => member.Level).ThenBy(member => member.Name, StringComparer.OrdinalIgnoreCase))
        {
            roster.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            var memberLabel = new Label
            {
                Tag = member.Name,
                Dock = DockStyle.Fill,
                Text = GroupMemberText(member),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 0, 0),
                ForeColor = DaocTheme.Text,
                BackColor = Color.Transparent,
                Font = new Font("Georgia", 8.25f),
            };
            roster.Controls.Add(memberLabel);
            _groupMemberLabels.Add(memberLabel);
            _memberCountdowns.Add((memberLabel, member));
        }
        roster.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        card.Controls.Add(roster, 0, 1);
        var details = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(44, 38, 29) };
        details.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = $"LEADER: {group.LeaderName}\nTOWN: {group.RendezvousName}\nPULLER: {group.PullerName}\n\n" +
                   $"{group.Phase.ToUpperInvariant()}\n\n{group.SharedGoal}\n\n{group.Status}",
            TextAlign = ContentAlignment.TopLeft,
            Padding = new Padding(13, 10, 10, 8),
            ForeColor = Color.FromArgb(214, 196, 151),
            BackColor = Color.FromArgb(44, 38, 29),
            Font = new Font("Georgia", 8.5f),
        });
        // Arrived meetup members intentionally have no personal deadline. Do
        // not choose one of those rows as the card's clock owner or the group
        // falsely displays 0:00 while other members still have time remaining.
        BotRow? timerOwner = group.Phase == "Meeting up"
            ? group.Members.Where(member => member.AssemblyRemainingMilliseconds.HasValue)
                .OrderByDescending(member => member.AssemblyRemainingMilliseconds)
                .FirstOrDefault()
            : group.Members.FirstOrDefault();
        if (timerOwner != null)
        {
            var timerLabel = new Label
            {
                Dock = DockStyle.Top, Height = 28, Padding = new Padding(13, 4, 0, 0),
                Text = timerOwner.GroupTimerText, ForeColor = DaocTheme.GoldLight,
                Font = new Font("Georgia", 8.5f, FontStyle.Bold)
            };
            details.Controls.Add(timerLabel);
            _taskCountdowns.Add((timerLabel, timerOwner));
        }
        card.Controls.Add(details, 1, 1);
        return card;
    }

    private void ResizeGroupCards()
    {
        int width = Math.Max(UiScale.Px(_groupsPanel, 560), _groupsPanel.ClientSize.Width - UiScale.Px(_groupsPanel, 28));
        foreach (Control control in _groupsPanel.Controls)
            control.Width = width;
    }

    private static Color RealmGroupColor(string realm) => realm switch
    {
        "Albion" => Color.FromArgb(76, 42, 35),
        "Midgard" => Color.FromArgb(37, 54, 75),
        "Hibernia" => Color.FromArgb(43, 66, 38),
        _ => Color.FromArgb(61, 54, 43),
    };

    private Control BuildFilters()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(5, 7, 0, 4), BackColor = DaocTheme.Panel };
        StyleInput(_realmFilter);
        StyleInput(_search);
        panel.Controls.Add(_realmFilter);
        panel.Controls.Add(_search);
        _refreshButton = ActionButton("REFRESH", Color.FromArgb(126, 104, 67));
        _refreshButton.Width = 100;
        _refreshButton.Click += async (_, _) => await RefreshDashboardAsync();
        panel.Controls.Add(_refreshButton);
        _deleteBotButton = ActionButton("DELETE CHARACTER…", Color.FromArgb(151, 67, 57));
        _deleteBotButton.Width = 174;
        _deleteBotButton.Enabled = false;
        _deleteBotButton.Click += async (_, _) => await DeleteSelectedBotAsync();
        panel.Controls.Add(_deleteBotButton);
        panel.Controls.Add(_onlineOnly);
        _helpTip.SetToolTip(_onlineOnly, "Show only online bots in the current realm and search results. Uncheck to show all bots.");
        return panel;
    }

    private Control BuildFooter()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = DaocTheme.StoneDark,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(_footer, 0, 0);
        panel.Controls.Add(_autoRefreshCountdownCaption, 1, 0);
        panel.Controls.Add(_autoRefreshCountdownValue, 2, 0);
        return panel;
    }

    private Control BuildAuctionPanel()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(7), BackColor = Color.FromArgb(48, 38, 26) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 39));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var exchangeHeader = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(69, 51, 31) };
        exchangeHeader.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            Text = "✦  THE REALM EXCHANGE  ✦    Camelot • Jordheim • Tir na Nog",
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Georgia", 10f, FontStyle.Bold),
            ForeColor = DaocTheme.GoldLight,
            BackColor = Color.FromArgb(69, 51, 31),
            Padding = new Padding(11, 0, 0, 0),
            BorderStyle = BorderStyle.Fixed3D,
        });
        var salesButton = ActionButton("50 MOST RECENTLY SOLD", DaocTheme.Gold);
        salesButton.Dock = DockStyle.Right;
        salesButton.Width = 215;
        salesButton.Click += (_, _) =>
        {
            if (_salesLedger == null || _salesLedger.IsDisposed)
            {
                _salesLedger = new ExchangeSalesForm(_database);
                _salesLedger.Show(this);
            }
            else { _salesLedger.WindowState = FormWindowState.Normal; _salesLedger.Activate(); }
        };
        exchangeHeader.Controls.Add(salesButton);
        _refreshExchangeButton = ActionButton("REFRESH REALM EXCHANGE", Color.FromArgb(126, 104, 67));
        _refreshExchangeButton.Dock = DockStyle.Right;
        _refreshExchangeButton.Width = 215;
        _refreshExchangeButton.Click += async (_, _) => await RefreshRealmExchangeAsync();
        exchangeHeader.Controls.Add(_refreshExchangeButton);
        layout.Controls.Add(exchangeHeader, 0, 0);

        var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 3), BackColor = Color.FromArgb(48, 38, 26) };
        _auctionSearch.BackColor = DaocTheme.PanelAlt;
        _auctionSearch.ForeColor = DaocTheme.Text;
        _auctionSearch.BorderStyle = BorderStyle.FixedSingle;
        filters.Controls.Add(_auctionSearch);
        foreach (string realm in new[] { "Albion", "Midgard", "Hibernia" })
            _auctionRealmTabs.TabPages.Add(realm);
        _auctionRealmTabs.SelectedIndex = 0;
        filters.Controls.Add(_auctionRealmTabs);
        filters.Controls.Add(new Label
        {
            AutoSize = true,
            Margin = new Padding(12, 6, 0, 0),
            Text = "Listings expire after 24h • startup/manual refresh only",
            ForeColor = Color.FromArgb(196, 174, 126),
            Font = new Font("Georgia", 8f, FontStyle.Italic),
        });
        layout.Controls.Add(filters, 0, 1);

        ConfigureAuctionGrid();
        layout.Controls.Add(_auctionGrid, 0, 2);
        return layout;
    }

    private void ConfigureAuctionGrid()
    {
        _auctionGrid.Dock = DockStyle.Fill;
        _auctionGrid.ReadOnly = true;
        _auctionGrid.AllowUserToAddRows = false;
        _auctionGrid.AllowUserToDeleteRows = false;
        _auctionGrid.AllowUserToResizeRows = false;
        _auctionGrid.AutoGenerateColumns = false;
        _auctionGrid.RowHeadersVisible = false;
        _auctionGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _auctionGrid.BackgroundColor = Color.FromArgb(205, 187, 144);
        _auctionGrid.BorderStyle = BorderStyle.Fixed3D;
        _auctionGrid.GridColor = Color.FromArgb(127, 103, 64);
        _auctionGrid.EnableHeadersVisualStyles = false;
        _auctionGrid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(80, 59, 35), ForeColor = DaocTheme.GoldLight,
            SelectionBackColor = Color.FromArgb(80, 59, 35), Font = new Font("Georgia", 8.25f, FontStyle.Bold), Padding = new Padding(2),
        };
        _auctionGrid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(215, 199, 157), ForeColor = DaocTheme.Ink,
            SelectionBackColor = Color.FromArgb(117, 85, 45), SelectionForeColor = Color.White, Padding = new Padding(2),
            Font = new Font("Georgia", 8.25f),
        };
        _auctionGrid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(201, 182, 138) };
        _auctionGrid.ColumnHeadersHeight = 28;
        _auctionGrid.RowTemplate.Height = 25;
        _auctionGrid.DataSource = _auctionSource;
        _auctionGrid.DataError += IgnoreStaleRowError;
        _auctionGrid.Columns.Add(TextColumn("Item", "ItemName", 230, DataGridViewAutoSizeColumnMode.Fill));
        _auctionGrid.Columns.Add(TextColumn("Seller", "Seller", 130));
        _auctionGrid.Columns.Add(TextColumn("Level", "ItemLevel", 60));
        _auctionGrid.Columns.Add(TextColumn("Qty", "Quantity", 55));
        _auctionGrid.Columns.Add(TextColumn("Sale type", "CurrentBid", 105));
        _auctionGrid.Columns.Add(TextColumn("Price", "Buyout", 120));
        _auctionGrid.Columns.Add(TextColumn("Expires / remaining", "Expires", 210));
        _auctionGrid.Columns.Add(TextColumn("Realm", "State", 85));
        foreach (DataGridViewColumn column in _auctionGrid.Columns)
            column.SortMode = DataGridViewColumnSortMode.Programmatic;
        _auctionGrid.ColumnHeaderMouseClick += (_, eventArgs) => SortAuctionsByColumn(eventArgs.ColumnIndex);
    }

    private Control BuildGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.BackgroundColor = DaocTheme.StoneDark;
        _grid.BorderStyle = BorderStyle.Fixed3D;
        _grid.GridColor = Color.FromArgb(78, 70, 56);
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(61, 54, 43),
            ForeColor = DaocTheme.GoldLight,
            SelectionBackColor = Color.FromArgb(61, 54, 43),
            Font = new Font("Georgia", 8.25f, FontStyle.Bold),
            Padding = new Padding(2),
        };
        _grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(35, 31, 26),
            ForeColor = DaocTheme.Text,
            SelectionBackColor = Color.FromArgb(90, 72, 43),
            SelectionForeColor = DaocTheme.GoldLight,
            Padding = new Padding(2),
            Font = new Font("Georgia", 8.25f),
        };
        _grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(42, 37, 30) };
        _grid.ColumnHeadersHeight = 28;
        _grid.RowTemplate.Height = 25;
        _grid.DataSource = _botSource;
        _grid.DataError += IgnoreStaleRowError;
        _grid.Columns.Add(TextColumn("Name", "Name", 120));
        _grid.Columns.Add(TextColumn("Realm", "Realm", 70));
        _grid.Columns.Add(TextColumn("Race", "RaceName", 85));
        _grid.Columns.Add(TextColumn("Gender", "Gender", 60));
        _grid.Columns.Add(TextColumn("Class", "ClassName", 105));
        _grid.Columns.Add(TextColumn("Lvl", "Level", 45));
        _grid.Columns.Add(TextColumn("Zone", "ZoneName", 110));
        _grid.Columns.Add(TextColumn("Task left", "TaskRemaining", 95));
        _grid.Columns.Add(TextColumn("Activity", "Activity", 210, DataGridViewAutoSizeColumnMode.Fill));
        _grid.Columns.Add(TextColumn("State", "State", 65));
        foreach (DataGridViewColumn column in _grid.Columns)
            column.SortMode = DataGridViewColumnSortMode.Programmatic;
        _grid.ColumnHeaderMouseClick += (_, eventArgs) => SortBotsByColumn(eventArgs.ColumnIndex);
        _grid.CellFormatting += (_, eventArgs) =>
        {
            if (eventArgs.RowIndex < 0 || eventArgs.ColumnIndex < 0 || _grid.Rows[eventArgs.RowIndex].DataBoundItem is not BotRow bot) return;
            if (_grid.Columns[eventArgs.ColumnIndex].DataPropertyName == "Realm")
            {
                eventArgs.CellStyle.ForeColor = bot.Realm switch
                {
                    "Albion" => Color.FromArgb(225, 116, 105),
                    "Midgard" => Color.FromArgb(124, 161, 215),
                    "Hibernia" => Color.FromArgb(112, 178, 112),
                    _ => Color.White,
                };
            }

            if (!bot.IsOnline)
            {
                eventArgs.CellStyle.BackColor = eventArgs.RowIndex % 2 == 0
                    ? Color.FromArgb(29, 28, 25)
                    : Color.FromArgb(33, 31, 27);
                eventArgs.CellStyle.ForeColor = _grid.Columns[eventArgs.ColumnIndex].DataPropertyName == "Realm"
                    ? Color.FromArgb(eventArgs.CellStyle.ForeColor.R / 2 + 45, eventArgs.CellStyle.ForeColor.G / 2 + 42, eventArgs.CellStyle.ForeColor.B / 2 + 36)
                    : Color.FromArgb(126, 120, 107);
                eventArgs.CellStyle.SelectionBackColor = Color.FromArgb(68, 61, 50);
                eventArgs.CellStyle.SelectionForeColor = Color.FromArgb(188, 178, 153);
            }
        };
        _grid.SelectionChanged += (_, _) => UpdateDeleteButton();
        _grid.CellMouseDown += (_, eventArgs) =>
        {
            if (eventArgs.Button != MouseButtons.Right || eventArgs.RowIndex < 0)
                return;

            _grid.ClearSelection();
            DataGridViewRow row = _grid.Rows[eventArgs.RowIndex];
            row.Selected = true;
            _grid.CurrentCell = row.Cells[eventArgs.ColumnIndex >= 0 ? eventArgs.ColumnIndex : 0];
        };
        var menu = new ContextMenuStrip();
        var teleportItem = new ToolStripMenuItem("Teleport to");
        teleportItem.Click += async (_, _) => await TeleportToSelectedBotAsync();
        menu.Items.Add(teleportItem);
        menu.Items.Add(new ToolStripSeparator());
        var deleteItem = new ToolStripMenuItem("Delete character forever…");
        deleteItem.Click += async (_, _) => await DeleteSelectedBotAsync();
        menu.Items.Add(deleteItem);
        menu.Opening += (_, args) =>
        {
            BotRow? bot = SelectedBot();
            bool canTeleport = bot is { BotId: not null, IsOnline: true, DeletionQueued: false } && IsServerRunning();
            bool canDelete = bot?.CanDelete == true;
            teleportItem.Enabled = canTeleport;
            teleportItem.ToolTipText = canTeleport ? $"Teleport your logged-in character to {bot!.Name}." : "The server and selected playerbot must both be online.";
            deleteItem.Enabled = canDelete;
            args.Cancel = bot == null || !canTeleport && !canDelete;
        };
        _grid.ContextMenuStrip = menu;
        return _grid;
    }

    private async Task RefreshDashboardAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        Dictionary<Button, bool> buttonStates = CaptureAndDisableButtonsForSnapshot();
        bool buttonsRestored = false;
        if (_refreshButton != null)
        {
            _refreshButton.Text = "READING…";
        }
        _footer.Text = "Reading current playerbot status…";
        try
        {
            var snapshot = await Task.Run(ReadSnapshot);
            // Restore the pre-refresh baseline while still on the UI thread,
            // then apply the authoritative states from the completed snapshot.
            // No click can be processed between these operations.
            RestoreButtonsAfterSnapshot(buttonStates);
            buttonsRestored = true;
            _bots.Clear();
            _bots.AddRange(snapshot.Bots);
            _groups.Clear();
            _groups.AddRange(snapshot.Groups);
            _rvrWorld = snapshot.RvrWorld;
            _rvrServerRunning = snapshot.ServerState.Equals("Running", StringComparison.OrdinalIgnoreCase);
            _battlegroundsPanel.Show(_rvrWorld?.Battlegrounds, _rvrServerRunning);
            bool snapshotStarting = snapshot.ServerState.Equals("Starting", StringComparison.OrdinalIgnoreCase);
            string displayedServerState = _stoppingServer
                ? "Stopping…"
                : snapshotStarting
                    ? "Starting…"
                    : snapshot.ServerState;
            _serverState.Text = snapshot.ServerState == NotConfigured ? NotSetUp : displayedServerState.ToUpperInvariant();
            _serverState.ForeColor = _stoppingServer
                ? DaocTheme.Danger
                : snapshotStarting
                    ? DaocTheme.Gold
                : snapshot.ServerState.Equals("Running", StringComparison.OrdinalIgnoreCase)
                    ? DaocTheme.Success
                    : DaocTheme.Muted;
            _onlineValue.Text = snapshot.Bots.Count(bot => bot.IsOnline).ToString("N0");
            _albionValue.Text = RealmRosterValue(snapshot.Bots, "Albion");
            _midgardValue.Text = RealmRosterValue(snapshot.Bots, "Midgard");
            _hiberniaValue.Text = RealmRosterValue(snapshot.Bots, "Hibernia");
            UpdateBotsPageCounts(snapshot.Bots);
            _performanceValue.Text = snapshot.BotAiDelay is { } aiDelay ? $"{aiDelay.AverageMs:0.0} ms" : "—";
            // Only when the text changed: re-setting a tooltip on every refresh while the pointer is on it trips a
            // WinForms keyboard-tooltip state machine bug (KeyNotFoundException, 2026-10-30).
            string performanceTip = snapshot.BotAiDelay is { } aiPeak
                ? $"{PerformanceHelp}{Environment.NewLine}Last minute: average {aiPeak.AverageMs:0.0} ms, slowest {aiPeak.PeakMs:N0} ms over {aiPeak.Samples:N0} ticks."
                : $"{PerformanceHelp}{Environment.NewLine}Shown about a minute after the server starts.";
            if (performanceTip != _performanceTip)
            {
                _performanceTip = performanceTip;
                _helpTip.SetToolTip(_performanceValue, performanceTip);
            }
            _startButton.Enabled = !_resettingKeepsRelics && !_savingXpRates && !_stoppingServer && snapshot.ServerState == "Stopped" && File.Exists(_serverExecutable);
            _resetKeepsRelics.Enabled = !_resettingKeepsRelics && !_savingXpRates && snapshot.ServerState == "Stopped" && BotGoalsServerStopped();
            _stopButton.Enabled = _stoppingServer
                ? _forceStopOffered && !_forceStopRequested
                : snapshot.ServerState is "Running" or "Starting";
            _playButton.Enabled = !_stoppingServer && snapshot.ServerState == "Running" && File.Exists(_clientConnector);
            UpdateHome();
            UpdateXpRateControls(snapshot);
            ApplyFilter();
            UpdateDeleteButton();
            RenderActiveGroups();
            RenderActiveRvr();
            _dashboardFooterSummary = $"Realm Exchange {_auctions.Count:N0} listings • Memory {snapshot.ServerMemoryMb:0} MB • Bot status updated {DateTime.Now:T}";
            _footer.Text = _dashboardFooterSummary;
            if (snapshotStarting && !_stoppingServer && ServerPortProbe.StuckServerHint(ServerProcessAge()) is { } stuck)
                _footer.Text = stuck;
            UpdateAutoRefreshCountdown();
        }
        catch (Exception exception)
        {
            _footer.Text = $"Dashboard refresh failed: {exception.Message}";
        }
        finally
        {
            if (!buttonsRestored)
                RestoreButtonsAfterSnapshot(buttonStates);
            _refreshing = false;
            if (_refreshButton != null)
                _refreshButton.Text = "REFRESH";
        }
    }

    private async Task RefreshRealmExchangeAsync()
    {
        if (_refreshingExchange)
            return;

        _refreshingExchange = true;
        if (_refreshExchangeButton != null)
        {
            _refreshExchangeButton.Enabled = false;
            _refreshExchangeButton.Text = "READING EXCHANGE…";
        }
        _footer.Text = "Reading the Realm Exchange inventory…";
        try
        {
            List<AuctionRow> auctions = await Task.Run(ReadRealmExchangeSnapshot);
            _auctions.Clear();
            _auctions.AddRange(auctions);
            ApplyAuctionFilter();
            _dashboardFooterSummary = $"Realm Exchange {_auctions.Count:N0} listings • Exchange updated {DateTime.Now:T}";
            _footer.Text = _dashboardFooterSummary;
        }
        catch (Exception exception)
        {
            _footer.Text = $"Realm Exchange refresh failed: {exception.Message}";
        }
        finally
        {
            _refreshingExchange = false;
            if (_refreshExchangeButton != null)
            {
                _refreshExchangeButton.Text = "REFRESH REALM EXCHANGE";
                _refreshExchangeButton.Enabled = true;
            }
        }
    }

    private List<AuctionRow> ReadRealmExchangeSnapshot()
    {
        var auctions = new List<AuctionRow>();
        if (!File.Exists(_database))
            return auctions;

        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Read Only=True;Pooling=False;Default Timeout=5");
        connection.Open();
        if (!TableExists(connection, "Inventory") || !TableExists(connection, "ItemTemplate") ||
            !TableExists(connection, "ItemUnique"))
            return auctions;

        using var command = connection.CreateCommand();
        string listedUtcColumn = ColumnExists(connection, "Inventory", "RealmExchangeListedUtc")
            ? "COALESCE(i.RealmExchangeListedUtc, '')" : "''";
        command.CommandText = $"""
            SELECT COALESCE(NULLIF(u.Name, ''), NULLIF(t.Name, ''), 'Unknown item') AS ItemName,
                   COALESCE(c.Name, b.Name, 'Unknown seller') AS Seller,
                   COALESCE(u.Level, t.Level, 0) AS ItemLevel,
                   i.Count,
                   i.SellPrice,
                   CASE i.OwnerLot WHEN 65001 THEN 'Albion' WHEN 65002 THEN 'Midgard' WHEN 65003 THEN 'Hibernia' ELSE 'Unknown' END AS RealmName,
                   i.OwnerID, {listedUtcColumn} AS ListedUtc
            FROM Inventory i
            LEFT JOIN ItemTemplate t ON t.Id_nb = i.ITemplate_Id
            LEFT JOIN ItemUnique u ON u.Id_nb = i.UTemplate_Id
            LEFT JOIN DOLCharacters c ON c.DOLCharacters_ID = i.OwnerID
            LEFT JOIN offline_world_bots b ON i.OwnerID = ('offlinebot:' || b.BotId)
            WHERE i.OwnerLot IN (65001, 65002, 65003)
              AND i.SellPrice > 0
            ORDER BY RealmName, ItemLevel DESC, ItemName
            """;
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            long buyoutCopper = reader.GetInt64(4);
            string expiry = "Never (player listing)";
            if (reader.GetString(6).StartsWith("offlinebot:", StringComparison.OrdinalIgnoreCase))
            {
                expiry = "24h from first load";
                if (DateTime.TryParse(reader.GetString(7), System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind, out DateTime listedUtc))
                {
                    DateTime expiresUtc = listedUtc.ToUniversalTime().AddHours(24);
                    TimeSpan remaining = expiresUtc - DateTime.UtcNow;
                    expiry = remaining <= TimeSpan.Zero ? "Expired - removing" :
                        $"{(int)remaining.TotalHours}h {remaining.Minutes:00}m • {expiresUtc.ToLocalTime():MMM d HH:mm}";
                }
            }
            auctions.Add(new AuctionRow(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetInt32(3),
                "Fixed price", FormatCopper(buyoutCopper), buyoutCopper, expiry, reader.GetString(5)));
        }
        return auctions;
    }

    private Dictionary<Button, bool> CaptureAndDisableButtonsForSnapshot()
    {
        var states = DescendantControls(this)
            .OfType<Button>()
            .ToDictionary(button => button, button => button.Enabled);
        foreach (Button button in states.Keys)
            button.Enabled = false;
        return states;
    }

    private static void RestoreButtonsAfterSnapshot(IReadOnlyDictionary<Button, bool> states)
    {
        foreach ((Button button, bool enabled) in states)
        {
            if (!button.IsDisposed)
                button.Enabled = enabled;
        }
    }

    private static IEnumerable<Control> DescendantControls(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (Control descendant in DescendantControls(child))
                yield return descendant;
        }
    }

    private void UpdateXpRateControls(DashboardSnapshot snapshot)
    {
        _loadingXpRates = true;
        try
        {
            SelectXpRate(_playerXpRate, snapshot.PlayerXpRate);
            SelectXpRate(_botXpRate, snapshot.BotXpRate);
            bool editable = snapshot.ServerState == "Stopped" && !_savingXpRates;
            _playerXpRate.Enabled = editable;
            _botXpRate.Enabled = editable;
            _makeMeGm.Checked = snapshot.MakeMeGm;
            _makeMeGm.Enabled = editable;
            _rvrAnnouncements.Checked = snapshot.RvrAnnouncements;
            _rvrAnnouncements.Enabled = editable;
            _pveAnnouncements.Checked = snapshot.PveAnnouncements;
            _pveAnnouncements.Enabled = editable;
            if (_savingXpRates)
            {
                _xpSettingsStatus.ForeColor = DaocTheme.Success;
                return;
            }
            _xpSettingsStatus.Text = editable
                ? "Server stopped — changes are saved for the next startup."
                : snapshot.ServerState == NotConfigured
                    ? "No world in this folder: these options unlock once a Divided Realms release is unpacked here."
                    : "OPTIONS LOCKED — stop the server before changing these settings.";
            _xpSettingsStatus.ForeColor = editable ? DaocTheme.Success : DaocTheme.Muted;
        }
        finally
        {
            _loadingXpRates = false;
        }
    }

    private static void SelectXpRate(ComboBox selector, double rate)
    {
        XpRateOption? match = selector.Items.Cast<XpRateOption>()
            .FirstOrDefault(option => Math.Abs(option.Multiplier - rate) < 0.001);
        if (match == null)
        {
            match = new XpRateOption(rate, $"{rate:0.###}×  Custom");
            selector.Items.Add(match);
        }
        selector.SelectedItem = match;
    }

    private async Task SaveXpRateAsync(string key, ComboBox selector)
    {
        if (_loadingXpRates || _savingXpRates || selector.SelectedItem is not XpRateOption option)
            return;
        if (IsServerRunning() || FindExactServerProcess() is not null)
        {
            MessageBox.Show(this, "Experience rates can only be changed while the server is fully stopped.",
                "Server is running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await RefreshDashboardAsync();
            return;
        }

        _savingXpRates = true;
        ShowXpRateApplying(option.Label, key == "xp_rate");
        try
        {
            await Task.Run(() => PersistXpRate(key, option.Multiplier));
            _xpSettingsStatus.Text = $"APPLIED {option.Label}. It will be used on the next server startup.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Unable to save XP rate", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _savingXpRates = false;
            await RefreshDashboardAsync();
        }
    }

    private async Task SaveAnnouncementSettingAsync()
    {
        if (_loadingXpRates || _savingXpRates) return;
        bool rvr = _rvrAnnouncements.Checked;
        bool pve = _pveAnnouncements.Checked;
        if (IsServerRunning() || FindExactServerProcess() is not null)
        {
            MessageBox.Show(this, "Stop the server before changing announcements.", "Server is running");
            await RefreshDashboardAsync();
            return;
        }
        _savingXpRates = true;
        _rvrAnnouncements.Enabled = _pveAnnouncements.Enabled = _makeMeGm.Enabled = _playerXpRate.Enabled = _botXpRate.Enabled = _startButton.Enabled = false;
        _xpSettingsStatus.Text = "APPLYING ANNOUNCEMENT SETTINGS…";
        _xpSettingsStatus.ForeColor = DaocTheme.Success;
        try { await Task.Run(() => PersistAnnouncementSettings(rvr, pve)); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Unable to save announcement setting"); }
        finally { _savingXpRates = false; await RefreshDashboardAsync(); }
    }

    // Two switches (owner 2026-10-07): RvR and battleground, and PvE realm events, both default on. The single
    // game_wide_announcements switch they replace is removed.
    private void PersistAnnouncementSettings(bool rvr, bool pve)
    {
        if (IsServerRunning() || FindExactServerProcess() is not null)
            throw new InvalidOperationException("The server must be fully stopped.");
        if (!File.Exists(_database))
            throw new InvalidOperationException("The prepared world database is missing.");
        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO ServerProperty (Category, `Key`, Description, DefaultValue, Value, LastTimeRowUpdated, ServerProperty_ID)
            VALUES ('autonomous', @key, @description, 'True', @value, @updated, '')
            ON CONFLICT(`Key`) DO UPDATE SET
                Value=excluded.Value,
                LastTimeRowUpdated=excluded.LastTimeRowUpdated
            """;
        var key = command.Parameters.AddWithValue("@key", "");
        var description = command.Parameters.AddWithValue("@description", "");
        var value = command.Parameters.AddWithValue("@value", "");
        command.Parameters.AddWithValue("@updated", DateTime.UtcNow.ToString("O"));
        foreach (var (name, text, on) in new[]
        {
            ("rvr_battleground_announcements", "RvR and battleground announcements (keeps, relics, sieges), set in the Divided Realms launcher.", rvr),
            ("pve_realm_event_announcements", "PvE realm event announcements (raids forming, raid final bosses), set in the Divided Realms launcher.", pve),
        })
        {
            key.Value = name;
            description.Value = text;
            value.Value = on ? "True" : "False";
            command.ExecuteNonQuery();
        }
        using var retire = connection.CreateCommand();
        retire.Transaction = transaction;
        retire.CommandText = "DELETE FROM ServerProperty WHERE `Key`='game_wide_announcements'";
        retire.ExecuteNonQuery();
        transaction.Commit();
    }

    private async Task SaveGmSettingAsync()
    {
        if (_loadingXpRates || _savingXpRates) return;
        bool enabled = _makeMeGm.Checked;
        if (IsServerRunning() || FindExactServerProcess() is not null)
        {
            MessageBox.Show(this, "Stop the server before changing GM access.", "Server is running");
            await RefreshDashboardAsync();
            return;
        }
        _savingXpRates = true;
        _makeMeGm.Enabled = _playerXpRate.Enabled = _botXpRate.Enabled = _startButton.Enabled = false;
        _xpSettingsStatus.Text = "APPLYING GM SETTING…";
        _xpSettingsStatus.ForeColor = DaocTheme.Success;
        try { await Task.Run(() => PersistGmSetting(enabled)); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Unable to save GM setting"); }
        finally { _savingXpRates = false; await RefreshDashboardAsync(); }
    }

    // The server checks for this file every few seconds (BotDiagnostics.cs), so no restart is needed.
    private string BotDiagnosticsFlagPath => Path.Combine(_serverDirectory, "bot-diagnostics.on");

    private void SaveBotDiagnosticsSetting()
    {
        try
        {
            if (_botDiagnostics.Checked)
                File.WriteAllText(BotDiagnosticsFlagPath, "Bot AI diagnostics on. Delete this file, or untick the launcher option, to turn them off." + Environment.NewLine);
            else if (File.Exists(BotDiagnosticsFlagPath))
                File.Delete(BotDiagnosticsFlagPath);
            _xpSettingsStatus.ForeColor = DaocTheme.Success;
            _xpSettingsStatus.Text = _botDiagnostics.Checked ? "BOT AI DIAGNOSTICS ON" : "BOT AI DIAGNOSTICS OFF";
            // Developer PC only: the night sampler follows the box (it starts with the server when ticked before).
            bool serverUp = _serverProcess is { HasExited: false } || FindExactServerProcess() is not null;
            if (_botDiagnostics.Checked && serverUp && NightSampler.Run("start", _root, _logsDirectory))
                _xpSettingsStatus.Text = "BOT AI DIAGNOSTICS ON + RUN RECORDING";
            else if (!_botDiagnostics.Checked && NightSampler.Run("stop", _root, _logsDirectory))
                _xpSettingsStatus.Text = "BOT AI DIAGNOSTICS OFF, RUN RECORDING STOPPED";
        }
        catch (Exception ex)
        {
            _xpSettingsStatus.ForeColor = DaocTheme.Danger;
            _xpSettingsStatus.Text = $"Bot AI diagnostics could not be changed: {ex.Message}";
        }
    }

    private void PersistGmSetting(bool enabled)
    {
        if (IsServerRunning() || FindExactServerProcess() is not null)
            throw new InvalidOperationException("The server must be fully stopped.");
        string account = ReadCredentials().Account;
        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
        connection.Open();
        PersistGmSetting(connection, account, enabled);
    }

    // "Make Me a GM" belongs to the account in use, whichever one that is (Accounts): with the server stopped, give it
    // GM now. Called at every server start, so an account the server made on its first login gets GM from the next start.
    private void ApplyGmToAccountInUse()
    {
        try
        {
            if (!File.Exists(_database) || IsServerRunning() || FindExactServerProcess() is not null)
                return;
            using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
            connection.Open();
            ApplyGmToAccount(connection, ReadCredentials().Account);
        }
        catch (Exception ex) { Debug.WriteLine("GM for the account in use: " + ex.Message); }
    }

    internal static int ApplyGmToAccount(SQLiteConnection connection, string account)
    {
        if (!TableExists(connection, "offline_local_options") || !TableExists(connection, "Account"))
            return 0;
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Account SET PrivLevel=2 WHERE Name=@account AND PrivLevel<2 AND EXISTS " +
                              "(SELECT 1 FROM offline_local_options WHERE Key='MakeMeGM' AND lower(Value)='true')";
        command.Parameters.AddWithValue("@account", account);
        return command.ExecuteNonQuery();
    }

    private void ShowAccounts()
    {
        using var form = new AccountsForm(_root);
        form.Switched += _ =>
        {
            ApplyGmToAccountInUse();
            ShowAccountInSidebar();
        };
        form.ShowDialog(this);
        ShowAccountInSidebar();
    }

    private void ShowAccountInSidebar()
    {
        if (_accountsEntry is null) return;
        // The entry always reads "Accounts" first: two players took "Account: <name>" for a missing button (DR-455).
        try
        {
            string account = ReadCredentials().Account;
            if (account.Length > 14) account = account[..13] + "…";
            _accountsEntry.Text = string.IsNullOrWhiteSpace(account) ? "Accounts" : $"Accounts ({account})";
        }
        catch (Exception) { _accountsEntry.Text = "Accounts"; }
    }

    private static void PersistGmSetting(SQLiteConnection connection, string account, bool enabled)
    {
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "CREATE TABLE IF NOT EXISTS offline_local_options (Key TEXT PRIMARY KEY,Value TEXT NOT NULL)";
        command.ExecuteNonQuery();
        command.CommandText = "INSERT INTO offline_local_options VALUES ('MakeMeGM',@value) ON CONFLICT(Key) DO UPDATE SET Value=excluded.Value";
        command.Parameters.AddWithValue("@value", enabled ? "true" : "false");
        command.ExecuteNonQuery();
        command.CommandText = "UPDATE Account SET PrivLevel=@privilege WHERE Name=@account";
        command.Parameters.AddWithValue("@privilege", enabled ? 2 : 1);
        command.Parameters.AddWithValue("@account", account);
        if (command.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Your local account must exist before changing GM access. Enter the game once, then stop the server and retry.");
        transaction.Commit();
    }

    private void ShowXpRateApplying(string label, bool playerRate)
    {
        _playerXpRate.Enabled = false;
        _botXpRate.Enabled = false;
        _makeMeGm.Enabled = false;
        _startButton.Enabled = false;
        _xpSettingsStatus.ForeColor = DaocTheme.Success;
        _xpSettingsStatus.Text = $"APPLYING {label} TO {(playerRate ? "YOUR PLAYER XP" : "AUTONOMOUS BOT XP")}…";
    }

    private void PersistXpRate(string key, double multiplier)
    {
        if (key is not ("xp_rate" or "bot_xp_rate") || multiplier is not (1 or 2 or 3 or 5 or 10))
            throw new InvalidOperationException("Unsupported experience-rate selection.");
        if (IsServerRunning() || FindExactServerProcess() is not null)
            throw new InvalidOperationException("The server started before the rate could be saved. Stop it and try again.");
        if (!File.Exists(_database))
            throw new InvalidOperationException("The prepared world database is missing.");

        string stored = multiplier.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        string description = key == "xp_rate"
            ? "Real player character experience rate selected in the Divided Realms launcher."
            : "Autonomous player-bot experience rate selected in the Divided Realms launcher.";
        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO ServerProperty (Category, `Key`, Description, DefaultValue, Value, LastTimeRowUpdated, ServerProperty_ID)
            VALUES ('rates', @key, @description, '1', @value, @updated, '')
            ON CONFLICT(`Key`) DO UPDATE SET
                Value=excluded.Value,
                LastTimeRowUpdated=excluded.LastTimeRowUpdated
            """;
        command.Parameters.AddWithValue("@key", key);
        command.Parameters.AddWithValue("@description", description);
        command.Parameters.AddWithValue("@value", stored);
        command.Parameters.AddWithValue("@updated", DateTime.UtcNow.ToString("O"));
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    private LiveBotSnapshot? RequestLiveBotSnapshot()
    {
        string requestId = Guid.NewGuid().ToString("N");
        string requestPath = Path.Combine(_serverDirectory, "bot-world.request");
        string temporaryPath = requestPath + $".{Environment.ProcessId}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, requestId);
            File.Move(temporaryPath, requestPath, true);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
            catch (IOException)
            {
                // One fixed PID-scoped temporary name is overwritten on the
                // next refresh, so an interrupted cleanup cannot accumulate.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        DateTime deadline = DateTime.UtcNow.AddMilliseconds(LiveBotSnapshotWaitMilliseconds);
        do
        {
            LiveBotSnapshot? snapshot = TryReadLiveBotSnapshot();
            if (snapshot?.RequestId == requestId && IsLiveBotSnapshotFresh(snapshot, DateTime.UtcNow))
                return snapshot;
            Thread.Sleep(50);
        }
        while (DateTime.UtcNow < deadline);
        return null;
    }

    private LiveBotSnapshot? TryReadLiveBotSnapshot()
    {
        string path = Path.Combine(_serverDirectory, "bot-world.json");
        if (!File.Exists(path))
            return null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<LiveBotSnapshot>(stream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (IOException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool IsLiveBotSnapshotFresh(LiveBotSnapshot? snapshot, DateTime nowUtc)
    {
        if (snapshot?.Running != true || snapshot.Bots == null)
            return false;
        TimeSpan age = nowUtc - snapshot.UpdatedUtc.ToUniversalTime();
        return age >= TimeSpan.FromSeconds(-5) &&
               age <= TimeSpan.FromMilliseconds(LiveBotSnapshotMaxAgeMilliseconds);
    }

    private DashboardSnapshot ReadSnapshot()
    {
        if (!File.Exists(_database)) return new DashboardSnapshot(NotConfigured, [], [], 0, 0, null, 1, 1);
        var bots = new List<BotRow>();
        var running = IsServerRunning();
        using var serverProcess = FindExactServerProcess();
        var serverProcessPresent = serverProcess is not null;
        LiveBotSnapshot? liveSnapshot = running ? RequestLiveBotSnapshot() : null;
        bool liveSnapshotIsAuthoritative = IsLiveBotSnapshotFresh(liveSnapshot, DateTime.UtcNow);
        Dictionary<long, LiveBotStatus> liveBots = liveSnapshotIsAuthoritative
            ? liveSnapshot!.Bots.ToDictionary(bot => bot.BotId)
            : [];
        var active = 0;
        var memoryMb = serverProcessPresent ? serverProcess!.WorkingSet64 / 1024d / 1024d : 0d;
        BotAiDelayReport? botAiDelay = running
            ? BotAiDelayReport.Read(Path.Combine(_serverDirectory, BotAiDelayReport.FileName), DateTime.UtcNow)
            : null;

        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Read Only=True;Pooling=False;Default Timeout=5");
        connection.Open();
        double playerXpRate = ReadServerRate(connection, "xp_rate", 1);
        double botXpRate = ReadServerRate(connection, "bot_xp_rate", 1);
        using (var command = connection.CreateCommand())
        {
            bool hasObjectiveColumns = ColumnExists(connection, "offline_world_bots", "ObjectiveKind") &&
                                       ColumnExists(connection, "offline_world_bots", "ObjectiveAssignmentId") &&
                                       ColumnExists(connection, "offline_world_bots", "ObjectiveAssignedUtc") &&
                                       ColumnExists(connection, "offline_world_bots", "ObjectivePhase");
            string objectiveColumns = hasObjectiveColumns
                ? "ObjectiveKind, ObjectiveAssignmentId, ObjectiveAssignedUtc, ObjectivePhase"
                : "'' AS ObjectiveKind, '' AS ObjectiveAssignmentId, '' AS ObjectiveAssignedUtc, '' AS ObjectivePhase";
            objectiveColumns += ColumnExists(connection, "offline_world_bots", "ObjectiveExpiresUtc")
                ? ", COALESCE(ObjectiveExpiresUtc, '')" : ", '' AS ObjectiveExpiresUtc";
            command.CommandText = $"SELECT BotId, Name, Realm, RaceName, Gender, ClassName, Level, COALESCE(ZoneName, '—'), Activity, CurrentGoal, TargetName, TravelDestination, ObjectiveProgress, IsOnline, IsRetired, COALESCE(ItineraryJson, ''), {objectiveColumns} FROM offline_world_bots ORDER BY Realm, Level DESC, Name";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                long botId = reader.GetInt64(0);
                bool hasLiveStatus = liveBots.TryGetValue(botId, out LiveBotStatus? live);
                bool isOnline = running && (liveSnapshotIsAuthoritative ? hasLiveStatus : reader.GetBoolean(13));
                bool deletionQueued = reader.GetBoolean(14);
                int level = hasLiveStatus ? live!.Level : reader.GetInt32(6);
                string zoneName = hasLiveStatus ? live!.ZoneName : reader.GetString(7);
                string rawActivity = hasLiveStatus ? live!.Activity : reader.GetString(8);
                string currentGoal = hasLiveStatus ? live!.CurrentGoal : reader.GetString(9);
                string targetName = hasLiveStatus ? live!.TargetName : reader.GetString(10);
                string destination = hasLiveStatus ? live!.TravelDestination : reader.GetString(11);
                string progress = hasLiveStatus ? live!.ObjectiveProgress : reader.GetString(12);
                string itinerary = hasLiveStatus ? live!.ItineraryJson : reader.GetString(15);
                string objectiveKind = hasLiveStatus ? live!.ObjectiveKind : reader.GetString(16);
                string assignmentId = hasLiveStatus ? live!.ObjectiveAssignmentId : reader.GetString(17);
                string assignedUtc = hasLiveStatus ? live!.ObjectiveAssignedUtc : reader.GetString(18);
                string objectivePhase = hasLiveStatus ? live!.ObjectivePhase : reader.GetString(19);
                string objectiveExpiresUtc = hasLiveStatus ? live!.ObjectiveExpiresUtc : reader.GetString(20);
                string activity = deletionQueued
                    ? running || serverProcessPresent
                        ? "Deletion requested — waiting for safe server removal"
                        : "Deletion pending — Delete is available while the server is stopped"
                    : FormatBotActivity(rawActivity, currentGoal, targetName, destination, progress, isOnline);
                GroupMetadata? group = isOnline ? ParseGroupMetadata(itinerary) : null;
                bots.Add(new BotRow(botId, reader.GetString(1), RealmName(reader.GetInt32(2)), reader.GetString(3), GenderName(reader.GetInt32(4)), reader.GetString(5), level, zoneName, activity, isOnline, true, deletionQueued,
                    group?.GroupId ?? string.Empty, group?.Phase ?? string.Empty, group?.SharedGoal ?? string.Empty, group?.Status ?? string.Empty,
                    objectiveKind, assignmentId, assignedUtc, objectivePhase)
                {
                    ObjectiveExpiresUtc = objectiveExpiresUtc,
                    HasGroupTaskClock = group?.HasTaskClock == true,
                    TaskTimerPaused = group?.TaskTimerPaused == true,
                    TaskRemainingMilliseconds = group?.TaskRemainingMilliseconds ?? 0,
                    GroupTaskExpiresUtc = group?.TaskExpiresUtc ?? string.Empty,
                    MeetUpDeadlineUtc = group?.MeetUpDeadlineUtc ?? string.Empty,
                    GroupLeaderName = group?.LeaderName ?? string.Empty,
                    GroupRendezvousName = group?.RendezvousName ?? string.Empty,
                    GroupPullerName = group?.PullerName ?? string.Empty
                    ,GroupRole = group?.MemberRole ?? string.Empty
                });
            }
        }
        if (TableExists(connection, "bot_profiles"))
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Name, ClassId, Level, IsActive FROM bot_profiles ORDER BY Name";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var classId = reader.GetInt32(1);
                var classInfo = ClassInfo(classId);
                bots.Add(new BotRow(null, reader.GetString(0), classInfo.Realm, "—", "—", classInfo.Name, reader.GetInt32(2), "With owner", "Companion", running && reader.GetBoolean(3), false, false, string.Empty, string.Empty, string.Empty, string.Empty,
                    string.Empty, string.Empty, string.Empty, string.Empty));
            }
        }

        active = bots.Count(bot => bot.IsOnline);
        List<GroupRow> groups = bots
            .Where(bot => bot.IsOnline && !bot.DeletionQueued && bot.GroupId.Length > 0)
            .GroupBy(bot => bot.GroupId, StringComparer.Ordinal)
            .Select(group =>
            {
                List<BotRow> members = group.ToList();
                // Status writes are deliberately asynchronous. During the tiny
                // boundary after a leader leaves, prefer a row whose published
                // leader is actually present. Never advertise an absent bot as
                // the active leader while the server elects and republishes.
                BotRow first = members.First();
                BotRow? coherent = members.FirstOrDefault(member => members.Any(candidate =>
                    candidate.Name.Equals(member.GroupLeaderName, StringComparison.OrdinalIgnoreCase)));
                BotRow source = coherent ?? first;
                string leader = coherent != null ? source.GroupLeaderName : "Re-electing…";
                return new GroupRow(group.Key, source.Realm, source.GroupPhase, source.GroupGoal, source.GroupStatus,
                    leader, source.GroupRendezvousName, source.GroupPullerName, members);
            })
            // The server dissolves these immediately; avoid flashing stale
            // one-member metadata during the asynchronous snapshot boundary.
            .Where(group => group.Members.Count >= 2)
            .ToList();
        var serverState = running ? "Running" : serverProcessPresent ? "Starting" : "Stopped";
        bool makeMeGm = false;
        if (TableExists(connection, "offline_local_options"))
        {
            using var gm = connection.CreateCommand();
            gm.CommandText = "SELECT Value FROM offline_local_options WHERE Key='MakeMeGM'";
            makeMeGm = string.Equals(gm.ExecuteScalar()?.ToString(), "true", StringComparison.OrdinalIgnoreCase);
        }
        bool rvrAnnouncements = ReadSwitch(connection, "rvr_battleground_announcements");
        bool pveAnnouncements = ReadSwitch(connection, "pve_realm_event_announcements");
        return new DashboardSnapshot(serverState, bots, groups, active, memoryMb, botAiDelay, playerXpRate, botXpRate, makeMeGm, ReadRvrWorld(),
            rvrAnnouncements, pveAnnouncements);
    }

    // Anything but an explicit "false" (including a missing row) reads as on.
    private static bool ReadSwitch(SQLiteConnection connection, string key)
    {
        if (!TableExists(connection, "ServerProperty"))
            return true;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM ServerProperty WHERE `Key`=@key LIMIT 1";
        command.Parameters.AddWithValue("@key", key);
        return !string.Equals(command.ExecuteScalar()?.ToString(), "false", StringComparison.OrdinalIgnoreCase);
    }

    private static double ReadServerRate(SQLiteConnection connection, string key, double fallback)
    {
        if (!TableExists(connection, "ServerProperty"))
            return fallback;
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Value FROM ServerProperty WHERE `Key`=@key LIMIT 1";
        command.Parameters.AddWithValue("@key", key);
        object? value = command.ExecuteScalar();
        return value != null && double.TryParse(Convert.ToString(value), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double parsed) && parsed > 0
            ? parsed
            : fallback;
    }

    private static GroupMetadata? ParseGroupMetadata(string raw)
    {
        const string prefix = "offline-group-v1:";
        if (string.IsNullOrWhiteSpace(raw) || !raw.StartsWith(prefix, StringComparison.Ordinal))
            return null;
        try
        {
            GroupMetadata? metadata = JsonSerializer.Deserialize<GroupMetadata>(raw[prefix.Length..]);
            return string.IsNullOrWhiteSpace(metadata?.GroupId) ? null : metadata;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static void ApplyRvrStatusStyle(DataGridViewCellStyle style, string? status)
    {
        string state = status?.Trim() ?? string.Empty;
        Color color = state.Contains("rally", StringComparison.OrdinalIgnoreCase) ? DaocTheme.GoldLight
            : state.StartsWith("SIEGE", StringComparison.OrdinalIgnoreCase) || state.StartsWith("DROPPED", StringComparison.OrdinalIgnoreCase) || state.StartsWith("RAID", StringComparison.OrdinalIgnoreCase)
                ? DaocTheme.Danger
            : state.StartsWith("ESCORT", StringComparison.OrdinalIgnoreCase) || state.StartsWith("INTERCEPT", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(196, 160, 240)
            : DaocTheme.Text;
        style.ForeColor = color;
        // Selection must not replace the status color with the generic gold.
        style.SelectionForeColor = color;
        style.SelectionBackColor = Color.FromArgb(55, 49, 42);
    }

    private void RenderActiveRvr()
    {
        string realm = _rvrRealm.SelectedItem?.ToString() ?? "All realms";
        string search = _rvrSearch.Text.Trim();
        List<BotRow> activeRvr = _bots
            .Where(bot => bot.IsOnline && !bot.DeletionQueued && bot.ObjectiveKind.Equals("RvR", StringComparison.OrdinalIgnoreCase))
            .Where(bot => (realm == "All realms" || bot.Realm == realm) &&
                (search.Length == 0 || $"{bot.Name} {bot.ClassName} {bot.ZoneName} {bot.Activity}".Contains(search, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(bot => bot.Realm, StringComparer.OrdinalIgnoreCase)
            .ThenBy(bot => bot.GroupId.Length == 0 ? "~" : bot.GroupId, StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(bot => bot.Level)
            .ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        object Key(BotRow bot) => _rvrSortProperty switch
        {
            "Level" => bot.Level,
            "TaskRemaining" => bot.RemainingMilliseconds ?? long.MaxValue,
            _ => typeof(BotRow).GetProperty(_rvrSortProperty)?.GetValue(bot)?.ToString() ?? bot.Name
        };
        activeRvr = (_rvrSortAscending ? activeRvr.OrderBy(Key) : activeRvr.OrderByDescending(Key)).ThenBy(bot => bot.Name).ToList();
        _rvrSource.DataSource = activeRvr;
        _rvrSource.ResetBindings(false);
        foreach (DataGridViewColumn column in _rvrGrid.Columns)
            column.HeaderCell.SortGlyphDirection = column.DataPropertyName == _rvrSortProperty
                ? _rvrSortAscending ? SortOrder.Ascending : SortOrder.Descending : SortOrder.None;
        RenderRealmEvents();
        _rvrUpdated.Text = _rvrWorld == null ? "REALM EVENTS — awaiting the server's first snapshot"
            : $"REALM EVENTS  ·  {(_rvrServerRunning ? DateTime.UtcNow - _rvrWorld.UpdatedUtc > TimeSpan.FromMinutes(6) ? "Old snapshot" : "Snapshot" : "Server stopped — last known state")} {_rvrWorld.UpdatedUtc.ToLocalTime():g}  ·  Red: battle/drop  ·  Purple: relic carrier  ·  Gold: rally";
    }

    private RvrWorldSnapshot? ReadRvrWorld()
    {
        try
        {
            string path = Path.Combine(_serverDirectory, "rvr-world.json");
            if (!File.Exists(path) || new FileInfo(path).Length > 4_000_000) return null;
            var snapshot = System.Text.Json.JsonSerializer.Deserialize<RvrWorldSnapshot>(File.ReadAllText(path));
            _keepRelicResetUtc ??= KeepRelicReset.ReadResetUtc(_database);
            return snapshot?.UpdatedUtc.ToUniversalTime() < _keepRelicResetUtc.Value ? null : snapshot;
        }
        catch (SQLiteException) { return null; }
        catch (IOException) { return null; }
        catch (System.Text.Json.JsonException) { return null; }
    }

    private void ApplyFilter()
    {
        var realm = _realmFilter.SelectedItem?.ToString() ?? "All realms";
        var search = _search.Text.Trim();
        IEnumerable<BotRow> filtered = _bots.Where(bot =>
            (!_onlineOnly.Checked || bot.IsOnline) &&
            (realm == "All realms" || bot.Realm == realm) &&
            (search.Length == 0 || $"{bot.Name} {bot.Realm} {bot.RaceName} {bot.Gender} {bot.ClassName} {bot.ZoneName} {bot.Activity}".Contains(search, StringComparison.OrdinalIgnoreCase)));
        _botSource.DataSource = SortBots(filtered).ToList();
        _botSource.ResetBindings(false);
        UpdateBotSortGlyph();
    }

    private void SortBotsByColumn(int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= _grid.Columns.Count)
            return;

        string property = _grid.Columns[columnIndex].DataPropertyName;
        if (string.IsNullOrWhiteSpace(property))
            return;

        if (_botSortProperty.Equals(property, StringComparison.Ordinal))
            _botSortAscending = !_botSortAscending;
        else
        {
            _botSortProperty = property;
            _botSortAscending = true;
        }

        ApplyFilter();
    }

    private IEnumerable<BotRow> SortBots(IEnumerable<BotRow> bots)
    {
        static IOrderedEnumerable<BotRow> TextAscending(IEnumerable<BotRow> rows, Func<BotRow, string> selector) =>
            rows.OrderBy(selector, StringComparer.OrdinalIgnoreCase).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase);
        static IOrderedEnumerable<BotRow> TextDescending(IEnumerable<BotRow> rows, Func<BotRow, string> selector) =>
            rows.OrderByDescending(selector, StringComparer.OrdinalIgnoreCase).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase);

        return (_botSortProperty, _botSortAscending) switch
        {
            ("TaskRemaining", true) => bots.OrderBy(bot => bot.RemainingMilliseconds ?? long.MaxValue).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase),
            ("TaskRemaining", false) => bots.OrderByDescending(bot => bot.RemainingMilliseconds ?? -1).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase),
            ("Level", true) => bots.OrderBy(bot => bot.Level).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase),
            ("Level", false) => bots.OrderByDescending(bot => bot.Level).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase),
            ("BotId", true) => bots.OrderBy(bot => bot.BotId).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase),
            ("BotId", false) => bots.OrderByDescending(bot => bot.BotId).ThenBy(bot => bot.Name, StringComparer.OrdinalIgnoreCase),
            ("State", true) => TextAscending(bots, bot => bot.State),
            ("State", false) => TextDescending(bots, bot => bot.State),
            ("Realm", true) => TextAscending(bots, bot => bot.Realm),
            ("Realm", false) => TextDescending(bots, bot => bot.Realm),
            ("RaceName", true) => TextAscending(bots, bot => bot.RaceName),
            ("RaceName", false) => TextDescending(bots, bot => bot.RaceName),
            ("Gender", true) => TextAscending(bots, bot => bot.Gender),
            ("Gender", false) => TextDescending(bots, bot => bot.Gender),
            ("ClassName", true) => TextAscending(bots, bot => bot.ClassName),
            ("ClassName", false) => TextDescending(bots, bot => bot.ClassName),
            ("ZoneName", true) => TextAscending(bots, bot => bot.ZoneName),
            ("ZoneName", false) => TextDescending(bots, bot => bot.ZoneName),
            ("Activity", true) => TextAscending(bots, bot => bot.Activity),
            ("Activity", false) => TextDescending(bots, bot => bot.Activity),
            (_, true) => TextAscending(bots, bot => bot.Name),
            _ => TextDescending(bots, bot => bot.Name),
        };
    }

    private void UpdateBotSortGlyph()
    {
        foreach (DataGridViewColumn column in _grid.Columns)
        {
            column.HeaderCell.SortGlyphDirection = column.DataPropertyName.Equals(_botSortProperty, StringComparison.Ordinal)
                ? _botSortAscending ? SortOrder.Ascending : SortOrder.Descending
                : SortOrder.None;
        }
    }

    private void ApplyAuctionFilter()
    {
        var search = _auctionSearch.Text.Trim();
        string realm = _auctionRealmTabs.SelectedTab?.Text ?? "Albion";
        IEnumerable<AuctionRow> filtered = _auctions.Where(row => row.State.Equals(realm, StringComparison.OrdinalIgnoreCase) &&
            (search.Length == 0 || $"{row.ItemName} {row.Seller} {row.State}".Contains(search, StringComparison.OrdinalIgnoreCase)));
        _auctionSource.DataSource = SortAuctions(filtered).ToList();
        _auctionSource.ResetBindings(false);
        UpdateAuctionSortGlyph();
    }

    private void SortAuctionsByColumn(int columnIndex)
    {
        if (columnIndex < 0 || columnIndex >= _auctionGrid.Columns.Count)
            return;

        string property = _auctionGrid.Columns[columnIndex].DataPropertyName;
        if (string.IsNullOrWhiteSpace(property))
            return;

        if (_auctionSortProperty.Equals(property, StringComparison.Ordinal))
            _auctionSortAscending = !_auctionSortAscending;
        else
        {
            _auctionSortProperty = property;
            _auctionSortAscending = true;
        }

        ApplyAuctionFilter();
    }

    private IEnumerable<AuctionRow> SortAuctions(IEnumerable<AuctionRow> rows)
    {
        static IOrderedEnumerable<AuctionRow> TextAscending(IEnumerable<AuctionRow> source, Func<AuctionRow, string> selector) =>
            source.OrderBy(selector, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase);
        static IOrderedEnumerable<AuctionRow> TextDescending(IEnumerable<AuctionRow> source, Func<AuctionRow, string> selector) =>
            source.OrderByDescending(selector, StringComparer.OrdinalIgnoreCase)
                .ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase);

        return (_auctionSortProperty, _auctionSortAscending) switch
        {
            ("ItemLevel", true) => rows.OrderBy(row => row.ItemLevel).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase),
            ("ItemLevel", false) => rows.OrderByDescending(row => row.ItemLevel).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase),
            ("Quantity", true) => rows.OrderBy(row => row.Quantity).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase),
            ("Quantity", false) => rows.OrderByDescending(row => row.Quantity).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase),
            ("Buyout", true) => rows.OrderBy(row => row.BuyoutCopper).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase),
            ("Buyout", false) => rows.OrderByDescending(row => row.BuyoutCopper).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase),
            ("Seller", true) => TextAscending(rows, row => row.Seller),
            ("Seller", false) => TextDescending(rows, row => row.Seller),
            ("CurrentBid", true) => TextAscending(rows, row => row.CurrentBid),
            ("CurrentBid", false) => TextDescending(rows, row => row.CurrentBid),
            ("Expires", true) => TextAscending(rows, row => row.Expires),
            ("Expires", false) => TextDescending(rows, row => row.Expires),
            ("State", true) => TextAscending(rows, row => row.State),
            ("State", false) => TextDescending(rows, row => row.State),
            (_, true) => TextAscending(rows, row => row.ItemName),
            _ => TextDescending(rows, row => row.ItemName),
        };
    }

    private void UpdateAuctionSortGlyph()
    {
        foreach (DataGridViewColumn column in _auctionGrid.Columns)
        {
            column.HeaderCell.SortGlyphDirection = column.DataPropertyName.Equals(_auctionSortProperty, StringComparison.Ordinal)
                ? _auctionSortAscending ? SortOrder.Ascending : SortOrder.Descending
                : SortOrder.None;
        }
    }

    // "VERSION 0.35b" with the custom Sluaghbinder class (the default), "VERSION 0.35" in the
    // edition without it, so the label always names the edition that is installed.
    internal static string VersionLabel(bool customClass) =>
        customClass ? $"VERSION {DisplayVersion}b" : $"VERSION {DisplayVersion}";

    private static bool InstalledEditionHasCustomClass(string database)
    {
        if (!File.Exists(database))
            return true;
        try
        {
            using var connection = new SQLiteConnection($"Data Source={database};Version=3;Read Only=True;Pooling=False;Default Timeout=5");
            connection.Open();
            using var transaction = connection.BeginTransaction();
            return SluaghbinderEnabled(connection, transaction);
        }
        catch (SQLiteException)
        {
            return true;
        }
    }

    // Mirrors the server's classes/enable_sluaghbinder property; a missing row means enabled (the "b" edition default).
    private static bool SluaghbinderEnabled(SQLiteConnection connection, SQLiteTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Value FROM ServerProperty WHERE `Key`='enable_sluaghbinder' LIMIT 1";
        object? value = command.ExecuteScalar();
        return value is not string text || !text.Trim().Equals("false", StringComparison.OrdinalIgnoreCase);
    }

    // The newer class switches (classes / enable_*_test, enable_stormforged, ...) that are True in this world, minus the
    // custom classes (Stormforged, Pendragon, Tuatha) unless bots / bots_use_custom_classes is True: they stay for players.
    private static HashSet<string> EnabledModernClassSwitches(SQLiteConnection connection, SQLiteTransaction transaction)
    {
        var enabled = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string key in BotCharacterGenerator.ModernClassSwitches)
        {
            if (PropertyIsTrue(connection, transaction, key))
                enabled.Add(key);
        }
        return BotCharacterGenerator.BotClassSwitches(enabled,
            PropertyIsTrue(connection, transaction, BotCharacterGenerator.BotsUseCustomClassesKey));
    }

    private static bool PropertyIsTrue(SQLiteConnection connection, SQLiteTransaction transaction, string key)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Value FROM ServerProperty WHERE `Key`=@key LIMIT 1";
        command.Parameters.AddWithValue("@key", key);
        return command.ExecuteScalar() is string text && text.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private IReadOnlyList<BotCharacterGenerator.Identity> GenerateBotCharacters(int realm, int count, int level = 1)
    {
        if (!File.Exists(_database))
            throw new InvalidOperationException("The prepared world database is missing.");
        if (count is not (1 or 10 or 100))
            throw new ArgumentOutOfRangeException(nameof(count));
        if (!BotStartLevels.Contains(level)) throw new ArgumentOutOfRangeException(nameof(level));

        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
        connection.Open();
        using (var busy = connection.CreateCommand())
        {
            busy.CommandText = "PRAGMA busy_timeout=10000; PRAGMA foreign_keys=OFF;";
            busy.ExecuteNonQuery();
        }

        using var transaction = connection.BeginTransaction();
        var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var names = connection.CreateCommand())
        {
            names.Transaction = transaction;
            names.CommandText = "SELECT Name FROM offline_world_bots UNION SELECT Name FROM DOLCharacters";
            using var reader = names.ExecuteReader();
            while (reader.Read()) reserved.Add(reader.GetString(0));
        }

        HashSet<string> modernClasses = EnabledModernClassSwitches(connection, transaction);
        // The server's own invalid-names list, so a launcher bot never gets a name a player couldn't.
        Func<string, bool> rejected = OfflineDaoc.Shared.EraBotNames.LoadRejected(Path.Combine(_serverDirectory, "config", "invalidnames.txt"));
        var identities = new List<BotCharacterGenerator.Identity>(count);
        for (int index = 0; index < count; index++)
        {
            BotCharacterGenerator.Identity identity = BotCharacterGenerator.Generate(realm, reserved, modernClasses, rejected);
            BotStartingLocation start = level > 1
                ? CapitalBotStartingLocation(identity.Realm)
                : ChooseBotStartingLocation(connection, transaction, identity.Realm, identity.RaceId, identity.ClassId);
            identities.Add(identity);
            string now = DateTime.UtcNow.ToString("O");
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO offline_world_bots
                    (Name, Realm, ClassId, ClassName, RaceId, RaceName, Gender, Level, Experience, RealmPoints,
                     ZoneName, Activity, IsOnline, IsAlive, LastUpdateUtc, MoneyCopper, InventoryRevision,
                     ZoneId, X, Y, Z, RegionId, Health, Mana, Endurance, BindRegionId, BindX, BindY, BindZ,
                     CurrentGoal, ObjectiveProgress, LastMeaningfulProgressUtc, IsRetired)
                VALUES
                    (@name, @realm, @classId, @className, @raceId, @raceName, @gender, @level, @xp, 0,
                     @zoneName, 'Queued at randomized starting location', 0, 1, @now, @money, 0,
                     @zoneId, @x, @y, @z, @region, 1, 0, 0, @region, @x, @y, @z,
                     'Awaiting staggered login queue', @placement, @now, 0)
                """;
            insert.Parameters.AddWithValue("@name", identity.Name);
            insert.Parameters.AddWithValue("@level", level);
            insert.Parameters.AddWithValue("@xp", BotStartExperience(level));
            insert.Parameters.AddWithValue("@money", BotStartMoneyCopper(level));
            insert.Parameters.AddWithValue("@realm", identity.Realm);
            insert.Parameters.AddWithValue("@classId", identity.ClassId);
            insert.Parameters.AddWithValue("@className", identity.ClassName);
            insert.Parameters.AddWithValue("@raceId", identity.RaceId);
            insert.Parameters.AddWithValue("@raceName", identity.RaceName);
            insert.Parameters.AddWithValue("@gender", identity.Gender);
            insert.Parameters.AddWithValue("@now", now);
            insert.Parameters.AddWithValue("@region", start.RegionId);
            insert.Parameters.AddWithValue("@x", start.X);
            insert.Parameters.AddWithValue("@y", start.Y);
            insert.Parameters.AddWithValue("@z", start.Z);
            insert.Parameters.AddWithValue("@zoneId", start.ZoneId);
            insert.Parameters.AddWithValue("@zoneName", level > 1 ? start.ZoneName : start.RegionId is 51 or 151 or 181
                ? "Shrouded Isles starting area"
                : "Classic starting area");
            insert.Parameters.AddWithValue("@placement",
                $"Launcher assigned a realm/race/class-valid random start in region {start.RegionId} before server startup");
            insert.ExecuteNonQuery();
            if (level == 50)
            {
                long botId = connection.LastInsertRowId;
                using var gear = connection.CreateCommand();
                gear.Transaction = transaction;
                gear.CommandText = """
                    INSERT INTO Inventory (Inventory_ID,OwnerID,ITemplate_Id,SlotPosition,Count,Condition,Durability,LastTimeRowUpdated)
                    SELECT lower(hex(randomblob(16))),@owner,l.TemplateId,l.SlotPosition,1,t.MaxCondition,t.MaxDurability,@now
                    FROM offline_level50_loadouts l JOIN ItemTemplate t ON t.Id_nb=l.TemplateId WHERE l.ClassId=@class
                    """;
                gear.Parameters.AddWithValue("@owner", $"offlinebot:{botId}");
                gear.Parameters.AddWithValue("@now", now);
                gear.Parameters.AddWithValue("@class", identity.ClassId);
                if (gear.ExecuteNonQuery() < 15) throw new InvalidOperationException("The level-50 class template is missing or incomplete. No bots were added.");
            }
        }

        UpdatePopulationTarget(connection, transaction);
        transaction.Commit();
        return identities;
    }

    /// <summary>The levels the "+ Lv." buttons create. Level 25 (2026-11-08) fills the middle levels.</summary>
    internal static readonly int[] BotStartLevels = [1, 25, 50];

    /// <summary>
    /// Experience at the start of a level (the server's XPForLevel table), so a bot made at 25 or 50 sits at that
    /// level's floor. The server trains every point on arrival for any bot created above level 1.
    /// </summary>
    internal static long BotStartExperience(int level) => level switch
    {
        1 => 0L,
        25 => 146999950L,
        50 => 169999999950L,
        _ => throw new ArgumentOutOfRangeException(nameof(level)),
    };

    /// <summary>
    /// Level 50s come with their class kit and 10 platinum. A level 25 gets no armor (gamebots earn it) but
    /// 50 gold, enough to buy merchant gear for its level in its capital.
    /// </summary>
    internal static long BotStartMoneyCopper(int level) => level switch
    {
        1 => 0L,
        25 => 500_000L,
        50 => 100_000_000L,
        _ => throw new ArgumentOutOfRangeException(nameof(level)),
    };

    private sealed record BotStartingLocation(int RegionId, int X, int Y, int Z, int ZoneId = 0, string ZoneName = "");

    // Match the server's established capital recovery anchors. Its normal
    // login validation grounds these positions on the current navmesh.
    private static BotStartingLocation CapitalBotStartingLocation(int realm) => realm switch
    {
        1 => new(10, 35990, 30298, 8000, 26, "City of Camelot"),
        2 => new(101, 32020, 28294, 8819, 120, "Jordheim"),
        3 => new(201, 33197, 31200, 8000, 209, "Tir na Nog"),
        _ => throw new ArgumentOutOfRangeException(nameof(realm)),
    };

    private static BotStartingLocation ChooseBotStartingLocation(
        SQLiteConnection connection,
        SQLiteTransaction transaction,
        int realm,
        int raceId,
        int classId)
    {
        List<BotStartingLocation> starts = ReadBotStartingLocations(connection, transaction, realm, raceId, classId, modernClassRows: false);
        // The expansion classes (modern client test world) have only their own 1.130 start rows. Classic
        // classes never reach this fallback, so their starts are unchanged.
        if (starts.Count == 0)
            starts = ReadBotStartingLocations(connection, transaction, realm, raceId, classId, modernClassRows: true);

        if (starts.Count == 0)
        {
            throw new InvalidOperationException(
                $"No authoritative starting location exists for realm {realm}, race {raceId}, class {classId}. No capital fallback was used.");
        }

        return starts[Random.Shared.Next(starts.Count)];
    }

    private static List<BotStartingLocation> ReadBotStartingLocations(
        SQLiteConnection connection,
        SQLiteTransaction transaction,
        int realm,
        int raceId,
        int classId,
        bool modernClassRows)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = modernClassRows ? MODERN_CLASS_STARTS : CLASSIC_STARTS;
        command.Parameters.AddWithValue("@realm", realm);
        command.Parameters.AddWithValue("@race", raceId);
        command.Parameters.AddWithValue("@class", classId);

        var starts = new List<BotStartingLocation>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            starts.Add(new BotStartingLocation(
                reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3)));
        }
        return starts;
    }

    private const string CLASSIC_STARTS = """
            SELECT Region, XPos, YPos, ZPos
            FROM StartupLocation
            WHERE MinVersion <= 168
              AND (RealmID=0 OR RealmID=@realm)
              AND (RaceID=0 OR RaceID=@race)
              AND (ClassID=0 OR ClassID=@class)
              AND (XPos<>0 OR YPos<>0 OR ZPos<>0)
              AND ((@realm=1 AND Region IN (1,51))
                OR (@realm=2 AND Region IN (100,151))
                OR (@realm=3 AND Region IN (200,181)))
            GROUP BY Region, XPos, YPos, ZPos
            """;

    // A class's own start rows from the modern (1.130) client, used only when it has no classic row.
    private const string MODERN_CLASS_STARTS = """
            SELECT Region, XPos, YPos, ZPos
            FROM StartupLocation
            WHERE ClassID=@class
              AND MinVersion <= 1130
              AND (RealmID=0 OR RealmID=@realm)
              AND (RaceID=0 OR RaceID=@race)
              AND (XPos<>0 OR YPos<>0 OR ZPos<>0)
              AND ((@realm=1 AND Region IN (1,51))
                OR (@realm=2 AND Region IN (100,151))
                OR (@realm=3 AND Region IN (200,181)))
            GROUP BY Region, XPos, YPos, ZPos
            """;

    private async Task DeleteSelectedBotAsync()
    {
        BotRow? bot = SelectedBot();
        bool serverRunning = IsServerRunning() || FindExactServerProcess() is not null;
        if (bot?.CanDelete != true || bot.BotId is null || bot.DeletionQueued && serverRunning)
            return;

        string warning = $"Permanently delete {bot.Name}, the level {bot.Level} {bot.RaceName} {bot.ClassName}?\n\n" +
                         "This removes the character, equipment, backpack, bank contents, coins, and Realm Exchange listings. This cannot be undone.";
        if (MessageBox.Show(this, warning, "Delete bot character forever", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        try
        {
            bool queued = QueueOrDeleteBot(bot.BotId.Value);
            await RefreshDashboardAsync();
            MessageBox.Show(this,
                queued ? $"{bot.Name} was marked for deletion. The server will boot the live bot first, then permanently remove its character data." : $"{bot.Name} and all owned character data were permanently deleted.",
                queued ? "Deletion queued" : "Character deleted", MessageBoxButtons.OK,
                queued ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Unable to delete character", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task TeleportToSelectedBotAsync()
    {
        BotRow? bot = SelectedBot();
        if (bot is not { BotId: not null, IsOnline: true, DeletionQueued: false } || !IsServerRunning())
        {
            MessageBox.Show(this, "The server and selected playerbot must both be online.", "Teleport unavailable",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            string account = ReadCredentials().Account;
            await Task.Run(() => QueueTeleportCommand(bot.BotId.Value, account));
            _footer.Text = $"Teleport requested — your logged-in character will move to {bot.Name}.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Unable to teleport", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void QueueTeleportCommand(long botId, string account)
    {
        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=5");
        connection.Open();
        InsertOrReplaceTeleportCommand(connection, botId, account, DateTime.UtcNow);
    }

    internal static void InsertOrReplaceTeleportCommand(SQLiteConnection connection, long botId, string account, DateTime requestedUtc)
    {
        if (connection == null || connection.State != System.Data.ConnectionState.Open)
            throw new InvalidOperationException("The local game database is not open.");
        if (string.IsNullOrWhiteSpace(account))
            throw new InvalidOperationException("The launcher account is not configured.");
        if (!TableExists(connection, "offline_world_bots") || !TableExists(connection, "offline_bot_commands") ||
            !ColumnExists(connection, "offline_bot_commands", "RequestedByAccount"))
            throw new InvalidOperationException("The updated server is still starting. Wait until Enter Realm is available, then try again.");

        using var transaction = connection.BeginTransaction();
        using (var target = connection.CreateCommand())
        {
            target.Transaction = transaction;
            target.CommandText = "SELECT COUNT(*) FROM offline_world_bots WHERE BotId=@id AND IsOnline=1 AND IsRetired=0";
            target.Parameters.AddWithValue("@id", botId);
            if (Convert.ToInt32(target.ExecuteScalar()) != 1)
                throw new InvalidOperationException("The selected playerbot is no longer online.");
        }

        string now = requestedUtc.ToString("O");
        int replaced;
        using (var replace = connection.CreateCommand())
        {
            replace.Transaction = transaction;
            replace.CommandText = """
                UPDATE offline_bot_commands
                SET BotId=@id, RequestedUtc=@now, State='Pending', CompletedUtc=NULL, Error=NULL
                WHERE CommandId = (
                    SELECT CommandId FROM offline_bot_commands
                    WHERE CommandType='TeleportToBot' AND RequestedByAccount=@account AND State<>'Processing'
                    ORDER BY CASE WHEN State='Pending' THEN 0 ELSE 1 END, CommandId DESC
                    LIMIT 1)
                """;
            replace.Parameters.AddWithValue("@id", botId);
            replace.Parameters.AddWithValue("@now", now);
            replace.Parameters.AddWithValue("@account", account.Trim());
            replaced = replace.ExecuteNonQuery();
        }

        if (replaced == 0)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO offline_bot_commands
                    (BotId, CommandType, RequestedUtc, State, RequestedByAccount)
                VALUES (@id, 'TeleportToBot', @now, 'Pending', @account)
                """;
            insert.Parameters.AddWithValue("@id", botId);
            insert.Parameters.AddWithValue("@now", now);
            insert.Parameters.AddWithValue("@account", account.Trim());
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private async Task DeleteAllBotsAsync()
    {
        bool serverRunning = IsServerRunning() || FindExactServerProcess() is not null;
        int count = _bots.Count(bot => bot.BotId.HasValue && (!bot.DeletionQueued || !serverRunning));
        if (count <= 0)
            return;

        string warning = $"Are you sure you want to permanently delete all {count:N0} bot characters?\n\n" +
                         "This removes every bot's character progress, equipment, backpack, bank contents, coins, and associated Realm Exchange records. " +
                         "Your player account and player characters are not affected. This cannot be undone.";
        if (MessageBox.Show(this, warning, "Delete every bot forever?", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        try
        {
            bool queued = QueueOrDeleteAllBots();
            await RefreshDashboardAsync();
            MessageBox.Show(this,
                queued
                    ? "All bot characters were marked for permanent deletion. The running server will remove each live world actor before deleting its saved data."
                    : "All bot characters and all of their owned data were permanently deleted.",
                queued ? "Delete-all queued" : "All bots deleted", MessageBoxButtons.OK,
                queued ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Unable to delete all bots", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private bool QueueOrDeleteBot(long botId)
    {
        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
        connection.Open();
        using var transaction = connection.BeginTransaction();
        bool serverRunning = IsServerRunning() || FindExactServerProcess() is not null;
        if (serverRunning)
        {
            using var retire = connection.CreateCommand();
            retire.Transaction = transaction;
            retire.CommandText = "UPDATE offline_world_bots SET IsRetired=1, Activity='Deletion requested', CurrentGoal='', LastUpdateUtc=@now WHERE BotId=@id";
            retire.Parameters.AddWithValue("@id", botId);
            retire.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
            if (retire.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("The selected character no longer exists.");

            using var queue = connection.CreateCommand();
            queue.Transaction = transaction;
            queue.CommandText = "INSERT INTO offline_bot_commands (BotId, CommandType, RequestedUtc, State) VALUES (@id, 'Delete', @now, 'Pending')";
            queue.Parameters.AddWithValue("@id", botId);
            queue.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
            queue.ExecuteNonQuery();
        }
        else
        {
            PurgeBotData(connection, transaction, botId);
        }

        UpdatePopulationTarget(connection, transaction);
        transaction.Commit();
        return serverRunning;
    }

    private bool QueueOrDeleteAllBots()
    {
        using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=10");
        connection.Open();
        using var transaction = connection.BeginTransaction();
        bool serverRunning = IsServerRunning() || FindExactServerProcess() is not null;
        string now = DateTime.UtcNow.ToString("O");
        if (serverRunning)
        {
            using (var queue = connection.CreateCommand())
            {
                queue.Transaction = transaction;
                queue.CommandText = """
                    INSERT INTO offline_bot_commands (BotId, CommandType, RequestedUtc, State)
                    SELECT b.BotId, 'Delete', @now, 'Pending'
                    FROM offline_world_bots b
                    WHERE b.IsRetired=0
                      AND NOT EXISTS (
                          SELECT 1 FROM offline_bot_commands c
                          WHERE c.BotId=b.BotId AND c.CommandType='Delete' AND c.State IN ('Pending','Processing'))
                    """;
                queue.Parameters.AddWithValue("@now", now);
                queue.ExecuteNonQuery();
            }

            using var retire = connection.CreateCommand();
            retire.Transaction = transaction;
            retire.CommandText = "UPDATE offline_world_bots SET IsRetired=1, Activity='Deletion requested', CurrentGoal='', LastUpdateUtc=@now WHERE IsRetired=0";
            retire.Parameters.AddWithValue("@now", now);
            retire.ExecuteNonQuery();
        }
        else
        {
            foreach (string sql in new[]
            {
                "DELETE FROM Inventory WHERE OwnerID LIKE 'offlinebot:%'",
                "DELETE FROM offline_auction_escrow WHERE BidderBotId IN (SELECT BotId FROM offline_world_bots)",
                "DELETE FROM offline_auction_ledger WHERE SellerBotId IN (SELECT BotId FROM offline_world_bots) OR BuyerBotId IN (SELECT BotId FROM offline_world_bots)",
                "DELETE FROM offline_auction_listings WHERE SellerBotId IN (SELECT BotId FROM offline_world_bots) OR HighBidderBotId IN (SELECT BotId FROM offline_world_bots)",
                "DELETE FROM offline_bot_commands WHERE BotId IN (SELECT BotId FROM offline_world_bots)",
                "DELETE FROM offline_world_bots",
            })
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = sql;
                command.ExecuteNonQuery();
            }
        }

        UpdatePopulationTarget(connection, transaction);
        transaction.Commit();
        return serverRunning;
    }

    // A refresh can shrink the list while the grid is still painting an old row; the next paint is right, so it needs no dialog.
    private static void IgnoreStaleRowError(object? sender, DataGridViewDataErrorEventArgs eventArgs) =>
        eventArgs.ThrowException = false;

    private static void PurgeBotData(SQLiteConnection connection, SQLiteTransaction transaction, long botId)
    {
        string owner = $"offlinebot:{botId}";
        foreach (string sql in new[]
        {
            "DELETE FROM Inventory WHERE OwnerID=@owner",
            "DELETE FROM offline_auction_escrow WHERE BidderBotId=@id",
            "DELETE FROM offline_auction_ledger WHERE SellerBotId=@id OR BuyerBotId=@id",
            "DELETE FROM offline_auction_listings WHERE SellerBotId=@id OR HighBidderBotId=@id",
            "DELETE FROM offline_bot_commands WHERE BotId=@id",
            "DELETE FROM offline_world_bots WHERE BotId=@id",
        })
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            command.Parameters.AddWithValue("@id", botId);
            command.Parameters.AddWithValue("@owner", owner);
            command.ExecuteNonQuery();
        }
    }

    private static void UpdatePopulationTarget(SQLiteConnection connection, SQLiteTransaction transaction)
    {
        int count;
        using (var countCommand = connection.CreateCommand())
        {
            countCommand.Transaction = transaction;
            countCommand.CommandText = "SELECT COUNT(*) FROM offline_world_bots WHERE IsRetired=0";
            count = Convert.ToInt32(countCommand.ExecuteScalar());
        }
        int target = count;
        using (var settings = connection.CreateCommand())
        {
            settings.Transaction = transaction;
            settings.CommandText = "UPDATE offline_population_settings SET Value=CASE Key WHEN 'PopulationEnabled' THEN @enabled WHEN 'ActiveTarget' THEN @target WHEN 'HardActiveCap' THEN '0' ELSE Value END WHERE Key IN ('PopulationEnabled','ActiveTarget','HardActiveCap')";
            settings.Parameters.AddWithValue("@enabled", count > 0 ? "true" : "false");
            settings.Parameters.AddWithValue("@target", target.ToString());
            settings.ExecuteNonQuery();
        }
        using (var serverProperties = connection.CreateCommand())
        {
            serverProperties.Transaction = transaction;
            serverProperties.CommandText = "UPDATE ServerProperty SET Value=CASE Key WHEN 'population_enabled' THEN @enabled WHEN 'active_target' THEN @target WHEN 'hard_active_cap' THEN '0' ELSE Value END WHERE Key IN ('population_enabled','active_target','hard_active_cap')";
            serverProperties.Parameters.AddWithValue("@enabled", count > 0 ? "true" : "false");
            serverProperties.Parameters.AddWithValue("@target", target.ToString());
            serverProperties.ExecuteNonQuery();
        }
    }

    private BotRow? SelectedBot() => _grid.CurrentRow?.DataBoundItem as BotRow;

    private void UpdateDeleteButton()
    {
        bool serverRunning = IsServerRunning() || FindExactServerProcess() is not null;
        if (_deleteBotButton != null)
            _deleteBotButton.Enabled = SelectedBot() is { CanDelete: true } selected &&
                                       (!selected.DeletionQueued || !serverRunning);
        if (_deleteAllBotsButton != null)
            _deleteAllBotsButton.Enabled = _deleteConfirm.Text == "DELETE" &&
                                           _bots.Any(bot => bot.BotId.HasValue && (!bot.DeletionQueued || !serverRunning));
    }

    private void SelectBot(string name)
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.DataBoundItem is BotRow bot && bot.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                row.Selected = true;
                _grid.CurrentCell = row.Cells[0];
                break;
            }
        }
    }

    private BotGoalsSettingsControl? _botGoalsSettings;
    private SocialExpansionSettingsControl? _socialExpansionSettings;
    private ServerSettingsControl? _serverSettings;

    private bool BotGoalsServerStopped()
    {
        if (_stoppingServer || _serverProcess is { HasExited: false } || IsServerRunning()) return false;
        using var process = FindExactServerProcess();
        return process is null;
    }

    private void StartServer()
    {
        // The owned process check closes the small window between Process.Start
        // and the TCP listener coming online.  Without it, a second click can
        // start another CoreServer while the first one is still loading the
        // world, and both processes then contend for the same SQLite database.
        if (_resettingKeepsRelics || _savingXpRates || _serverProcess is { HasExited: false }) return;
        using (var ownServer = FindExactServerProcess())
        {
            if (ownServer is not null || IsServerRunning())
            {
                // Without a word here a second install's server (say an older version still open) made Start look dead.
                _launchWhenReady = false;
                int port = _modernClient?.Port ?? 10300;
                MessageBox.Show(this, ownServer is not null
                        ? "This folder's server is already running. Wait a moment for the dashboard to catch up, or press Stop Server first."
                        : $"Another server is already using port {port}, so this one cannot start. Only one Divided Realms server " +
                          "can run at a time: close the other version's launcher and end any CoreServer.exe left in Task Manager, then start again.",
                    "Server already running", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _ = RefreshDashboardAsync();
                return;
            }
        }
        if (_botGoalsSettings?.HasUnsavedChanges == true)
        {
            MessageBox.Show(this, "Save or undo your edits in Bot Goals Setting before starting the server.", "Unsaved bot goals");
            return;
        }
        if (_socialExpansionSettings?.HasUnsavedChanges == true)
        {
            MessageBox.Show(this, "Save or undo your edits in Living Server before starting the server.", "Unsaved Living Server settings");
            return;
        }
        if (_serverSettings?.HasUnsavedChanges == true)
        {
            MessageBox.Show(this, "Save or undo your edits in Server rules before starting the server.", "Unsaved server rules");
            return;
        }
        try { OfflineDaoc.Configuration.BotGoalSettings.Load(Path.Combine(_serverDirectory, OfflineDaoc.Configuration.BotGoalSettings.FileName)); }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Correct Bot Goals Setting before starting:\n" + ex.Message, "Invalid bot goals");
            return;
        }
        ApplyGmToAccountInUse();
        if (!File.Exists(_serverExecutable))
        {
            MessageBox.Show(this, "The compiled server package is missing.", "Cannot start", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        string dotnetRoot = DotNetRuntimeCheck.ResolveRoot(_root);
        var missingDotNet = DotNetRuntimeCheck.Missing(DotNetRuntimeCheck.Required(_serverExecutable), dotnetRoot);
        if (missingDotNet.Count > 0)
        {
            if (MessageBox.Show(this, DotNetRuntimeCheck.Explain(missingDotNet, dotnetRoot, _root), ".NET 10 is missing",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo(DotNetRuntimeCheck.DownloadPage) { UseShellExecute = true }); }
                catch (Exception) { }
            }
            return;
        }
        if (!PrepareWorld())
            return;

        var availableGb = AvailableMemoryBytes() / 1024d / 1024d / 1024d;
        if (availableGb < 4 && MessageBox.Show(this,
                $"Only {availableGb:F1} GB of memory is currently available. Close some programs before running a large bot population. Start anyway?",
                "Low available memory", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            return;
        }

        _startButton.Enabled = false;
        try
        {
            Directory.CreateDirectory(_logsDirectory);
            _serverLog?.Dispose();
            _serverLog = new RollingServerLog(Path.Combine(_logsDirectory, "server-console.log"));
            var startInfo = new ProcessStartInfo(_serverExecutable)
            {
                WorkingDirectory = _serverDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            DotNetRuntimeCheck.Apply(startInfo, dotnetRoot);
            _serverProcess = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
            _serverProcess.OutputDataReceived += (_, args) => { if (args.Data is not null) _serverLog?.WriteLine(args.Data); };
            _serverProcess.ErrorDataReceived += (_, args) => { if (args.Data is not null) _serverLog?.WriteLine("ERROR: " + args.Data); };
            Process started = _serverProcess;
            _serverProcess.Exited += (_, _) => BeginInvoke(async () =>
            {
                _serverReadinessPoll.Stop();
                // A stop nobody asked for (a crash at start looked like START SERVER doing nothing, playtest
                // 2026-11-04): the footer says so and where the reason is.
                bool unasked = !_stoppingServer;
                int? code = null;
                try { code = started.ExitCode; } catch (InvalidOperationException) { }
                _stoppingServer = false;
                await RefreshDashboardAsync();
                if (unasked)
                    _footer.Text = $"The server stopped by itself{(code is int c ? $" (exit code {c})" : "")}. " +
                                   "The end of runtime\\logs\\server-console.log says why.";
            });
            _serverProcess.Start();
            ShowStartingState();
            _serverProcess.BeginOutputReadLine();
            _serverProcess.BeginErrorReadLine();

            // Runtime status is dashboard metadata, not a prerequisite for the
            // server.  During startup the server may briefly own SQLite schema
            // and world-load write locks, so a failed status update must never
            // crash the launcher and close CoreServer's redirected stdin.
            TryUpdateRuntimeState("Starting", _serverProcess.Id);
            BeginServerReadinessPolling();
            // Developer PC only (a DevKit beside the install): the diagnostics box also records the run.
            if (_botDiagnostics.Checked)
                NightSampler.Run("start", _root, _logsDirectory);
        }
        catch (Exception exception)
        {
            _serverReadinessPoll.Stop();
            _serverProcess?.Dispose();
            _serverProcess = null;
            _startButton.Enabled = true;
            MessageBox.Show(this, exception.Message, "Unable to start server", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _ = RefreshDashboardAsync();
        }
    }

    private void ShowStartingState()
    {
        _serverState.Text = "STARTING…";
        _serverState.ForeColor = DaocTheme.Gold;
        _startButton.Enabled = false;
        _stopButton.Enabled = false;
        _playButton.Enabled = false;
        _footer.Text = "Server is starting — Enter Realm will unlock automatically when it is ready…";
    }

    private async Task StopServerAsync()
    {
        if (_stoppingServer)
        {
            // Stop is only clickable mid-shutdown once it has turned into Force close.
            if (_forceStopOffered)
            {
                _forceStopRequested = true;
                _stopButton.Enabled = false;
            }
            return;
        }

        _serverReadinessPoll.Stop();
        Process? externalProcess = null;
        try
        {
            bool ownsRunningProcess = _serverProcess is { HasExited: false };
            if (!ownsRunningProcess)
                externalProcess = FindExactServerProcess();

            if (!ownsRunningProcess && externalProcess is not null &&
                MessageBox.Show(this, "Gracefully stopping is unavailable because this launcher did not start the process. Force-close this exact local CoreServer process?", "Stop server", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            if (!ownsRunningProcess && externalProcess is null)
            {
                _stoppingServer = false;
                TryUpdateRuntimeState("Stopped", null);
                return;
            }

            ShowStoppingState();
            TryUpdateRuntimeState("Stopping", ownsRunningProcess ? _serverProcess!.Id : externalProcess!.Id);

            if (ownsRunningProcess)
            {
                Process server = _serverProcess!;
                server.StandardInput.WriteLine("exit");
                server.StandardInput.Flush();
                // The server saves the world and every bot before it exits, which can take a while with thousands of
                // bots. Wait without a dialog, counting in the footer; after a minute Stop becomes a force-close.
                var waited = Stopwatch.StartNew();
                while (!await WaitForExitWithinAsync(server, 1_000))
                {
                    if (_forceStopRequested)
                    {
                        _footer.Text = "Force-closing the server…";
                        server.Kill(true);
                        await WaitForExitWithinAsync(server, 5_000);
                        break;
                    }
                    int seconds = (int)waited.Elapsed.TotalSeconds;
                    if (seconds >= ForceStopOfferSeconds && !_forceStopOffered)
                    {
                        _forceStopOffered = true;
                        _stopButton.Text = "FORCE CLOSE";
                        _stopButton.Enabled = true;
                    }
                    _footer.Text = _forceStopOffered
                        ? $"Server is still saving after {seconds} s. Wait, or press Force close to end it now (unsaved progress since the last autosave is lost)."
                        : $"Server is saving and shutting down… {seconds} s";
                }
            }
            else
            {
                externalProcess!.Kill(true);
                if (!await WaitForExitWithinAsync(externalProcess, 5_000))
                {
                    _footer.Text = "The server process has not exited yet; status will catch up on refresh.";
                    return;
                }
            }
            _stoppingServer = false;
            TryUpdateRuntimeState("Stopped", null);
        }
        catch (Exception exception)
        {
            _stoppingServer = false;
            MessageBox.Show(this, exception.Message, "Unable to stop server", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            externalProcess?.Dispose();
            _forceStopOffered = false;
            _forceStopRequested = false;
            _stopButton.Text = "STOP SERVER";
            await RefreshDashboardAsync();
        }
    }

    /// <summary>How long this game's CoreServer process has run, or null when there is none or it can't be read.</summary>
    private TimeSpan? ServerProcessAge()
    {
        try
        {
            using Process? server = FindExactServerProcess();
            return server == null ? null : DateTime.Now - server.StartTime;
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    private void ShowStoppingState()
    {
        _stoppingServer = true;
        _forceStopOffered = false;
        _forceStopRequested = false;
        _serverState.Text = "STOPPING…";
        _serverState.ForeColor = DaocTheme.Danger;
        _startButton.Enabled = false;
        _stopButton.Enabled = false;
        _playButton.Enabled = false;
        _footer.Text = "Server is shutting down safely…";
    }

    private static async Task<bool> WaitForExitWithinAsync(Process process, int timeoutMilliseconds)
    {
        if (process.HasExited)
            return true;
        using var timeout = new CancellationTokenSource(timeoutMilliseconds);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return process.HasExited;
        }
    }

    private void LaunchClient()
    {
        if (!IsServerRunning())
        {
            MessageBox.Show(this, "Start the local server first.", "Server stopped", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (_newClient)
        {
            LaunchNewClient();
            return;
        }
        if (_modernClient != null && !ModernClientSetupForm.EnsureSetUp(this, _modernClient, _root))
            return;
        if (!File.Exists(_clientConnector) || !File.Exists(Path.Combine(_clientDirectory, "game.dll")))
        {
            MessageBox.Show(this, "The isolated client or connection utility is missing.", "Client not ready", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var credentials = ReadCredentials();
        if (_modernClient != null)
        {
            try
            {
                _modernClient.ValidateServer(_root);
                var start = _modernClient.CreateStartInfo(credentials.Account, credentials.Password);
                DateTime launchedUtc = DateTime.UtcNow;
                Process connector = Process.Start(start)
                    ?? throw new InvalidOperationException("Windows did not start the game connector. Check the client installation and try again.");
                _ = CheckModernLaunchAsync(connector, _modernClient.ClientDirectory, launchedUtc);
                CombatNumbersOverlay.EnsureRunning(_modernClient.Port, credentials.Account, Path.Combine(_root, OverlaySettings.FileName));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Modern client not ready", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return;
        }
        EnsureBorderlessFullscreen();
        ClientSessionDiagnostics.Prepare(_logsDirectory);
        Process? client = Process.Start(new ProcessStartInfo(_clientConnector)
        {
            WorkingDirectory = _clientDirectory,
            UseShellExecute = false,
            ArgumentList = { "game.dll", "127.0.0.1", credentials.Account, credentials.Password },
        });
        if (client != null)
        {
            ClientSessionDiagnostics.Start(client, _clientDirectory, _logsDirectory);
            CombatNumbersOverlay.EnsureRunning(10300, credentials.Account, Path.Combine(_root, OverlaySettings.FileName));
        }
    }

    private async Task CheckModernLaunchAsync(Process connector, string clientDirectory, DateTime launchedUtc)
    {
        using (connector)
        {
            string? problem = await ClientSessionDiagnostics.ModernLaunchProblemAsync(connector, clientDirectory, launchedUtc);
            if (problem != null && !Disposing && !IsDisposed && IsHandleCreated)
                MessageBox.Show(this, problem, "Game connector closed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal const string NewClientExecutable = "Godot_v4.7.2-stable_mono_win64.exe";

    // A launcher is the new client's when the new client (..\godot\project.godot) sits beside its folder.
    private static bool IsNewClientLauncher() => IsNewClientFolder(AppContext.BaseDirectory);

    internal static bool IsNewClientFolder(string launcherFolder) =>
        File.Exists(Path.Combine(launcherFolder.TrimEnd(Path.DirectorySeparatorChar), "..", "godot", "project.godot"));

    // The server's runtime folder: server_root.txt beside the launcher (a path relative to it, or absolute), else the
    // launcher's own folder. The new client's launcher ships with "..\..\runtime": the original game's runtime.
    private static string ServerRoot() => ServerRootFor(AppContext.BaseDirectory);

    internal static string ServerRootFor(string launcherFolder)
    {
        string here = Path.GetFullPath(launcherFolder).TrimEnd(Path.DirectorySeparatorChar);
        string file = Path.Combine(here, "server_root.txt");
        if (File.Exists(file))
        {
            string line = File.ReadLines(file).Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0 && !l.StartsWith('#')) ?? "";
            if (line.Length > 0)
            {
                string full = Path.GetFullPath(Path.IsPathRooted(line) ? line : Path.Combine(here, line));
                if (Directory.Exists(full))
                    return full.TrimEnd(Path.DirectorySeparatorChar);
            }
        }
        return here;
    }

    // The new client logs in to the shared server with the same local account as the original client.
    private void LaunchNewClient()
    {
        if (!File.Exists(_clientConnector) || !File.Exists(Path.Combine(_clientDirectory, "project.godot")))
        {
            MessageBox.Show(this, "The new client is missing (the new-client\\godot and new-client\\tools folders).", "Client not ready",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        var credentials = ReadCredentials();
        string top = Path.GetFullPath(Path.Combine(_launcherRoot, ".."));
        var start = new ProcessStartInfo(_clientConnector)
        {
            WorkingDirectory = top,
            UseShellExecute = false,
            ArgumentList = { "--path", _clientDirectory, "--", "--server=127.0.0.1", $"--account={credentials.Account}", $"--password={credentials.Password}" },
        };
        // On a 0.36 game (classes / enable_sluaghbinder = False) the new client offers the classic classes only.
        if (!InstalledEditionHasCustomClass(_database))
            start.ArgumentList.Add("--custom-class=off");
        // The new client's settings, keybinds, quickbars and logs stay in new-client\save.
        start.Environment["APPDATA"] = Path.Combine(top, "save");
        // The .NET it runs on: the game's bundled runtime (tools\dotnet beside new-client), else new-client\tools\dotnet.
        foreach (string candidate in new[] { Path.Combine(top, "..", "tools", "dotnet"), Path.Combine(top, "tools", "dotnet") })
        {
            string dotnet = Path.GetFullPath(candidate);
            if (!File.Exists(Path.Combine(dotnet, "dotnet.exe")))
                continue;
            start.Environment["DOTNET_ROOT"] = dotnet;
            start.Environment["DOTNET_ROOT_X64"] = dotnet;
            start.Environment["DOTNET_MULTILEVEL_LOOKUP"] = "0";
            start.Environment["PATH"] = dotnet + ";" + Environment.GetEnvironmentVariable("PATH");
            break;
        }
        Process.Start(start);
    }

    private (string Account, string Password) ReadCredentials()
    {
        // Each installation gets its own local account on first use; the server
        // creates it on the first Enter Realm (AutoAccountCreation).
        return PortableCredentials.ReadOrCreate(_root);
    }

    /// <summary>Applies this release's pending world updates (WorldUpdates); false when they failed (the world is as it was).</summary>
    private bool PrepareWorld()
    {
        try
        {
            var done = WorldUpdates.Prepare(_root);
            if (done.Any(line => line.StartsWith("World data updated", StringComparison.Ordinal)))
                MessageBox.Show(IsHandleCreated ? this : null, "This release's world fixes were added to your world. Your characters and " +
                    "progress are kept.\n\n" + string.Join("\n", done.Where(l => !l.StartsWith("  ", StringComparison.Ordinal))),
                    "World updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(IsHandleCreated ? this : null, "The world couldn't be updated to this release, so it was left as it was:\n" + ex.Message,
                "World update failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private bool IsServerRunning()
    {
        int port = _modernClient?.Port ?? 10300;
        // The listener table first, then a short loopback connect when the table leaves the server out (issue #32).
        return ServerPortProbe.IsListening(port);
    }

    private void BeginServerReadinessPolling()
    {
        _serverReadinessPoll.Stop();
        _serverReadinessPoll.Start();
    }

    private async Task RefreshWhenServerReadyAsync()
    {
        bool processExited = _serverProcess is { HasExited: true };
        bool serverReady = IsServerRunning();
        if (!serverReady && !processExited)
            return;

        // Do not stop the probe while another refresh owns the snapshot gate.
        // Its next lightweight tick will perform the one readiness refresh.
        if (_refreshing)
            return;

        await RefreshDashboardAsync();
        // A short SQLite startup lock may make the first snapshot fail. Keep
        // probing until the successful refresh actually enables Enter Realm.
        if (processExited || _playButton.Enabled || !File.Exists(_clientConnector))
            _serverReadinessPoll.Stop();
    }

    private void EnsureBorderlessFullscreen() => ClientDisplayPreferences.EnsureBorderlessFullscreen(_clientDirectory);

    private Process? FindExactServerProcess()
    {
        foreach (var process in Process.GetProcessesByName("CoreServer"))
        {
            try
            {
                if (string.Equals(process.MainModule?.FileName, _serverExecutable, StringComparison.OrdinalIgnoreCase)) return process;
            }
            catch
            {
                process.Dispose();
            }
        }
        return null;
    }

    private bool TryUpdateRuntimeState(string state, int? pid)
    {
        try
        {
            using var connection = new SQLiteConnection($"Data Source={_database};Version=3;Pooling=False;Default Timeout=1");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "UPDATE offline_runtime_status SET ServerState=@state, ServerPid=@pid, LastHeartbeatUtc=@now WHERE Id=1";
            command.Parameters.AddWithValue("@state", state);
            command.Parameters.AddWithValue("@pid", pid is null ? DBNull.Value : pid.Value);
            command.Parameters.AddWithValue("@now", DateTime.UtcNow.ToString("O"));
            command.ExecuteNonQuery();
            return true;
        }
        catch (SQLiteException exception) when (exception.ResultCode is SQLiteErrorCode.Busy or SQLiteErrorCode.Locked)
        {
            _footer.Text = "Server state is changing; dashboard status will catch up on refresh.";
            return false;
        }
        catch (Exception exception)
        {
            _footer.Text = $"Server state metadata could not be updated: {exception.Message}";
            return false;
        }
    }

    private static bool TableExists(SQLiteConnection connection, string table)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=@name";
        command.Parameters.AddWithValue("@name", table);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static bool ColumnExists(SQLiteConnection connection, string table, string column)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info([{table.Replace("]", "]]", StringComparison.Ordinal)}])";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (reader.GetString(1).Equals(column, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static (string Realm, string Name) ClassInfo(int id) => id switch
    {
        1 => ("Albion", "Paladin"), 2 => ("Albion", "Armsman"), 3 => ("Albion", "Scout"), 4 => ("Albion", "Minstrel"),
        5 => ("Albion", "Theurgist"), 6 => ("Albion", "Cleric"), 7 => ("Albion", "Wizard"), 8 => ("Albion", "Sorcerer"),
        9 => ("Albion", "Infiltrator"), 10 => ("Albion", "Friar"), 11 => ("Albion", "Mercenary"), 12 => ("Albion", "Necromancer"),
        13 => ("Albion", "Cabalist"), 19 => ("Albion", "Reaver"),
        21 => ("Midgard", "Thane"), 22 => ("Midgard", "Warrior"), 23 => ("Midgard", "Shadowblade"), 24 => ("Midgard", "Skald"),
        25 => ("Midgard", "Hunter"), 26 => ("Midgard", "Healer"), 27 => ("Midgard", "Spiritmaster"), 28 => ("Midgard", "Shaman"),
        29 => ("Midgard", "Runemaster"), 30 => ("Midgard", "Bonedancer"), 31 => ("Midgard", "Berserker"), 32 => ("Midgard", "Savage"),
        40 => ("Hibernia", "Eldritch"), 41 => ("Hibernia", "Enchanter"), 42 => ("Hibernia", "Mentalist"), 43 => ("Hibernia", "Blademaster"),
        44 => ("Hibernia", "Hero"), 45 => ("Hibernia", "Champion"), 46 => ("Hibernia", "Warden"), 47 => ("Hibernia", "Druid"),
        48 => ("Hibernia", "Bard"), 49 => ("Hibernia", "Nightshade"), 50 => ("Hibernia", "Ranger"), 55 => ("Hibernia", "Animist"),
        56 => ("Hibernia", "Valewalker"),
        _ => ("Unknown", $"Class {id}"),
    };

    private static string RealmName(int value) => value switch { 1 => "Albion", 2 => "Midgard", 3 => "Hibernia", _ => "Unknown" };
    private static string GenderName(int value) => value switch { 1 => "Male", 2 => "Female", _ => "—" };

    private static string FormatBotActivity(string activity, string goal, string target, string destination, string progress, bool isOnline)
    {
        activity = activity?.Trim() ?? string.Empty;
        goal = goal?.Trim() ?? string.Empty;
        target = target?.Trim() ?? string.Empty;
        destination = destination?.Trim() ?? string.Empty;
        progress = progress?.Trim() ?? string.Empty;

        var details = new List<string>(3);
        if (goal.Length > 0) details.Add(goal);
        if (destination.Length > 0 && !goal.Contains(destination, StringComparison.OrdinalIgnoreCase)) details.Add(destination);
        if (target.Length > 0 && !goal.Contains(target, StringComparison.OrdinalIgnoreCase)) details.Add($"Target: {target}");
        if (progress.Length > 0) details.Add(progress);
        string live = details.Count > 0 ? string.Join(" — ", details) : activity.Length > 0 ? activity : "Choosing next activity";
        if (isOnline && activity.Length > 0 && !live.StartsWith(activity, StringComparison.OrdinalIgnoreCase))
            live = $"{activity}: {live}";
        return isOnline ? live : $"Parked — resumes {live}";
    }

    internal static string FormatCopper(long copper)
    {
        long platinum = copper / 1_000_000;
        long gold = copper % 1_000_000 / 10_000;
        long silver = copper % 10_000 / 100;
        long remainder = copper % 100;
        var parts = new List<string>(4);
        if (platinum > 0) parts.Add($"{platinum}p");
        if (gold > 0) parts.Add($"{gold}g");
        if (silver > 0) parts.Add($"{silver}s");
        if (remainder > 0 || parts.Count == 0) parts.Add($"{remainder}c");
        return string.Join(" ", parts);
    }

    private void UpdateBotsPageCounts(IReadOnlyCollection<BotRow> bots)
    {
        foreach (var (realmName, label) in _botsPageRealmCounts)
        {
            string realm = char.ToUpperInvariant(realmName[0]) + realmName[1..].ToLowerInvariant();
            int total = bots.Count(bot => bot.Realm == realm && !bot.DeletionQueued);
            int online = bots.Count(bot => bot.Realm == realm && bot.IsOnline && !bot.DeletionQueued);
            label.Text = $"{total:N0} {(total == 1 ? "bot" : "bots")}  ·  {online:N0} online";
        }
        int all = bots.Count(bot => !bot.DeletionQueued);
        int allOnline = bots.Count(bot => bot.IsOnline && !bot.DeletionQueued);
        _botsPageTotal.Text = $"{all:N0} bots in all  ·  {allOnline:N0} online now";
    }

    private static string RealmRosterValue(IReadOnlyCollection<BotRow> bots, string realm)
    {
        int total = bots.Count(bot => bot.Realm == realm && !bot.DeletionQueued);
        int online = bots.Count(bot => bot.Realm == realm && bot.IsOnline && !bot.DeletionQueued);
        return $"{total:N0} ROSTER\n{online:N0} ONLINE";
    }

    private static string FormatExpiry(string value)
    {
        if (!DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expires)) return value;
        var remaining = expires.ToUniversalTime() - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero) return "Expired";
        if (remaining.TotalDays >= 1) return $"{(int)remaining.TotalDays}d {remaining.Hours}h";
        if (remaining.TotalHours >= 1) return $"{(int)remaining.TotalHours}h {remaining.Minutes}m";
        return $"{Math.Max(0, remaining.Minutes)}m";
    }

    private static Button ActionButton(string text, Color color) => new RuneButton
    {
        Text = text,
        Accent = color,
    };

    private static Panel Card(string caption, Label value, Color accent, Control? action = null)
    {
        var panel = new InsetPanel { Dock = DockStyle.Fill, BackColor = DaocTheme.Panel, Margin = new Padding(3), Accent = accent };
        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = action == null ? 2 : 3,
            ColumnCount = 1,
            Padding = new Padding(9, 3, 6, 4),
            BackColor = Color.Transparent,
        };
        // Constrain nested layouts to the card instead of their preferred width.
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        if (action != null)
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        var captionLabel = new Label
        {
            Text = caption,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = DaocTheme.Muted,
            Font = new Font("Georgia", 8f, FontStyle.Bold),
        };
        value.Dock = DockStyle.Fill;
        value.Padding = new Padding(0);
        value.Margin = new Padding(3, 0, 0, 0);
        value.TextAlign = ContentAlignment.MiddleLeft;
        value.Font = action == null
            ? new Font("Georgia", 15f, FontStyle.Bold)
            : new Font("Georgia", 10f, FontStyle.Bold);
        content.Controls.Add(captionLabel, 0, 0);
        content.Controls.Add(value, 0, 1);
        if (action != null)
        {
            action.Margin = new Padding(0, 1, 0, 0);
            content.Controls.Add(action, 0, 2);
        }

        panel.Controls.Add(content);
        var accentBar = new Panel { Dock = DockStyle.Left, Width = 3, BackColor = accent };
        panel.Controls.Add(accentBar);
        accentBar.BringToFront();
        return panel;
    }

    private static Label CardValue() => new()
    {
        Text = "0",
        Dock = DockStyle.Fill,
        Padding = new Padding(11, 4, 0, 0),
        TextAlign = ContentAlignment.TopLeft,
        Font = new Font("Georgia", 14f, FontStyle.Bold),
        ForeColor = DaocTheme.GoldLight,
    };

    private static DataGridViewTextBoxColumn TextColumn(string header, string property, int width, DataGridViewAutoSizeColumnMode mode = DataGridViewAutoSizeColumnMode.None) => new()
    {
        HeaderText = header,
        DataPropertyName = property,
        Width = width,
        AutoSizeMode = mode,
        SortMode = DataGridViewColumnSortMode.Automatic,
    };

    private static void StyleInput(Control input)
    {
        input.BackColor = Color.FromArgb(59, 53, 43);
        input.ForeColor = DaocTheme.Text;
        input.Font = new Font("Georgia", 8.25f);
        input.Margin = new Padding(0, 0, 8, 0);
        input.Height = 27;
        if (input is TextBox textBox) textBox.BorderStyle = BorderStyle.FixedSingle;
    }

    private void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    private static ulong AvailableMemoryBytes()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? status.AvailablePhysical : 0;
    }

    private sealed record BotRow(long? BotId, string Name, string Realm, string RaceName, string Gender, string ClassName, int Level, string ZoneName, string Activity, bool IsOnline, bool CanDelete, bool DeletionQueued,
        string GroupId, string GroupPhase, string GroupGoal, string GroupStatus, string ObjectiveKind, string ObjectiveAssignmentId, string ObjectiveAssignedUtc, string ObjectivePhase)
    {
        public string ObjectiveExpiresUtc { get; init; } = string.Empty;
        public bool HasGroupTaskClock { get; init; }
        public bool TaskTimerPaused { get; init; }
        public long TaskRemainingMilliseconds { get; init; }
        public string GroupTaskExpiresUtc { get; init; } = string.Empty;
        public string MeetUpDeadlineUtc { get; init; } = string.Empty;
        public string GroupLeaderName { get; init; } = string.Empty;
        public string GroupRendezvousName { get; init; } = string.Empty;
        public string GroupPullerName { get; init; } = string.Empty;
        public string GroupRole { get; init; } = string.Empty;
        public long? AssemblyRemainingMilliseconds => IsOnline &&
            GroupPhase is "Leader staging" or "Meeting up"
                ? TaskTimerDisplay.Remaining(MeetUpDeadlineUtc, DateTime.UtcNow) : null;
        public long? RemainingMilliseconds => !IsOnline || DeletionQueued || GroupPhase == "Player-led" ? null :
            AssemblyRemainingMilliseconds ?? (HasGroupTaskClock && TaskTimerPaused
                ? TaskRemainingMilliseconds
                : TaskTimerDisplay.Remaining(HasGroupTaskClock ? GroupTaskExpiresUtc : ObjectiveExpiresUtc, DateTime.UtcNow));
        public string TaskRemaining => !IsOnline ? "Offline" : GroupPhase == "Player-led" ? "Player-led" :
            GroupPhase == "Leader staging" && AssemblyRemainingMilliseconds is long staging
                ? TaskTimerDisplay.Format(staging) + " (staging)" :
            GroupPhase == "Meeting up" && AssemblyRemainingMilliseconds is long meetup
                ? TaskTimerDisplay.Format(meetup) + " (meetup)" :
            ObjectiveAssignmentId.StartsWith("between-pve-services-", StringComparison.Ordinal)
                ? "Town " + TaskTimerDisplay.Format(RemainingMilliseconds ?? 0) :
            RemainingMilliseconds is long remaining
                ? TaskTimerDisplay.Format(remaining) + (HasGroupTaskClock && TaskTimerPaused ? " (paused)" : string.Empty) : "—";
        public string GroupTimerText => GroupPhase switch
        {
            "Leader staging" => "LEADER STAGING: " + TaskTimerDisplay.Format(AssemblyRemainingMilliseconds ?? 0),
            "Meeting up" => "MEETUP LEFT: " + TaskTimerDisplay.Format(AssemblyRemainingMilliseconds ?? 0),
            _ => "TASK LEFT: " + TaskRemaining,
        };
        public string NameWithMeetUpTimer => IsOnline && GroupPhase == "Meeting up" &&
            TaskTimerDisplay.Remaining(MeetUpDeadlineUtc, DateTime.UtcNow) is long remaining
                ? $"{Name} ({TaskTimerDisplay.Format(remaining)})" : Name;
        public string State => DeletionQueued ? "Deleting…" : IsOnline ? "Online" : "Offline";
        public string RvrFormation => GroupId.Length > 0 ? $"Warband {GroupId}" : "Solo roamer";
    }

    private sealed record AuctionRow(string ItemName, string Seller, int ItemLevel, int Quantity, string CurrentBid, string Buyout, long BuyoutCopper, string Expires, string State);
    private sealed record GroupRow(string GroupId, string Realm, string Phase, string SharedGoal, string Status,
        string LeaderName, string RendezvousName, string PullerName, List<BotRow> Members);
    private sealed class GroupMetadata
    {
        public string GroupId { get; set; } = string.Empty;
        public string Phase { get; set; } = string.Empty;
        public string SharedGoal { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool HasTaskClock { get; set; }
        public bool TaskTimerPaused { get; set; }
        public long TaskRemainingMilliseconds { get; set; }
        public string TaskExpiresUtc { get; set; } = string.Empty;
        public string MeetUpDeadlineUtc { get; set; } = string.Empty;
        public string LeaderName { get; set; } = string.Empty;
        public string RendezvousName { get; set; } = string.Empty;
        public string PullerName { get; set; } = string.Empty;
        public string MemberRole { get; set; } = string.Empty;
    }
    private sealed record DashboardSnapshot(string ServerState, List<BotRow> Bots, List<GroupRow> Groups,
        int Active, double ServerMemoryMb, BotAiDelayReport? BotAiDelay, double PlayerXpRate, double BotXpRate, bool MakeMeGm = false, RvrWorldSnapshot? RvrWorld = null,
        bool RvrAnnouncements = true, bool PveAnnouncements = true);

    private sealed record LiveBotStatus(long BotId, int Level, string ZoneName, string Activity,
        string CurrentGoal, string TargetName, string TravelDestination, string ObjectiveProgress,
        bool IsAlive, string ItineraryJson, string ObjectiveKind, string ObjectiveAssignmentId,
        string ObjectiveAssignedUtc, string ObjectivePhase, string ObjectiveExpiresUtc);
    private sealed record LiveBotSnapshot(DateTime UpdatedUtc, bool Running, string RequestId, List<LiveBotStatus> Bots);

    private sealed record RvrObjective(string Kind, string Name, string Owner, string State, string Location, string Carrier, string Forces, string Id = "", long CooldownMilliseconds = 0, bool IsCatalogOnly = false, long PhaseRemainingMilliseconds = 0, string Phase = "")
    {
        // Countdown reaching zero does not end an event: arrivals, landing and
        // interior staging can still be in progress. Older keep/relic snapshots
        // provide State rather than Phase, so recognize their published states too.
        public bool IsActiveEvent => !IsCatalogOnly && !IsProtectedPortal &&
            (Phase is "Muster" or "Staging" or "Waiting" or "Battle" ||
             State.StartsWith("Raid rally", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("Keep siege rally", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("Relic siege rally", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("SIEGE", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("RAID —", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("ESCORT", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("DROPPED", StringComparison.OrdinalIgnoreCase) ||
             State.StartsWith("Under attack", StringComparison.OrdinalIgnoreCase));
        public string Marker => Kind == "Dragon" ? "◆ DRAGON" : Kind == "Epic dungeon" ? "◆ DUNGEON" : Kind == "Neutral raid" ? "◆ NEUTRAL RAID" : Kind == "Relic" ? "◆ RELIC" : Kind == "Relic keep" ? "▣ RELIC KEEP" : "▣ KEEP";
        // Compatibility with the last-known JSON generated by older servers.
        // Current publishers filter by the authoritative server keep flag.
        public bool IsProtectedPortal => Kind.Equals("Portal keep", StringComparison.OrdinalIgnoreCase) ||
            Name.EndsWith("Portal Keep", StringComparison.OrdinalIgnoreCase);
    }
    private sealed record EventParticipant(string EventId, string GroupId, string Name, string Realm, string Location, string Activity, int X, int Y, int Z);
    private sealed record RvrWorldSnapshot(DateTime UpdatedUtc, bool Running, List<RvrObjective> Objectives, List<EventParticipant>? Participants = null,
        List<BattlegroundsPanel.Status>? Battlegrounds = null);

    private sealed record XpRateOption(double Multiplier, string Label)
    {
        public override string ToString() => Label;
    }
}
