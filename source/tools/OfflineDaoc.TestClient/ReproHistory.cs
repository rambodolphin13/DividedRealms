using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OfflineDaoc.TestClient;

// Local replay drafts contain inputs for a single tester. Never record tool replies, chat, queries,
// account data or free-form commands. Omitted actions make a draft explicitly incomplete.
public sealed class ReproHistory
{
    const int Limit = 128;
    readonly List<JsonObject> _steps = new();
    int _omitted;
    bool _omittedLast;

    static readonly Regex SafeCommand = new(
        @"^/(?:player level \d{1,3}|loc|heal|buffme(?: group)?|wavestart(?: status| \d+)?|wavestop|defstart(?: status| alb| mid| hib)?|defstop|companion [a-z]+|spawn [a-z]+|bots (?:follow|report|stay|status|why)|jump (?:to )?-?\d+ -?\d+ -?\d+ \d+)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex Sensitive = new(
        @"password|passwd|secret|token|bearer|api[_ -]?key|credential|@.+\.|[a-z]:\\|[\r\n]|[a-z0-9_-]{35,}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public void Remember(Tool tool, JsonObject args)
    {
        if (tool.Name is "db_query" or "report_finding" or "read_findings")
            return;
        var clean = new JsonObject();
        _omittedLast = false;
        foreach (var (key, value) in args)
        {
            if (key == "session" || value == null || tool.Schema["properties"]?[key] == null)
                continue;
            string text = value.ToString();
            if (value is not JsonValue || text.Length > 160 || Sensitive.IsMatch(text) ||
                (key == "text" && !SafeCommand.IsMatch(text)))
            {
                _omitted++;
                _omittedLast = true;
                return;
            }
            clean[key] = value.DeepClone();
        }
        if (_steps.Count == Limit)
        {
            _steps.RemoveAt(0);
            _omitted++;
        }
        _steps.Add(new JsonObject { ["tool"] = tool.Name, ["args"] = clean, ["unchecked"] = "Replay setup for the final assertion" });
    }

    public string Save(string log, string install, string serverBuild, int port, string expected)
    {
        var steps = _steps.Select(s => s.DeepClone().AsObject()).ToList();
        bool hasAssertion = steps.Count > 0 && !_omittedLast && !string.IsNullOrWhiteSpace(expected)
            && expected.Length <= 240 && !Sensitive.IsMatch(expected);
        if (steps.Count > 0)
        {
            steps[^1].Remove("unchecked");
            if (hasAssertion)
                steps[^1]["expect"] = new JsonArray(JsonValue.Create(expected));
        }
        bool incomplete = !hasAssertion || _omitted > 0 || steps[0]["tool"]?.ToString() != "login";
        string key = $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}";
        string directory = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(log)), "repros");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, key + ".json");
        var draft = new
        {
            name = $"Tester replay {key}", partial = incomplete, client = steps,
            metadata = new { install, port, client_build = TestConfig.ClientBuild, server_build = serverBuild,
                omitted_steps = _omitted, needs_assertion = !hasAssertion, review_required = incomplete }
        };
        using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(output, draft, new JsonSerializerOptions { WriteIndented = true });
        return path;
    }
}
