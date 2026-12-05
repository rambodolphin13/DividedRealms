using System.Globalization;
using System.Text;
using System.Text.Json;

namespace OfflineDaoc.Launcher;

/// <summary>A loot drop rate choice: the random item chance multiplier and the XP link it writes to loot-rules.json.</summary>
public sealed record LootRatePreset(string Id, string Label, double ChanceMultiplier, bool XpLink, double XpMax, string Description)
{
    public override string ToString() => Label;
}

/// <summary>A random item bonus line choice (DR-575): the most lines one item may roll.</summary>
public sealed record BonusLinesPreset(int MaxLines, string Label, string Description)
{
    public override string ToString() => Label;
}

/// <summary>What loot-rules.json holds now for the settings the launcher owns.</summary>
public sealed record LootSettingsState(double ChanceMultiplier, bool XpLink, double XpMax, int MaxBonusLines, bool FileExists)
{
    public LootRatePreset? Rate => LootSettings.MatchRate(this);

    public BonusLinesPreset? Lines => LootSettings.Lines.FirstOrDefault(p => p.MaxLines == MaxBonusLines);
}

/// <summary>
/// DR-535 / DR-575 (owner 2026-12-05): the Game page's "Loot drop rate" and "Random item bonus lines" choices. They live
/// in runtime/server/loot-rules.json (the server's loot tuning, LootRules.cs), not in the world database. The installed
/// file spells out every value with comments, so the launcher edits only the values it owns, in place, keeping every
/// other line and comment; a missing file is created with just those values (the server takes its defaults for the
/// rest). Written only while the server is stopped, like the Server rules page; the server reads the file at startup
/// (and re-reads it within 10 seconds if it changes while running).
/// </summary>
public static class LootSettings
{
    public const string FileName = "loot-rules.json";

    // The server's defaults (LootRules.cs): what a missing file or a missing value means.
    public const double DefaultChanceMultiplier = 0.35, DefaultXpMax = 1.5;
    public const bool DefaultXpLink = true;
    public const int DefaultMaxBonusLines = 5;

    /// <summary>
    /// Chances are for a solo kill of an even-con (yellow) mob, with the server's bad-luck protection, at 1x and 10x XP.
    /// "Live" follows the XP rate a little (capped at 1.5x); the others are the same at every XP rate.
    /// </summary>
    public static readonly LootRatePreset[] Rates =
    [
        new("live", "Live", 0.35, true, 1.5,
            "Random items on about 13% of solo kills at 1x XP, 17% at 10x (rises a little with the XP rate)."),
        new("1x", "1×", 0.35, false, 1.5, "Random items on about 13% of solo kills (1 in 8) at any XP rate."),
        new("2x", "2×", 0.70, false, 1.5, "Random items on about 20% of solo kills (1 in 5) at any XP rate."),
        new("5x", "5×", 1.75, false, 1.5, "Random items on about 43% of solo kills at any XP rate. Bags fill fast."),
        new("10x", "10×", 3.50, false, 1.5, "Random items on about 84% of solo kills at any XP rate. Bags fill very fast."),
    ];

    public static LootRatePreset LiveRate => Rates[0];

    public static readonly BonusLinesPreset[] Lines =
    [
        new(5, "Standard", "Random items roll up to 4 bonus lines (5 above level 75), the standard game."),
        new(8, "Up to 8", "Items with 4 lines may roll more, up to 8: 50% for a 5th, each next one less likely. Extra lines add strength."),
        new(10, "Up to 10", "Items with 4 lines may roll more, up to 10: 50% for a 5th, each next one less likely. Extra lines add strength."),
    ];

    public static BonusLinesPreset StandardLines => Lines[0];

    public static LootRatePreset? MatchRate(LootSettingsState state) => Rates.FirstOrDefault(p =>
        Same(p.ChanceMultiplier, state.ChanceMultiplier) && p.XpLink == state.XpLink && (!p.XpLink || Same(p.XpMax, state.XpMax)));

    private static bool Same(double a, double b) => Math.Abs(a - b) < 0.0005;

