#nullable enable
using System.Data.SQLite;
using System.Globalization;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OfflineDaoc.Launcher;

/// <summary>DR-212: the Server settings page (ServerSettings, ServerSettingsControl).</summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class ServerSettingsTests
{
    private string _folder = null!, _database = null!;
    private bool _stopped;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    [SetUp] public void Setup()
    {
        _folder = Path.Combine(Path.GetTempPath(), "server-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _database = Path.Combine(_folder, "opendaoc.sqlite3.db");
        _stopped = true;
        // As the world database: Key is the primary key, matched without case. The release changed
        // mount_any_level_full_speed (Value True, DefaultValue False) and enable_pve_speed (false, lower case).
        Exec("""
            CREATE TABLE ServerProperty (Category TEXT NOT NULL DEFAULT '' COLLATE NOCASE, `Key` VARCHAR(255) NOT NULL DEFAULT '' COLLATE NOCASE,
                Description TEXT NOT NULL DEFAULT '' COLLATE NOCASE, DefaultValue TEXT NOT NULL DEFAULT '' COLLATE NOCASE,
                Value TEXT NOT NULL DEFAULT '' COLLATE NOCASE, LastTimeRowUpdated DATETIME NOT NULL DEFAULT '2000-01-01 00:00:00',
                ServerProperty_ID VARCHAR(255) DEFAULT NULL COLLATE NOCASE, PRIMARY KEY (`Key`));
            INSERT INTO ServerProperty VALUES ('server', 'disable_quit_timer', 'Allow players to log out without waiting?', 'False', 'False', '2000-01-01 00:00:00', 'c4842c82');
            INSERT INTO ServerProperty VALUES ('rates', 'mount_any_level_full_speed', 'mounts', 'False', 'True', '2000-01-01 00:00:00', '97986950');
            INSERT INTO ServerProperty VALUES ('server', 'enable_pve_speed', 'pve speed', 'false', 'false', '2000-01-01 00:00:00', NULL);
            INSERT INTO ServerProperty VALUES ('rates', 'rp_rate', 'rp', '1', '1', '2000-01-01 00:00:00', NULL);
            INSERT INTO ServerProperty VALUES ('rates', 'xp_rate', 'flat', '1', '10', '2000-01-01 00:00:00', NULL);
            """);
    }

    [TearDown] public void Cleanup()
    {
        SQLiteConnection.ClearAllPools();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private void Exec(string sql)
    {
        using var c = new SQLiteConnection($"Data Source={_database};Pooling=False");
        c.Open();
        using var command = c.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private Dictionary<string, (string Value, string Default, string? Id)> Rows()
    {
        using var c = new SQLiteConnection($"Data Source={_database};Pooling=False");
        c.Open();
        using var command = c.CreateCommand();
        command.CommandText = "SELECT `Key`, Value, DefaultValue, ServerProperty_ID FROM ServerProperty";
        using var reader = command.ExecuteReader();
        var rows = new Dictionary<string, (string, string, string?)>();
        while (reader.Read()) rows[reader.GetString(0)] = (reader.GetString(1), reader.GetString(2), reader.IsDBNull(3) ? null : reader.GetString(3));
        return rows;
    }

    private Dictionary<string, ServerSettingState> Load() => ServerSettings.Load(_database).ToDictionary(s => s.Definition.Key);

    [Test] public void TheIssuesSettingsAreOnThePage()
    {
        var keys = ServerSettings.All.Select(d => d.Key).ToArray();
        // DR-212 names the logout wait, keeping realm points and auto-selecting the style before in a chain.
        Assert.That(keys, Does.Contain("disable_quit_timer").And.Contain("auto_select_opening_style")
            .And.Contain("rp_rate").And.Contain("keep_rp_base"));
        Assert.That(keys, Is.Unique);
        // Kept on their own tabs, and the owner's cast pushback rule is not a switch here.
        Assert.That(keys, Has.None.AnyOf("xp_rate", "bot_xp_rate", "mana_regen_amount_modifier", "spell_damage_pushback"));
        Assert.That(ServerSettings.All.Select(d => d.Group).Distinct(), Is.EquivalentTo(ServerSettings.Groups));
        Assert.That(ServerSettings.All.All(d => d.Description.Length > 20 && d.Label.Length > 0), Is.True);
    }

    /// <summary>Keys, categories and defaults must be the server's (ServerProperties.cs), or the page shows the wrong state.</summary>
    [Test] public void KeysCategoriesAndDefaultsMatchTheServer()
    {
        string? dir = TestContext.CurrentContext.TestDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, "source/server/GameServer/serverproperty/ServerProperties.cs")))
            dir = Path.GetDirectoryName(dir);
        if (dir == null) Assert.Ignore("Server source not found beside the tests.");
        string source = File.ReadAllText(Path.Combine(dir!, "source/server/GameServer/serverproperty/ServerProperties.cs"));
        foreach (var definition in ServerSettings.All)
        {
            var match = Regex.Match(source, $"\\[ServerProperty\\(\"(\\w+)\", \"{definition.Key}\", \"(?:[^\"\\\\]|\\\\.)*\", ((?:\\([a-z]+\\))?[^)]*)\\)\\]");
            Assert.That(match.Success, Is.True, definition.Key + " is not a server setting");
            Assert.That(match.Groups[1].Value, Is.EqualTo(definition.Category), definition.Key + " category");
            string serverDefault = Regex.Replace(match.Groups[2].Value.Trim(), "^\\((short|byte)\\)", "");
            string expected = serverDefault switch
            {
                "true" => "True",
                "false" => "False",
                _ => double.Parse(serverDefault, CultureInfo.InvariantCulture).ToString("0.###", CultureInfo.InvariantCulture),
            };
            Assert.That(definition.ServerDefault, Is.EqualTo(expected), definition.Key + " default");
            Assert.That(definition.Kind == ServerSettingKind.Switch, Is.EqualTo(expected is "True" or "False"), definition.Key + " kind");
            Assert.That(ServerSettings.Normalize(definition, definition.ServerDefault, out _), Is.EqualTo(definition.ServerDefault),
                definition.Key + " default is inside the page's range");
        }
    }

    [Test] public void ValuesAreNormalizedAndChecked()
    {
        var quit = ServerSettings.Find("disable_quit_timer");
        Assert.That(ServerSettings.Normalize(quit, " true ", out _), Is.EqualTo("True"));
        Assert.That(ServerSettings.Normalize(quit, "yes", out string? error), Is.Null);
        Assert.That(error, Does.Contain("True or False"));
        var level = ServerSettings.Find("pve_exp_loss_level");
        Assert.That(ServerSettings.Normalize(level, "20", out _), Is.EqualTo("20"));
        Assert.That(ServerSettings.Normalize(level, "300", out _), Is.Null, "the server's byte would overflow");
        Assert.That(ServerSettings.Normalize(level, "2.5", out _), Is.Null);
        var rate = ServerSettings.Find("rp_rate");
        Assert.That(ServerSettings.Normalize(rate, "1.50", out _), Is.EqualTo("1.5"));
        Assert.That(ServerSettings.Normalize(rate, "1,5", out _), Is.Null, "the server reads en-US numbers");
        Assert.That(ServerSettings.Normalize(rate, "11", out _), Is.Null);
        Assert.That(ServerSettings.Normalize(rate, "NaN", out _), Is.Null);
    }

    [Test] public void LoadReadsTheWorldAndUsesTheServerDefaultForMissingRows()
    {
        var states = Load();
        Assert.That(states["mount_any_level_full_speed"].Value, Is.EqualTo("True"), "the release's value, not the row's DefaultValue");
        Assert.That(states["mount_any_level_full_speed"].Changed, Is.False, "what the world shipped with is not a change");
        Assert.That(states["enable_pve_speed"].Value, Is.EqualTo("False"));
        Assert.That(states["auto_select_opening_style"].Value, Is.EqualTo("False"), "no row: the server default");
        Assert.That(states["keep_rp_base"].Value, Is.EqualTo("4500"));
        Assert.That(states.Values.All(s => s.Problem is null), Is.True);
    }

    [Test] public void SaveWritesOnlyWhileStoppedAndRemembersTheShippedValue()
    {
        var wanted = new Dictionary<string, string> { ["disable_quit_timer"] = "True", ["mount_any_level_full_speed"] = "False", ["auto_select_opening_style"] = "True" };
        Assert.That(() => ServerSettings.Save(_database, wanted, () => false), Throws.InvalidOperationException.With.Message.Contains("Stop the server"));
        Assert.That(Rows()["disable_quit_timer"].Value, Is.EqualTo("False"));
        Assert.That(File.Exists(ServerSettings.ChangesPath(_database)), Is.False);

        ServerSettings.Save(_database, wanted, () => true);
        var rows = Rows();
        Assert.That(rows["disable_quit_timer"], Is.EqualTo(("True", "False", "c4842c82")), "an existing row keeps its id and default");
        Assert.That(rows["mount_any_level_full_speed"].Value, Is.EqualTo("False"));
        Assert.That(rows["auto_select_opening_style"].Value, Is.EqualTo("True"));
        Assert.That(rows["auto_select_opening_style"].Default, Is.EqualTo("False"), "a new row carries the server default");
        Assert.That(Guid.TryParse(rows["auto_select_opening_style"].Id, out _), Is.True, "a new row gets an id as the server's rows do");
        Assert.That(rows["xp_rate"].Value, Is.EqualTo("10"), "other settings are untouched");

        var states = Load();
        Assert.That(states["mount_any_level_full_speed"].Shipped, Is.EqualTo("True"));
        Assert.That(states["mount_any_level_full_speed"].Changed, Is.True);
        Assert.That(ServerSettings.ChangedLines(states.Values), Is.EquivalentTo(new[]
        {
            "disable_quit_timer = True (shipped False)",
            "auto_select_opening_style = True (shipped False)",
            "mount_any_level_full_speed = False (shipped True)",
        }));
        var file = JsonNode.Parse(File.ReadAllText(ServerSettings.ChangesPath(_database)))!;
        Assert.That(file["changes"]!.AsArray().Select(c => c!["key"]!.GetValue<string>()),
            Is.EquivalentTo(new[] { "disable_quit_timer", "auto_select_opening_style", "mount_any_level_full_speed" }));

        // A second change keeps the first shipped value; setting it back forgets it, and the file goes with the last one.
        ServerSettings.Save(_database, new Dictionary<string, string> { ["disable_quit_timer"] = "False", ["mount_any_level_full_speed"] = "True" }, () => true);
        Assert.That(Load()["mount_any_level_full_speed"].Changed, Is.False);
        Assert.That(ServerSettings.ChangedLines(Load().Values), Is.EqualTo(new[] { "auto_select_opening_style = True (shipped False)" }));
        ServerSettings.Save(_database, new Dictionary<string, string> { ["auto_select_opening_style"] = "False" }, () => true);
        Assert.That(File.Exists(ServerSettings.ChangesPath(_database)), Is.False);
    }

    [Test] public void InvalidValuesAndUnknownKeysAreRefusedBeforeAnythingIsWritten()
    {
        Assert.That(() => ServerSettings.Save(_database, new Dictionary<string, string> { ["disable_quit_timer"] = "True", ["rp_rate"] = "50" }, () => true),
            Throws.InvalidOperationException.With.Message.Contains("Realm point rate"));
        Assert.That(() => ServerSettings.Save(_database, new Dictionary<string, string> { ["xp_rate"] = "2" }, () => true),
            Throws.InvalidOperationException.With.Message.Contains("not a setting of this page"));
        Assert.That(Rows()["disable_quit_timer"].Value, Is.EqualTo("False"));
        Assert.That(Rows()["xp_rate"].Value, Is.EqualTo("10"));
    }

    [Test] public void AStoredValueTheServerCantReadIsReportedAndRepairedBySave()
    {
        Exec("UPDATE ServerProperty SET Value='maybe' WHERE `Key`='disable_quit_timer'");
        var state = Load()["disable_quit_timer"];
        Assert.That(state.Problem, Does.Contain("disable_quit_timer"));
        Assert.That(state.Value, Is.EqualTo("False"));

        var type = Assembly.Load("OfflineDAoC").GetType("OfflineDaoc.Launcher.ServerSettingsControl")!;
        using var panel = (Control)Activator.CreateInstance(type, _database, (Func<bool>)(() => _stopped))!;
        var save = (Button)type.GetField("_save", Hidden)!.GetValue(panel)!;
        Assert.That(save.Enabled, Is.True, "the bad row can be repaired");
        type.GetMethod("SaveSettings", Hidden)!.Invoke(panel, null);
        Assert.That(Rows()["disable_quit_timer"].Value, Is.EqualTo("False"));
        Assert.That(Load()["disable_quit_timer"].Problem, Is.Null);
    }

    [Test] public void ThePageEditsResetsAndSavesOnlyWhileTheServerIsStopped()
    {
        var type = Assembly.Load("OfflineDAoC").GetType("OfflineDaoc.Launcher.ServerSettingsControl")!;
        using var panel = (Control)Activator.CreateInstance(type, _database, (Func<bool>)(() => _stopped))!;
        var inputs = (Dictionary<string, Control>)type.GetField("_inputs", Hidden)!.GetValue(panel)!;
        var resets = (Dictionary<string, LinkLabel>)type.GetField("_resets", Hidden)!.GetValue(panel)!;
        var save = (Button)type.GetField("_save", Hidden)!.GetValue(panel)!;
        var resetAll = (Button)type.GetField("_resetAll", Hidden)!.GetValue(panel)!;
        void Call(string name) => type.GetMethod(name, Hidden | BindingFlags.Public)!.Invoke(panel, null);
        bool Unsaved() => (bool)type.GetProperty("HasUnsavedChanges")!.GetValue(panel)!;

        Assert.That(inputs.Keys, Is.EquivalentTo(ServerSettings.All.Select(d => d.Key)));
        Assert.That(((CheckBox)inputs["mount_any_level_full_speed"]).Checked, Is.True);
        Assert.That(Unsaved(), Is.False);
        Assert.That(save.Enabled, Is.False);

        var quit = (CheckBox)inputs["disable_quit_timer"];
        var rp = (NumericUpDown)inputs["rp_rate"];
        quit.Checked = true;
        rp.Value = 2.5m;
        Assert.That(Unsaved(), Is.True);
        Assert.That(resets["disable_quit_timer"].Visible, Is.True, "a value other than the shipped one can be reset");

        _stopped = false;
        Call("UpdateState");
        Assert.That(save.Enabled, Is.False, "no saving while the server runs");
        _stopped = true;
        Call("UpdateState");
        Assert.That(save.Enabled, Is.True);
        Call("SaveSettings");
        Assert.That((Rows()["disable_quit_timer"].Value, Rows()["rp_rate"].Value), Is.EqualTo(("True", "2.5")));
        Assert.That(Unsaved(), Is.False);
        Assert.That(resetAll.Enabled, Is.True);

        // RESET ALL brings back the shipped values; saving writes them and clears the changes file.
        typeof(Control).GetMethod("OnClick", Hidden)!.Invoke(resetAll, [EventArgs.Empty]);
        Assert.That((quit.Checked, rp.Value), Is.EqualTo((false, 1m)));
        Call("SaveSettings");
        Assert.That((Rows()["disable_quit_timer"].Value, Rows()["rp_rate"].Value), Is.EqualTo(("False", "1")));
        Assert.That(File.Exists(ServerSettings.ChangesPath(_database)), Is.False);
        Assert.That(resets.Values.Any(r => r.Visible), Is.False);
    }
}
