namespace OfflineDaoc.Launcher;

/// <summary>
/// The one bottom bar of the settings pages (Server rules, Living Server, Bot goals, Overlay): the page's message on
/// the left, wrapped in full and never cut off, and its buttons on the right. The bar grows to fit the message.
/// The layout is in SettingsActionBar.Designer.cs so the Visual Studio designer can open it.
/// </summary>
internal sealed partial class SettingsActionBar : UserControl
{
    private const int TextSlack = 4;

    public SettingsActionBar()
    {
        InitializeComponent();
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = DaocTheme.Panel;
        _message.ForeColor = DaocTheme.Muted;
    }

    /// <summary>The message label. Pages keep it as their status field.</summary>
    public Label Message => _message;

    public void AddActions(params Button[] buttons)
    {
        _actions.Controls.AddRange(buttons);
        FitHeight();
    }

    public void ShowMessage(string text, Color color)
    {
        _message.ForeColor = color;
        _message.Text = text;
    }

    /// <summary>
    /// Extra detail for the message, such as the full path a page looked for: shown on hover and read by screen
    /// readers, so the message itself stays short. Null clears it.
    /// </summary>
    public void SetDetail(string? detail)
    {
        _detail.SetToolTip(_message, detail);
        _message.AccessibleDescription = detail;
    }

    /// <summary>A short name for a file: its folder and name, e.g. data\opendaoc.sqlite3.db.</summary>
    public static string ShortPath(string path) =>
        Path.Combine(Path.GetFileName(Path.GetDirectoryName(Path.GetFullPath(path))) ?? "", Path.GetFileName(path));

    /// <summary>A themed bar button: grows with its text, never narrower than the others.</summary>
    public static RuneButton Action(string text, Color accent) => new()
    {
        // The side padding keeps the button's diamond ornaments clear of a long caption.
        Text = text, Accent = accent, AutoSize = true, MinimumSize = new Size(124, 32), Margin = new Padding(6, 0, 0, 0),
        Padding = new Padding(12, 0, 12, 0),
    };

    /// <summary>What a page says when the folder has no world database: what is wrong, where it looked, how to fix it.</summary>
    public static string MissingDatabase(string database) =>
        "CAN'T SAVE: the world database (" + ShortPath(database) + ") is missing. Unpack a Divided Realms release " +
        "into this folder, or start the launcher from the folder you play in. Point here for the full path.";

    /// <summary>
    /// The folder a settings file is saved in is missing and so is the folder around it: this is not a game folder,
    /// and saving would only make a stray folder. (Saving makes the file's own folder when just that is missing.)
    /// </summary>
    public static bool FolderMissing(string file, out string folder)
    {
        folder = Path.GetDirectoryName(Path.GetFullPath(file)) ?? "";
        return folder.Length == 0 || (!Directory.Exists(folder) && !Directory.Exists(Path.GetDirectoryName(folder)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var shadow = new Pen(DaocTheme.StoneDark);
        using var accent = new Pen(DaocTheme.Gold);
        e.Graphics.DrawLine(shadow, 0, 0, Width, 0);
        e.Graphics.DrawLine(accent, 0, 1, Width, 1);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        FitHeight();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        FitHeight();
    }

    private void Message_TextChanged(object? sender, EventArgs e) => FitHeight();

    private void Actions_SizeChanged(object? sender, EventArgs e) => FitHeight();

    /// <summary>Height for the whole message at the bar's current width, and at least the buttons' height.</summary>
    private void FitHeight()
    {
        if (_message is null || _actions is null) return;
        Size actions = _actions.GetPreferredSize(Size.Empty);
        int textWidth = Math.Max(40, ClientSize.Width - Padding.Horizontal - actions.Width - _actions.Margin.Horizontal - _message.Margin.Horizontal);
        int textHeight = _message.Text.Length == 0 ? 0 : TextRenderer.MeasureText(_message.Text, _message.Font,
            new Size(textWidth, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height + TextSlack;
        int height = Math.Max(actions.Height + _actions.Margin.Vertical, textHeight + _message.Margin.Vertical) + Padding.Vertical;
        if (Height != height) Height = height;
    }
}