    /// <summary>How the current rate reads when it is no preset (an older install's file, or a hand edit).</summary>
    public static string DescribeCustom(LootSettingsState state)
    {
        string link = state.XpLink ? $"follows XP up to {state.XpMax.ToString("0.##", CultureInfo.InvariantCulture)}×" : "same at every XP rate";
        string old = Same(state.ChanceMultiplier, 0.5) && state.XpLink && Same(state.XpMax, 3.0) ? " (the old default, before DR-535: about 1 in 3 kills at 10x XP)" : "";
        return $"Custom: chance ×{state.ChanceMultiplier.ToString("0.###", CultureInfo.InvariantCulture)}, {link}{old}.";
    }

    public static LootSettingsState Load(string path)
    {
        if (!File.Exists(path))
            return new(DefaultChanceMultiplier, DefaultXpLink, DefaultXpMax, DefaultMaxBonusLines, false);

        using JsonDocument document = JsonDocument.Parse(StripBom(File.ReadAllBytes(path)), Options);
        JsonElement root = document.RootElement;
        double chance = Number(root, DefaultChanceMultiplier, "RandomItems", "ChanceMultiplier");
        bool link = Bool(root, DefaultXpLink, "RandomItems", "XpRate", "Enabled");
        double max = Number(root, DefaultXpMax, "RandomItems", "XpRate", "MaxMultiplier");
        int lines = (int)Number(root, DefaultMaxBonusLines, "RandomItems", "MaxBonusLines");
        return new(chance, link, max, lines, true);
    }

    /// <summary>Writes the choices into the file, keeping everything else in it. Only while the server is stopped.</summary>
    public static void Save(string path, LootRatePreset rate, BonusLinesPreset lines, Func<bool> serverStopped)
    {
        if (!serverStopped())
            throw new InvalidOperationException("stop the server first: loot settings are only changed while it is stopped.");

        var values = new (string[] Path, string Literal)[]
        {
            (["RandomItems", "ChanceMultiplier"], Literal(rate.ChanceMultiplier)),
            (["RandomItems", "MaxBonusLines"], lines.MaxLines.ToString(CultureInfo.InvariantCulture)),
            (["RandomItems", "XpRate", "Enabled"], rate.XpLink ? "true" : "false"),
            (["RandomItems", "XpRate", "MaxMultiplier"], Literal(rate.XpMax)),
        };

        bool exists = File.Exists(path);
        byte[] raw = exists ? File.ReadAllBytes(path) : [];
        bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        string text = exists
            ? Encoding.UTF8.GetString(StripBom(raw))
            : "// Loot tuning written by the launcher (Game page). Settings left out keep the server's defaults;\r\n" +
              "// docs/loot-rules.example.json lists them all.\r\n{\r\n  \"Version\": 1\r\n}\r\n";
        // a file the server could not read would be refused there and its last good rules kept: refuse it here instead
        using (JsonDocument.Parse(text, Options)) { }

        foreach (var (keys, literal) in values)
            text = SetValue(text, keys, literal);

        using (JsonDocument.Parse(text, Options)) { }   // still valid JSON after the edit

        string temp = path + ".tmp";
        File.WriteAllBytes(temp, [.. (bom ? (byte[])[0xEF, 0xBB, 0xBF] : []), .. Encoding.UTF8.GetBytes(text)]);
        File.Move(temp, path, overwrite: true);
    }

    private static readonly JsonDocumentOptions Options = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private static string Literal(double value) => value.ToString("0.0##", CultureInfo.InvariantCulture);

    private static byte[] StripBom(byte[] bytes) =>
        bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? bytes[3..] : bytes;

    private static JsonElement? Find(JsonElement root, string[] keys)
    {
        JsonElement current = root;
        foreach (string key in keys)
        {
            if (current.ValueKind != JsonValueKind.Object || !current.TryGetProperty(key, out JsonElement next))
                return null;
            current = next;
        }
        return current;
    }

    private static double Number(JsonElement root, double fallback, params string[] keys) =>
        Find(root, keys) is { ValueKind: JsonValueKind.Number } value ? value.GetDouble() : fallback;

