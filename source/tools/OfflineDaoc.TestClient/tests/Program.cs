using System.Text.Json;
using System.Text.Json.Nodes;
using OfflineDaoc.TestClient;

int checks = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    checks++;
}

var journal = new EventJournal(capacity: 4, actionLimit: 510);
journal.BeginAction();
journal.Record(1, "message", new { text = "Early failure" });
for (int i = 2; i <= 448; i++)
    journal.Record(i, "combat", new Dictionary<string, object> { ["attacker"] = 88, ["defender"] = 99, ["health"] = 50 });
var batch = journal.Read(0);
var page = JsonSerializer.SerializeToNode(batch.Render(false));
Check(page["events"].AsArray().Count == 200 && (bool)page["more"] && (long)page["cursor"] == 200, "first interactive page");
Check(batch.Events.Count == 448 && batch.Dropped == 0, "full action retained");
Check(JsonSerializer.Serialize(batch.Render(true)).Contains("Early failure"), "assertions use full history");
journal.Record(449, "message", new { text = "Next action" });
var page2 = journal.Read((long)page["cursor"], until: (long)page["until"]);
Check(page2.Events.Count == 248 && page2.Events.First().Seq == 201 && page2.Events.Last().Seq == 448, "stable continuation");
Check(journal.Read(0, new HashSet<string> { "message" }).Events.Count == 2, "filtered events");
journal.BeginAction();
Check(journal.Read(0).Dropped == 445, "missing history explicitly signalled");
Check(journal.Read(449).Events.Count == 0, "no prior action leakage");
Check(!journal.Read(0).DeathOf(99, 88).Dead, "lost target cannot pass kill");
journal.Record(450, "combat", new Dictionary<string, object> { ["attacker"] = 88, ["defender"] = 99, ["health"] = 0 });
Check(journal.Read(449).DeathOf(99, 88) == (true, true, 450L), "matching final NPC combat packet");
Check(!journal.Read(449).DeathOf(55, 88).Dead && !journal.Read(449).DeathOf(99, 11).ByPlayer, "no credit for another target or attacker");
journal.Record(451, "death", new Dictionary<string, object> { ["killer"] = 88, ["oid"] = 77 });
Check(journal.Read(450).DeathOf(77, 88).ByPlayer, "explicit death event");

// DR-719: with the default size a long run (several actions, 60,000 events) is still read whole from cursor 0.
var longRun = new EventJournal();
longRun.Record(1, "message", new { text = "Trial begins" });
for (int action = 0; action < 6; action++)
{
    longRun.BeginAction();
    for (int i = 0; i < 10_000; i++)
        longRun.Record(i, "combat", new Dictionary<string, object> { ["attacker"] = 1, ["defender"] = 2, ["health"] = 50 });
}
var whole = longRun.Read(0, new HashSet<string> { "message" });
Check(whole.Dropped == 0 && whole.Events.Count == 1, "a long run keeps its first message");

