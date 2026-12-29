namespace OfflineDaoc.Launcher;

/// <summary>
/// Shared look and sizing for the launcher's grids: the dark stone style, columns that stretch to fill the grid
/// (each keeps its designed width as its minimum, so a narrow window scrolls sideways instead of squeezing text),
/// and a message drawn in an empty grid so it never looks broken.
/// </summary>
internal static class GridTheme
{
    private static readonly Color Header = Color.FromArgb(61, 54, 43);
    private static readonly Color Row = Color.FromArgb(35, 31, 26);
    private static readonly Color AlternateRow = Color.FromArgb(42, 37, 30);
    private static readonly Color Selection = Color.FromArgb(90, 72, 43);
    private static readonly Color Lines = Color.FromArgb(78, 70, 56);

    /// <summary>The dark stone style the Population grid uses.</summary>
    internal static void ApplyDark(DataGridView grid)
    {
        grid.BackgroundColor = DaocTheme.StoneDark;
        grid.GridColor = Lines;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Header, ForeColor = DaocTheme.GoldLight, SelectionBackColor = Header,
            Font = new Font("Georgia", 8.25f, FontStyle.Bold), Padding = new Padding(2),
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Row, ForeColor = DaocTheme.Text, SelectionBackColor = Selection, SelectionForeColor = DaocTheme.GoldLight,
            Padding = new Padding(2), Font = new Font("Georgia", 8.25f),
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = AlternateRow };
    }

    /// <summary>
    /// Every column stretches with the grid. A column's designed width becomes its minimum and its share of the
    /// extra space, also for columns added later by data binding. Call before UiScale scales the form.
    /// </summary>
    internal static void FillColumns(DataGridView grid)
    {
        foreach (DataGridViewColumn column in grid.Columns)
            Fill(column);
        grid.ColumnAdded += (_, e) => Fill(e.Column);
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ScrollBars = ScrollBars.Both;
    }

    private static void Fill(DataGridViewColumn column)
    {
        if (!column.Visible) return;
        // Never narrower than its heading, so no heading is cut to "Albion b…".
        int heading = column.DataGridView is null ? 0 : column.GetPreferredWidth(DataGridViewAutoSizeColumnMode.ColumnHeader, true);
        column.MinimumWidth = Math.Max(column.MinimumWidth, Math.Max(column.Width, heading));
        column.FillWeight = Math.Max(1, column.Width);
        column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    /// <summary>Draws <paramref name="message"/> in the grid while it has no rows, and tells screen readers the same.</summary>
    internal static void ShowWhenEmpty(DataGridView grid, Func<string> message)
    {
        string? baseDescription = grid.AccessibleDescription;
        void Refresh()
        {
            grid.AccessibleDescription = grid.Rows.Count == 0 ? message() : baseDescription;
            grid.Invalidate();
        }
        grid.RowsAdded += (_, _) => Refresh();
        grid.RowsRemoved += (_, _) => Refresh();
        grid.DataBindingComplete += (_, _) => Refresh();
        grid.Paint += (_, e) =>
        {
            if (grid.Rows.Count > 0) return;
            int top = grid.ColumnHeadersVisible ? grid.ColumnHeadersHeight : 0;
            var area = new Rectangle(12, top + 12, Math.Max(0, grid.ClientSize.Width - 24), Math.Max(0, grid.ClientSize.Height - top - 24));
            TextRenderer.DrawText(e.Graphics, message(), grid.DefaultCellStyle.Font ?? grid.Font, area, DaocTheme.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
        };
        Refresh();
    }
}