    private static bool Bool(JsonElement root, bool fallback, params string[] keys) =>
        Find(root, keys) is { ValueKind: JsonValueKind.True or JsonValueKind.False } value ? value.GetBoolean() : fallback;

    /// <summary>
    /// Sets the value at keys (objects from the root) to literal, editing the text in place so comments and the other
    /// values stay. A missing value, or missing objects on the way, are added at the top of the deepest object found.
    /// </summary>
    internal static string SetValue(string text, string[] keys, string literal)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var path = new List<string>();           // the property names leading to the object being read
        var objectStarts = new List<long>();     // the '{' of each open object (index 0 the root)
        var objectEmpty = new List<bool>();
        string? pending = null;                  // a property name read, its value next
        long bestStart = -1;
        int bestDepth = -1;
        bool bestEmpty = true;

        while (reader.Read())
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.PropertyName:
                    pending = reader.GetString();
                    if (objectEmpty.Count > 0) objectEmpty[^1] = false;
                    if (path.Count == keys.Length - 1 && Matches(path, keys) && pending == keys[^1])
                    {
                        reader.Read();
                        long start = reader.TokenStartIndex;
                        long end;
                        if (reader.TokenType is JsonTokenType.StartObject or JsonTokenType.StartArray)
                        {
                            reader.Skip();
                            end = reader.BytesConsumed;
                        }
                        else if (reader.TokenType == JsonTokenType.String)
                            end = start + reader.ValueSpan.Length + 2;
                        else
                            end = start + reader.ValueSpan.Length;
                        return Encoding.UTF8.GetString(bytes, 0, (int)start) + literal + Encoding.UTF8.GetString(bytes, (int)end, bytes.Length - (int)end);
                    }
                    continue;
                case JsonTokenType.StartObject:
                    if (objectStarts.Count > 0)
                        path.Add(pending ?? "");
                    objectStarts.Add(reader.TokenStartIndex);
                    objectEmpty.Add(true);
                    if (path.Count < keys.Length && Matches(path, keys) && path.Count > bestDepth)
                    {
                        bestDepth = path.Count;
                        bestStart = reader.TokenStartIndex;
                        bestEmpty = true;
                    }
                    break;
                case JsonTokenType.EndObject:
                    if (path.Count == bestDepth && objectStarts[^1] == bestStart)
                        bestEmpty = objectEmpty[^1];
                    objectStarts.RemoveAt(objectStarts.Count - 1);
                    objectEmpty.RemoveAt(objectEmpty.Count - 1);
                    if (path.Count > 0) path.RemoveAt(path.Count - 1);
                    break;
                case JsonTokenType.StartArray:
                    reader.Skip();
                    break;
            }
            pending = null;
        }

        if (bestStart < 0)
            throw new InvalidDataException("the loot rules file has no top-level object.");

        // add the missing part just inside the deepest object on the path, indented like a child of it
        int open = (int)bestStart;
        string before = Encoding.UTF8.GetString(bytes, 0, open + 1);
        string after = Encoding.UTF8.GetString(bytes, open + 1, bytes.Length - open - 1);
        int lineStart = before.LastIndexOf('\n') + 1;
        string indent = new string(' ', LeadingSpaces(before[lineStart..]) + 2);
        string newline = text.Contains("\r\n") ? "\r\n" : "\n";
        string insert = Nested(keys[bestDepth..], literal, indent, newline);
        return before + newline + indent + insert + (bestEmpty ? "" : ",") + after;
    }

    private static int LeadingSpaces(string line) => line.Length - line.TrimStart(' ').Length;

    private static string Nested(string[] keys, string literal, string indent, string newline)
    {
        if (keys.Length == 1)
            return $"\"{keys[0]}\": {literal}";
        string inner = indent + "  ";
        return $"\"{keys[0]}\": {{" + newline + inner + Nested(keys[1..], literal, inner, newline) + newline + indent + "}";
    }

    private static bool Matches(List<string> path, string[] keys)
    {
        if (path.Count > keys.Length) return false;
        for (int i = 0; i < path.Count; i++)
            if (path[i] != keys[i]) return false;
        return true;
    }
}
