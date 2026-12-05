using System.Data.SQLite;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OfflineDaoc.Launcher;

public enum ServerSettingKind { Switch, Whole, Rate }

/// <summary>
/// One server property the Server settings page shows. Key, category and default are the server's own
/// (ServerProperties.cs; a test checks them against the source). Min and max are what the page lets a player pick.
/// </summary>
public sealed record ServerSettingDefinition(
    string Key, string Category, string Group, string Label, ServerSettingKind Kind, string ServerDefault,
    double Min, double Max, string Description);

/// <summary>A setting as the world stores it now, and as it was before the launcher first changed it.</summary>
public sealed record ServerSettingState(ServerSettingDefinition Definition, string Value, string Shipped, string? Problem)
{
    public bool Changed => Value != Shipped;
}

/// <summary>
/// DR-212: player-facing server properties (logout wait, style chains, realm points, rates, travel) for the
/// launcher's Server settings page. They are rows of the world database's ServerProperty table, which the server
/// reads at startup; the launcher writes them the way the Game and Living Server tabs do: only while the server is
/// stopped, in one transaction, read back afterwards.
///
/// The first time the launcher changes a setting it remembers the value the world had (its "shipped" value: the
/// release's choice, which can differ from the server's code default) in <see cref="ChangesFileName"/> beside the
/// database. Reset puts that value back. The file also lists every setting changed here, for bug reports.
/// </summary>
public static class ServerSettings
{
    public const string ChangesFileName = "server-settings-changes.json";

    public static readonly string[] Groups =
    [
        "LOGGING OUT AND DYING",
        "COMBAT STYLES",
        "REALM POINTS",
        "EXPERIENCE, COIN AND CRAFTING",
        "TRAVEL AND REGENERATION",
    ];

