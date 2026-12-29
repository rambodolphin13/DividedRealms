using System.Net;
using System.Reflection;
using NUnit.Framework;

namespace OfflineDaoc.Launcher.Tests;

/// <summary>The settings action bar, the Play page's words and the actions that are off when they can't work.</summary>
[TestFixture, NonParallelizable, Apartment(ApartmentState.STA)]
public sealed class LauncherLayoutFixTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Assembly Launcher = Assembly.Load("OfflineDAoC");
    private static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Hidden)!.GetValue(owner)!;

    [Test] public void AnEmptyInviteCodeSaysWhatToPaste()
    {
        Assert.That(JoinFriend.TryParseTarget("  ", 10300, out IReadOnlyList<IPAddress> hosts, out string error), Is.False);
        Assert.That(hosts, Is.Empty);
        Assert.That(error, Does.StartWith("Paste the invite code"));
    }

    [Test] public void TheActionBarGrowsToShowTheWholeMessage()
    {
        using var bar = (UserControl)Activator.CreateInstance(Launcher.GetType("OfflineDaoc.Launcher.SettingsActionBar")!, nonPublic: true)!;
        bar.Width = 700;
        var message = (Label)bar.GetType().GetProperty("Message")!.GetValue(bar)!;
        message.Text = "Short.";
        int oneLine = bar.Height;
        message.Text = string.Concat(Enumerable.Repeat("A long message that has to wrap onto more lines. ", 12));
        Assert.That(bar.Height, Is.GreaterThan(oneLine));
        int needed = TextRenderer.MeasureText(message.Text, message.Font, new Size(message.Width, int.MaxValue), TextFormatFlags.WordBreak).Height;
        Assert.That(message.Height, Is.GreaterThanOrEqualTo(needed), "the label must be tall enough for every line");
    }

    [Test] public void ServerSettingsWithoutADatabaseSayWhereTheyLookedAndCannotSave()
    {
        string database = Path.Combine(Path.GetTempPath(), "dr-missing-" + Guid.NewGuid().ToString("N"), "data", "opendaoc.sqlite3.db");
        using var page = (Control)Activator.CreateInstance(Launcher.GetType("OfflineDaoc.Launcher.ServerSettingsControl")!, database, (Func<bool>)(() => true))!;
        Assert.That(Field<Label>(page, "_status").Text, Does.StartWith("CAN'T SAVE: the world database"));
        Assert.That(Field<Label>(page, "_status").AccessibleDescription, Does.Contain(database), "the full path is on hover and for screen readers");
        Assert.That(Field<Button>(page, "_save").Enabled, Is.False);
    }

    [Test] public void PlayStaysPlayWhenNoWorldIsSetUp()
    {
        Type mainForm = Launcher.GetType("OfflineDaoc.Launcher.MainForm")!;
        using var form = (Form)Activator.CreateInstance(mainForm)!;
        Field<Button>(form, "_startButton").Enabled = false;
        Field<Button>(form, "_playButton").Enabled = false;
        Field<Label>(form, "_serverState").Text = "NOT SET UP";
        mainForm.GetMethod("UpdateHome", Hidden)!.Invoke(form, null);
        Assert.That(Field<Button>(form, "_homePlay").Text, Is.EqualTo("PLAY"));
        Assert.That(Field<Label>(form, "_homeText").Text, Does.Contain("Unpack a Divided Realms release"));
        // UiScale and Windows cap the minimum to the screen (a 1024 px CI screen gave 1022), so allow a margin there.
        int screen = Screen.FromControl(form).WorkingArea.Width;
        Assert.That(form.MinimumSize.Width, Is.GreaterThanOrEqualTo(Math.Min(1100, screen - 32)));
    }

    [Test] public void DeleteAllRecordsIsOffUntilThereAreRecords()
    {
        Type type = Launcher.GetType("OfflineDaoc.Launcher.RealmEventRecordsControl")!;
        ConstructorInfo constructor = type.GetConstructor(Hidden, [typeof(Func<string>)])!;
        Func<string> locate = () => Path.Combine(Path.GetTempPath(), "dr-none-" + Guid.NewGuid().ToString("N"));
        using var records = (Control)constructor.Invoke([locate]);
        Assert.That(Field<Button>(records, "_deleteAll").Enabled, Is.False);
    }
}