string root = Directory.CreateTempSubdirectory("tester-fixture-").FullName;
try
{
    var scenario = JsonNode.Parse("""
        {"name":"battle", "steps":[
          {"tool":"command","expect":["buffed"],"issues":["DR-577"]},
          {"tool":"command","expect":["wave"],"issues":["DR-609"]},
          {"tool":"command","expect":["attack started"],"required":true,"blocked_if":["your realm must own this keep"],"issues":["DR-576"]},
          {"tool":"command","expect":["attack stopped"],"issues":["DR-576"]}
        ]}
        """).AsObject();
    string path = Path.Combine(root, "report.json");
    int called = 0;
    string[] replies = ["buffed", "wave", "your realm must own this keep"];
    int code = ScenarioRunner.Run(scenario, "fixture", "abc123", 123, (_, _) =>
    {
        var previous = JsonNode.Parse(File.ReadAllText(path));
        Check(previous["steps"].AsArray().Count == called, "checkpoint before next call");
        return new ToolReply(true, replies[called++]);
    }, false, path);
    var report = JsonNode.Parse(File.ReadAllText(path));
    Check(code == 1 && called == 3 && (string)report["server_build"] == "abc123", "required step stops execution");
    var outcomes = report["steps"].AsArray();
    Check(outcomes.Select(s => (string)s["status"]).SequenceEqual(["pass", "pass", "blocked", "blocked"]), "independent results and blocked remainder");
    Check((int)outcomes[2]["step"] == 3 && (string)outcomes[2]["issues"][0] == "DR-576" &&
        outcomes[2]["detail"].ToString().Contains("own this keep"), "report preserves reason and issue IDs");

    // DR-720: any_of passes when one alternative has all its expect and none of its forbid.
    scenario = JsonNode.Parse("""
        {"steps":[
          {"tool":"fight","expect":["killed"],"any_of":[{"expect":["get 1125"],"forbid":["outnumbered"]},{"expect":["get 1237","(+10%)"]}]},
          {"tool":"fight","expect":["killed"],"any_of":[{"expect":["get 1125"],"forbid":["outnumbered"]},{"expect":["get 1237","(+10%)"]}]},
          {"tool":"fight","expect":["killed"],"any_of":[{"expect":["get 1125"],"forbid":["outnumbered"]},{"expect":["get 1237","(+10%)"]}]}
        ]}
        """).AsObject();
    Queue<ToolReply> anyOf = new([new(true, "killed, get 1125"), new(true, "killed, outnumbered (+10%), get 1237"), new(true, "killed, outnumbered (+25%), get 1125")]);
    ScenarioRunner.Run(scenario, "fixture", "abc123", 123, (_, _) => anyOf.Dequeue(), false, path);
    var anyOfSteps = JsonNode.Parse(File.ReadAllText(path))["steps"].AsArray();
    Check(anyOfSteps.Select(s => (string)s["status"]).SequenceEqual(["pass", "pass", "fail"]) &&
        anyOfSteps[2]["detail"].ToString().Contains("no any_of alternative"), "any_of alternatives");

    scenario = JsonNode.Parse("""
        {"steps":[{"tool":"fight","forbid":["Early failure"]},{"tool":"wait","expect":["success"]},{"tool":"fight","optional":true}]}
        """).AsObject();
    Queue<ToolReply> results = new([new(true, JsonSerializer.Serialize(batch.Render(true))), new(true, "success", true), new(false, "gone")]);
    ScenarioRunner.Run(scenario, "fixture", "abc123", 123, (_, _) => results.Dequeue(), false, path);
    outcomes = JsonNode.Parse(File.ReadAllText(path))["steps"].AsArray();
    Check(outcomes.Select(s => (string)s["status"]).SequenceEqual(["fail", "blocked", "skip"]), "failure, truncated and optional outcomes");
    Check(ScenarioRunner.Run(JsonNode.Parse("""{"steps":[{"tool":"status","expect":["yes"]}]}""").AsObject(),
        "fixture", "abc", 123, (_, _) => new ToolReply(true, "yes"), false, null) == 0, "legacy mode without a report");

    scenario = JsonNode.Parse("""
        {"steps":[
          {"tool":"events","expect":["Leo's pieces fade","Leo\\u0027s pieces fade","\"oid\":7"]},
          {"tool":"events","forbid":["Leo's pieces fade"]},
          {"tool":"events","blocked_if":["Leo's pieces fade"]},
          {"tool":"events","expect":["Leo's pieces fade away"]},
          {"tool":"events","expect":["Leo's pieces fade"]}
        ]}
        """).AsObject();
    string victory = JsonSerializer.Serialize(new { oid = 7, events = new[] { new { text = "Leo's pieces fade" }, new { text = " away" } } });
    int eventCalls = 0;
    ScenarioRunner.Run(scenario, "fixture", "abc", 123, (_, _) =>
        new ToolReply(true, ++eventCalls == 5 ? victory + " malformed" : victory), false, path);
    outcomes = JsonNode.Parse(File.ReadAllText(path))["steps"].AsArray();
    Check(outcomes.Select(s => (string)s["status"]).SequenceEqual(["pass", "fail", "blocked", "fail", "fail"]),
        "Match escaped and decoded text, preserving event boundaries and ignoring malformed JSON");

    var tools = new TestTools(null);
    Tool Find(string name) => tools.All.Single(t => t.Name == name);
    foreach (string name in new[] { "move_item", "use_item" })
        Check(Find(name).Schema["properties"]?["wait_ms"]?["type"]?.ToString() == "integer", name + " exposes its reply window");
    var replay = new ReproHistory();
    replay.Remember(Find("login"), new JsonObject { ["name"] = "Demo", ["class"] = "cleric", ["password"] = "never-save", ["session"] = "private" });
    replay.Remember(Find("command"), new JsonObject { ["text"] = "/loc" });
    var log = Path.Combine(root, "findings.jsonl");
    var draft = JsonNode.Parse(File.ReadAllText(replay.Save(log, "test", "abc123", 10330, "Camelot Hills")));
    Check(!(bool)draft["partial"] && draft["client"].AsArray().Count == 2 &&
        (string)draft["client"][1]["expect"][0] == "Camelot Hills", "replay includes a real assertion");
    replay.Remember(Find("db_query"), new JsonObject { ["sql"] = "never-save" });
    replay.Remember(Find("command"), new JsonObject { ["text"] = "/tell Someone never-save" });
    string redacted = File.ReadAllText(replay.Save(log, "test", "abc123", 10330, "password=never-save"));
    Check(!redacted.Contains("never-save") && !redacted.Contains("private"), "no raw SQL, chat, credentials or account session");
    var incomplete = JsonNode.Parse(redacted).AsObject();
    Check((bool)incomplete["partial"] && ScenarioRunner.Run(incomplete, "fixture", "abc", 123,
        (_, _) => throw new Exception("should never auto-run"), false, null) == 2, "draft needs human review");
    Check(File.Exists(new ReproHistory().Save(log, "test", "abc123", 10330, null)), "a finding without a session keeps its metadata");
    Console.WriteLine($"{checks} offline client checks passed.");
}
finally
{
    Directory.Delete(root, recursive: true);
}