    // Not here on purpose: xp_rate and bot_xp_rate (Game tab), mana regeneration (Living Server tab), and
    // spell_damage_pushback (owner rule: damage pushes casts back, never interrupts).
    public static readonly ServerSettingDefinition[] All =
    [
        new("disable_quit_timer", "server", Groups[0], "Log out at once", ServerSettingKind.Switch, "False", 0, 1,
            "Out of combat, /quit leaves at once instead of after the 20-second countdown. In combat the countdown still runs. Your character is saved either way."),
        new("pve_exp_loss_level", "pve", Groups[0], "Experience loss from level", ServerSettingKind.Whole, "6", 1, 51,
            "Characters killed by monsters lose experience from this level on. 51: never."),
        new("pve_con_loss_level", "pve", Groups[0], "Constitution loss from level", ServerSettingKind.Whole, "6", 1, 51,
            "Characters killed by monsters lose constitution from this level on. 51: never."),
        new("free_respec", "server", Groups[0], "Free respecs", ServerSettingKind.Switch, "False", 0, 1,
            "/respec whenever you like, at level 50 too, without respec stones."),

        new("auto_select_opening_style", "controls_automation", Groups[1], "Fire the chain's opener", ServerSettingKind.Switch, "False", 0, 1,
            "Use a chain style before its opening has happened and you fire the style before it in the chain instead (back to the start of the chain). Not positional styles."),
        new("allow_auto_backup_styles", "controls_automation", Groups[1], "/backupstyle", ServerSettingKind.Switch, "False", 0, 1,
            "/backupstyle set picks a style that fires by itself when your chosen style can't."),
        new("allow_non_anytime_backup_styles", "controls_automation", Groups[1], "Any style as backup", ServerSettingKind.Switch, "False", 0, 1,
            "With /backupstyle on: the backup may be any style, not only one usable at any time."),

        new("rp_rate", "rates", Groups[2], "Realm point rate", ServerSettingKind.Rate, "1", 0, 10,
            "Multiplies the realm points everyone earns. 1 is live."),
        new("bp_rate", "rates", Groups[2], "Bounty point rate", ServerSettingKind.Rate, "1", 0, 10,
            "Multiplies the bounty points everyone earns. 1 is live."),
        new("rp_worth_seconds", "rates", Groups[2], "Worth realm points again after", ServerSettingKind.Whole, "300", 0, 3600,
            "Seconds after a resurrected player or gamebot died before killing it again pays realm points."),
        new("keep_rp_base", "keeps", Groups[2], "Realm points for a keep", ServerSettingKind.Whole, "4500", 0, 100000,
            "Realm points a keep is worth when your realm takes it, shared by those who helped."),
        new("tower_rp_base", "keeps", Groups[2], "Realm points for a tower", ServerSettingKind.Whole, "500", 0, 100000,
            "Realm points a tower is worth when your realm takes it, shared by those who helped."),

        new("rvr_zones_xp_rate", "rates", Groups[3], "Extra XP in RvR zones", ServerSettingKind.Rate, "1", 0, 10,
            "Multiplies experience in battlegrounds, the frontiers and Darkness Falls, on top of the XP rate."),
        new("cl_xp_rate", "rates", Groups[3], "Champion level XP rate", ServerSettingKind.Rate, "1", 0, 10,
            "Multiplies champion experience. 0 turns champion experience off."),
        new("ml_xp_rate", "rates", Groups[3], "Master level XP rate", ServerSettingKind.Rate, "1", 0, 10,
            "Master level experience from level-50 kills. 0 leaves the Atlantis trials as the only road."),
        new("money_drop", "rates", Groups[3], "Coin drops", ServerSettingKind.Rate, "1", 0, 10,
            "Multiplies the coin monsters drop."),
        new("crafting_speed", "craft", Groups[3], "Crafting speed", ServerSettingKind.Rate, "1", 0.25, 10,
            "2 crafts twice as fast. For you and crafting gamebots alike."),

        new("player_run_speed_percent", "server", Groups[4], "Run speed", ServerSettingKind.Whole, "100", 50, 300,
            "Base run speed of players and their companions, in percent. Buffs, sprint and mounts add on top."),
        new("enable_pve_speed", "server", Groups[4], "Faster outside combat", ServerSettingKind.Switch, "True", 0, 1,
            "25% faster running when not in combat and not in an RvR zone."),
        new("mount_any_level_full_speed", "rates", Groups[4], "Full-speed mounts", ServerSettingKind.Switch, "False", 0, 1,
            "Personal mounts ride at the level 35+ speed at any level and also work in RvR zones."),
        new("enable_encumberance_speed_loss", "server", Groups[4], "Slow when overloaded", ServerSettingKind.Switch, "True", 0, 1,
            "Carrying more than you can slows you down."),
        new("health_regen_amount_modifier", "rates", Groups[4], "Health regeneration", ServerSettingKind.Rate, "1", 0.25, 10,
            "Multiplies health regeneration for players and gamebots."),
        new("endurance_regen_amount_modifier", "rates", Groups[4], "Endurance regeneration", ServerSettingKind.Rate, "1", 0.25, 10,
            "Multiplies endurance regeneration for players and gamebots."),
    ];

    public static ServerSettingDefinition Find(string key) => All.Single(d => d.Key == key);

