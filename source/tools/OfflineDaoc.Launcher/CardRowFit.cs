namespace OfflineDaoc.Launcher;

/// <summary>
/// Card pages (Server rules, Living Server, Game) are built from fixed row heights. This makes a row taller when a
/// wrapped description in it needs more lines at the current width, then grows the card and the page by the same
/// amount, so the page scrolls instead of cutting text off. Rows never get shorter than they were built.
/// </summary>
internal sealed class CardRowFit
{
    private readonly TableLayoutPanel _page;
    private readonly Dictionary<TableLayoutPanel, float[]> _builtRows = new();
    private float[]? _builtPage;
    private bool _fitting;

    private CardRowFit(TableLayoutPanel page)
    {
        _page = page;
        page.SizeChanged += (_, _) => Fit();
        page.HandleCreated += (_, _) => Fit();
        foreach (Label label in Descriptions(page))
            label.TextChanged += (_, _) => Fit();
    }

    /// <summary>Starts fitting <paramref name="page"/>: a TableLayoutPanel whose rows each hold one card.</summary>
    internal static void Attach(TableLayoutPanel page) => _ = new CardRowFit(page);

    /// <summary>Fits one card that is docked on its own: the card grows by what its grid's rows grow.</summary>
    internal static void AttachCard(Control card, TableLayoutPanel grid)
    {
        var fit = new CardRowFit(grid, single: true);
        int built = -1;
        bool busy = false;
        void FitCard()
        {
            if (busy || !card.IsHandleCreated) return;
            busy = true;
            try
            {
                if (built < 0) built = card.Height;
                card.Height = built + (int)Math.Ceiling(fit.FitGrid(grid));
            }
            finally { busy = false; }
        }
        grid.SizeChanged += (_, _) => FitCard();
        card.HandleCreated += (_, _) => FitCard();
        foreach (Label label in Descriptions(grid))
            label.TextChanged += (_, _) => FitCard();
    }

    private CardRowFit(TableLayoutPanel grid, bool single)
    {
        _page = grid;
    }

    private void Fit()
    {
        // Heights are read once the window exists, after UiScale has scaled the built ones.
        if (_fitting || !_page.IsHandleCreated) return;
        _fitting = true;
        try
        {
            _builtPage ??= _page.RowStyles.Cast<RowStyle>().Select(style => style.Height).ToArray();
            float total = 0;
            for (int row = 0; row < _page.RowStyles.Count; row++)
            {
                Control? card = _page.GetControlFromPosition(0, row);
                TableLayoutPanel? grid = card?.Controls.OfType<TableLayoutPanel>().FirstOrDefault();
                float grow = grid is null ? 0 : FitGrid(grid);
                _page.RowStyles[row].Height = _builtPage[row] + grow;
                total += _page.RowStyles[row].Height;
            }
            int height = (int)Math.Ceiling(total);
            if (_page.Height != height) _page.Height = height;
        }
        finally { _fitting = false; }
    }

    /// <summary>Sets each row of a card's grid to fit its descriptions; returns how much taller the grid got.</summary>
    private float FitGrid(TableLayoutPanel grid)
    {
        if (!_builtRows.TryGetValue(grid, out float[]? built))
            _builtRows[grid] = built = grid.RowStyles.Cast<RowStyle>().Select(style => style.Height).ToArray();
        float grow = 0;
        for (int row = 0; row < grid.RowStyles.Count && row < built.Length; row++)
        {
            if (grid.RowStyles[row].SizeType != SizeType.Absolute) continue;
            float needed = built[row];
            for (int column = 0; column < grid.ColumnCount; column++)
                if (grid.GetControlFromPosition(column, row) is Label { AutoSize: false, Dock: DockStyle.Fill } label && label.Width > 0)
                    needed = Math.Max(needed, Needed(label));
            grid.RowStyles[row].Height = needed;
            grow += needed - built[row];
        }
        return grow;
    }

    private static float Needed(Label label)
    {
        int width = Math.Max(1, label.Width - label.Padding.Horizontal);
        Size text = TextRenderer.MeasureText(label.Text, label.Font, new Size(width, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
        return text.Height + label.Padding.Vertical + label.Margin.Vertical + 4;
    }

    private static IEnumerable<Label> Descriptions(Control root)
    {
        foreach (Control child in root.Controls)
        {
            if (child is Label { AutoSize: false, Dock: DockStyle.Fill } label) yield return label;
            foreach (Label inner in Descriptions(child)) yield return inner;
        }
    }
}
