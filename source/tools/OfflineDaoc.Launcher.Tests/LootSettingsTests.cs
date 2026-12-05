#nullable enable
using System.Globalization;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;
using OfflineDaoc.Launcher;

/// <summary>DR-535 / DR-575: the Game page's loot drop rate and bonus line choices (LootSettings, LootSettingsControl).</summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public class LootSettingsTests
{
    private string _folder = null!, _path = null!;
    private bool _stopped;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    [SetUp] public void Setup()
    {
        _folder = Path.Combine(Path.GetTempPath(), "loot-settings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _path = Path.Combine(_folder, LootSettings.FileName);
        _stopped = true;
    }

    [TearDown] public void Cleanup()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private static string? RepoFile(string relative)
    {
        string? dir = TestContext.CurrentContext.TestDirectory;
        while (dir != null && !File.Exists(Path.Combine(dir, relative)))
            dir = Path.GetDirectoryName(dir);
        return dir == null ? null : Path.Combine(dir, relative);
    }

    private static LootRatePreset Rate(string id) => LootSettings.Rates.Single(p => p.Id == id);
    private static BonusLinesPreset Lines(int max) => LootSettings.Lines.Single(p => p.MaxLines == max);

    /// <summary>The launcher's defaults and keys are the server's (LootRules.cs), or "Live" would not be the real default.</summary>
    [Test] public void LiveAndStandardAreTheServersDefaults()
    {
        string? file = RepoFile("source/server/GameServer/gameutils/LootRules.cs");
        if (file == null) Assert.Ignore("Server source not found beside the tests.");
        string source = File.ReadAllText(file!);
        double Default(string property) => double.Parse(
            Regex.Match(source, $@"public (?:double|int|bool) {property} \{{ get; init; \}} = ([0-9.]+);").Groups[1].Value, CultureInfo.InvariantCulture);

        Assert.That(Default("ChanceMultiplier"), Is.EqualTo(LootSettings.DefaultChanceMultiplier));
        Assert.That(Default("MaxMultiplier"), Is.EqualTo(LootSettings.DefaultXpMax));
        Assert.That(Default("MaxBonusLines"), Is.EqualTo(LootSettings.DefaultMaxBonusLines));
        Assert.That(LootSettings.LiveRate.ChanceMultiplier, Is.EqualTo(LootSettings.DefaultChanceMultiplier));
        Assert.That(LootSettings.LiveRate.XpLink, Is.EqualTo(LootSettings.DefaultXpLink));
        Assert.That(LootSettings.LiveRate.XpMax, Is.EqualTo(LootSettings.DefaultXpMax));
        Assert.That(LootSettings.StandardLines.MaxLines, Is.EqualTo(LootSettings.DefaultMaxBonusLines));
        Assert.That(LootSettings.Lines.Max(l => l.MaxLines), Is.LessThanOrEqualTo(10), "the server refuses more than 10");
        Assert.That(LootSettings.Rates.Select(r => r.Label), Is.EqualTo(new[] { "Live", "1×", "2×", "5×", "10×" }));
        Assert.That(LootSettings.Rates.Skip(1).Select(r => r.ChanceMultiplier / LootSettings.LiveRate.ChanceMultiplier),
            Is.EqualTo(new[] { 1.0, 2.0, 5.0, 10.0 }).Within(1e-9), "Nx is N times the Live chance");
        Assert.That(LootSettings.Rates.All(r => r.Description.Contains('%')), Is.True, "every choice says its chance in plain numbers");
    }

    [Test] public void AMissingFileIsTheDefaults()
    {
        var state = LootSettings.Load(_path);
        Assert.That(state.FileExists, Is.False);
        Assert.That(state.Rate, Is.SameAs(LootSettings.LiveRate));
        Assert.That(state.Lines, Is.SameAs(LootSettings.StandardLines));
    }

    /// <summary>The installed file spells out every value with comments: only the launcher's values change.</summary>
    [Test] public void SavingEditsTheExampleFileInPlace()
    {
        string? example = RepoFile("docs/loot-rules.example.json");
        if (example == null) Assert.Ignore("docs/loot-rules.example.json not found.");
        File.Copy(example!, _path);
        string[] before = File.ReadAllLines(_path);

        LootSettings.Save(_path, Rate("10x"), Lines(10), () => _stopped);

        string[] after = File.ReadAllLines(_path);
        Assert.That(after.Length, Is.EqualTo(before.Length), "nothing added: every value was already there");
        var changed = before.Zip(after).Where(pair => pair.First != pair.Second).Select(pair => pair.Second.Trim()).ToArray();
        Assert.That(changed, Is.EquivalentTo(new[] { "\"ChanceMultiplier\": 3.5,", "\"MaxBonusLines\": 10,", "\"Enabled\": false,", }),
            "the random item XP cap was already 1.5; coin's XP block is left alone");
        var state = LootSettings.Load(_path);
        Assert.That(state.Rate, Is.SameAs(Rate("10x")));
        Assert.That(state.Lines, Is.SameAs(Lines(10)));
        using var document = JsonDocument.Parse(File.ReadAllText(_path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        Assert.That(document.RootElement.GetProperty("Coin").GetProperty("XpRate").GetProperty("Enabled").GetBoolean(), Is.True);
        Assert.That(document.RootElement.GetProperty("Coin").GetProperty("XpRate").GetProperty("MaxMultiplier").GetDouble(), Is.EqualTo(3.0));
    }

    /// <summary>An install from before DR-535 has the old values written out (0.5, XP link up to 3x): it shows as custom.</summary>
    [Test] public void AnOldInstallShowsCustomAndLiveSetsOptionB()
    {
        File.WriteAllText(_path, """
            // old install
            {
              "Version": 1,
              "RandomItems": {
                "ChanceMultiplier": 0.5,
                "XpRate": { "Enabled": true, "Exponent": 0.4, "MinMultiplier": 0.5, "MaxMultiplier": 3.0 }
              },
              "Coin": { "XpRate": { "Enabled": true, "MaxMultiplier": 3.0 } }
            }
            """);
        var old = LootSettings.Load(_path);
        Assert.That(old.Rate, Is.Null);
        Assert.That(LootSettings.DescribeCustom(old), Does.Contain("before DR-535"));

        LootSettings.Save(_path, LootSettings.LiveRate, LootSettings.StandardLines, () => _stopped);

        var now = LootSettings.Load(_path);
        Assert.That(now.Rate, Is.SameAs(LootSettings.LiveRate));
        Assert.That(now.ChanceMultiplier, Is.EqualTo(0.35));
        Assert.That(now.XpMax, Is.EqualTo(1.5));
        Assert.That(File.ReadAllText(_path), Does.Contain("// old install"));
    }

    [Test] public void MissingValuesAndObjectsAreAdded()
    {
        File.WriteAllText(_path, "{\n  \"Version\": 1,\n  \"RandomItems\": {\n    \"BaseChance\": 14\n  }\n}\n");
        LootSettings.Save(_path, Rate("2x"), Lines(8), () => _stopped);

        var state = LootSettings.Load(_path);
        Assert.That(state.Rate, Is.SameAs(Rate("2x")));
        Assert.That(state.Lines, Is.SameAs(Lines(8)));
        using var document = JsonDocument.Parse(File.ReadAllText(_path));   // plain JSON still, no trailing comma
        Assert.That(document.RootElement.GetProperty("RandomItems").GetProperty("BaseChance").GetInt32(), Is.EqualTo(14));
    }

    [Test] public void AMissingFileIsCreatedWithOnlyTheLaunchersValues()
    {
        LootSettings.Save(_path, Rate("5x"), LootSettings.StandardLines, () => _stopped);
        var state = LootSettings.Load(_path);
        Assert.That(state.Rate, Is.SameAs(Rate("5x")));
        using var document = JsonDocument.Parse(File.ReadAllText(_path), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip });
        Assert.That(document.RootElement.GetProperty("Version").GetInt32(), Is.EqualTo(1));
        Assert.That(document.RootElement.GetProperty("RandomItems").EnumerateObject().Select(p => p.Name),
            Is.EquivalentTo(new[] { "ChanceMultiplier", "MaxBonusLines", "XpRate" }));
    }

    [Test] public void NothingIsWrittenWhileTheServerRuns()
    {
        _stopped = false;
        Assert.Throws<InvalidOperationException>(() => LootSettings.Save(_path, Rate("2x"), LootSettings.StandardLines, () => _stopped));
        Assert.That(File.Exists(_path), Is.False);
    }

    [Test] public void AFileThatDoesNotParseIsLeftAlone()
    {
        File.WriteAllText(_path, "{ \"RandomItems\": { \"ChanceMultiplier\": ");
        Assert.That(() => LootSettings.Save(_path, Rate("2x"), LootSettings.StandardLines, () => _stopped), Throws.InstanceOf<JsonException>());
        Assert.That(File.ReadAllText(_path), Is.EqualTo("{ \"RandomItems\": { \"ChanceMultiplier\": "));
    }

    [Test] public void TheCardSavesAChoiceAndResetGoesBackToLive()
    {
        var type = Assembly.Load("OfflineDAoC").GetType("OfflineDaoc.Launcher.LootSettingsControl")!;
        using var card = (Control)Activator.CreateInstance(type, _path, (Func<bool>)(() => _stopped))!;
        var rate = (ComboBox)type.GetField("_rate", Hidden)!.GetValue(card)!;
        var lines = (ComboBox)type.GetField("_lines", Hidden)!.GetValue(card)!;
        var reset = (LinkLabel)type.GetField("_rateReset", Hidden)!.GetValue(card)!;
        string Status() => (string)type.GetProperty("StatusText", Hidden)!.GetValue(card)!;
        Assert.That(rate.SelectedItem, Is.SameAs(LootSettings.LiveRate));
        Assert.That(reset.Visible, Is.False);

        rate.SelectedItem = Rate("5x");
        Assert.That(LootSettings.Load(_path).Rate, Is.SameAs(Rate("5x")));
        Assert.That(Status(), Does.StartWith("SAVED"));
        Assert.That(reset.Visible, Is.True);

        lines.SelectedItem = Lines(8);
        Assert.That(LootSettings.Load(_path).Lines, Is.SameAs(Lines(8)));
        Assert.That(LootSettings.Load(_path).Rate, Is.SameAs(Rate("5x")), "the other row keeps its choice");

        typeof(LinkLabel).GetMethod("OnLinkClicked", Hidden)!.Invoke(reset, [new LinkLabelLinkClickedEventArgs(reset.Links[0])]);
        Assert.That(LootSettings.Load(_path).Rate, Is.SameAs(LootSettings.LiveRate));

        _stopped = false;
        type.GetMethod("UpdateState", Hidden)!.Invoke(card, null);
        Assert.That(rate.Enabled, Is.False, "locked while the server runs");
    }
}