    /// <summary>The value as the server stores it (True/False, whole number, plain decimal), or null with an error.</summary>
    public static string? Normalize(ServerSettingDefinition definition, string? text, out string? error)
    {
        error = null;
        text = text?.Trim() ?? "";
        switch (definition.Kind)
        {
            case ServerSettingKind.Switch:
                if (bool.TryParse(text, out bool flag)) return flag ? "True" : "False";
                error = $"\"{text}\" is not True or False";
                return null;
            case ServerSettingKind.Whole:
                if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long whole))
                {
                    error = $"\"{text}\" is not a whole number";
                    return null;
                }
                if (whole < definition.Min || whole > definition.Max)
                {
                    error = $"{whole} is outside {Show(definition.Min)} to {Show(definition.Max)}";
                    return null;
                }
                return whole.ToString(CultureInfo.InvariantCulture);
            default:
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double rate) || double.IsNaN(rate) || double.IsInfinity(rate))
                {
                    error = $"\"{text}\" is not a number";
                    return null;
                }
                if (rate < definition.Min || rate > definition.Max)
                {
                    error = $"{Show(rate)} is outside {Show(definition.Min)} to {Show(definition.Max)}";
                    return null;
                }
                return Show(Math.Round(rate, 3, MidpointRounding.AwayFromZero));
        }
    }

    private static string Show(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    public static string ChangesPath(string database) => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(database))!, ChangesFileName);

    /// <summary>
    /// Every setting as the world stores it. A missing row reads as the server default (the server writes that row
    /// at its next start). A row the page can't use (not a value, or outside the page's range) is reported, shown as
    /// the server default, and rewritten by the next save.
    /// </summary>
    public static IReadOnlyList<ServerSettingState> Load(string database)
    {
        if (!File.Exists(database)) throw new InvalidOperationException("The world database is missing: " + database);
        Dictionary<string, string?> stored;
        using (var connection = Open(database, readOnly: true))
            stored = ReadStored(connection);
        var shipped = ReadChanges(database);
        var states = new List<ServerSettingState>();
        foreach (var definition in All)
        {
            string value = definition.ServerDefault;
            string? problem = null;
            if (stored.TryGetValue(definition.Key, out string? text) && text is not null)
            {
                if (Normalize(definition, text, out string? error) is { } normalized) value = normalized;
                else problem = $"{definition.Key} = {error}. SAVE writes {definition.ServerDefault}.";
            }
            string original = shipped.TryGetValue(definition.Key, out var remembered)
                ? Normalize(definition, remembered, out _) ?? value
                : value;
            states.Add(new ServerSettingState(definition, value, original, problem));
        }
        return states;
    }

    /// <summary>
    /// Writes <paramref name="wanted"/> (key to value; values are normalized and checked first) in one transaction,
    /// only while the server is stopped, reads the rows back, and keeps the changes file up to date: a setting's
    /// shipped value is remembered the first time it changes here and forgotten when it is set back to it.
    /// </summary>
    public static void Save(string database, IReadOnlyDictionary<string, string> wanted, Func<bool> serverStopped)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, raw) in wanted)
        {
            var definition = All.FirstOrDefault(d => d.Key == key)
                ?? throw new InvalidOperationException(key + " is not a setting of this page.");
            values[key] = Normalize(definition, raw, out string? error)
                ?? throw new InvalidOperationException($"{definition.Label}: {error}.");
        }
        if (values.Count == 0) return;
        if (!serverStopped()) throw new InvalidOperationException("Stop the server first. Settings can only change while it is stopped.");
        if (!File.Exists(database)) throw new InvalidOperationException("The world database is missing: " + database);

        var before = Load(database).ToDictionary(s => s.Definition.Key, StringComparer.Ordinal);
        var shipped = ReadChanges(database);
        foreach (var (key, value) in values)
        {
            if (!shipped.ContainsKey(key)) shipped[key] = before[key].Value;
            if (shipped[key] == value) shipped.Remove(key);
        }
        string changesPath = ChangesPath(database);
        string? oldChanges = File.Exists(changesPath) ? File.ReadAllText(changesPath) : null;
        // The changes file first: if it can't be written nothing is changed, so a reset never loses its value.
        WriteChanges(database, shipped, values);
        try
        {
            using var connection = Open(database, readOnly: false);
            using (var transaction = connection.BeginTransaction())
            {
                string updated = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                foreach (var (key, value) in values)
                {
                    var definition = Find(key);
                    using var command = connection.CreateCommand();
                    command.Transaction = transaction;
                    // A new row looks like one the server writes (a GUID id, the code default); an existing row keeps
                    // its own id, description and default.
                    command.CommandText = """
                        INSERT INTO ServerProperty (Category, `Key`, Description, DefaultValue, Value, LastTimeRowUpdated, ServerProperty_ID)
                        VALUES (@category, @key, @description, @default, @value, @updated, @id)
                        ON CONFLICT(`Key`) DO UPDATE SET Value=excluded.Value, LastTimeRowUpdated=excluded.LastTimeRowUpdated
                        """;
                    command.Parameters.AddWithValue("@category", definition.Category);
                    command.Parameters.AddWithValue("@key", key);
                    command.Parameters.AddWithValue("@description", definition.Description);
                    command.Parameters.AddWithValue("@default", definition.ServerDefault);
                    command.Parameters.AddWithValue("@value", value);
                    command.Parameters.AddWithValue("@updated", updated);
                    command.Parameters.AddWithValue("@id", Guid.NewGuid().ToString());
                    command.ExecuteNonQuery();
                }
                transaction.Commit();
            }
            var after = ReadStored(connection);
            foreach (var (key, value) in values)
            {
                if ((after.GetValueOrDefault(key) ?? "") != value)
                    throw new InvalidOperationException($"{key} reads back as \"{after.GetValueOrDefault(key)}\", not \"{value}\".");
            }
        }
        catch
        {
            try
            {
                if (oldChanges is null) File.Delete(changesPath);
                else File.WriteAllText(changesPath, oldChanges);
            }
            catch (IOException) { }
            throw;
        }
    }

    /// <summary>One line per setting changed from its shipped value, for status lines and bug reports.</summary>
    public static IReadOnlyList<string> ChangedLines(IEnumerable<ServerSettingState> states) =>
        states.Where(s => s.Changed).Select(s => $"{s.Definition.Key} = {s.Value} (shipped {s.Shipped})").ToList();

    private static Dictionary<string, string> ReadChanges(string database)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        string path = ChangesPath(database);
        if (!File.Exists(path)) return result;
        try
        {
            if (JsonNode.Parse(File.ReadAllText(path))?["changes"] is JsonArray changes)
            {
                foreach (var change in changes.OfType<JsonObject>())
                {
                    if (change["key"]?.GetValue<string>() is { } key && change["shipped"]?.GetValue<string>() is { } shipped)
                        result[key] = shipped;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            throw new InvalidOperationException($"{ChangesFileName} can't be read ({ex.Message}). Fix or delete it, then try again.");
        }
        return result;
    }

    private static void WriteChanges(string database, Dictionary<string, string> shipped, Dictionary<string, string> newValues)
    {
        string path = ChangesPath(database);
        Dictionary<string, string?> current;
        using (var connection = Open(database, readOnly: true))
            current = ReadStored(connection);
        var changes = new JsonArray();
        foreach (var definition in All.Where(d => shipped.ContainsKey(d.Key)))
        {
            string value = newValues.TryGetValue(definition.Key, out var v) ? v
                : Normalize(definition, current.GetValueOrDefault(definition.Key) ?? definition.ServerDefault, out _) ?? definition.ServerDefault;
            changes.Add(new JsonObject
            {
                ["key"] = definition.Key,
                ["label"] = definition.Label,
                ["shipped"] = shipped[definition.Key],
                ["value"] = value,
                ["serverDefault"] = definition.ServerDefault,
            });
        }
        if (changes.Count == 0)
        {
            if (File.Exists(path)) File.Delete(path);
            return;
        }
        var document = new JsonObject
        {
            ["note"] = "Server settings changed in the launcher's Server settings page. \"shipped\" is the value the world had before; Reset puts it back. Attach this file to bug reports.",
            ["updated"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            ["changes"] = changes,
        };
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, document.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, path, overwrite: true);
    }

    private static SQLiteConnection Open(string database, bool readOnly)
    {
        var builder = new SQLiteConnectionStringBuilder { DataSource = database, Pooling = false, DefaultTimeout = 10, ReadOnly = readOnly };
        var connection = new SQLiteConnection(builder.ConnectionString);
        connection.Open();
        return connection;
    }

    private static Dictionary<string, string?> ReadStored(SQLiteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT `Key`, Value FROM ServerProperty WHERE `Key` IN ({string.Join(",", All.Select((_, i) => "@k" + i))})";
        for (int i = 0; i < All.Length; i++) command.Parameters.AddWithValue("@k" + i, All[i].Key);
        // Keys are matched without case, as the server does (the column is COLLATE NOCASE).
        var stored = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        using var reader = command.ExecuteReader();
        while (reader.Read()) stored[reader.GetString(0)] = reader.IsDBNull(1) ? null : reader.GetString(1);
        return stored;
    }
}
