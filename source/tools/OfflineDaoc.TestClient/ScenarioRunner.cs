using System.Text.Json;
using System.Text.Json.Nodes;

namespace OfflineDaoc.TestClient;

public sealed record ToolReply(bool Success, string Text, bool Truncated = false);

public static class ScenarioRunner
{
    static string[] Strings(JsonNode node) => node switch
    {
        null => [],
        JsonValue v => [v.GetValue<string>()],
        _ => node.AsArray().Select(x => x.GetValue<string>()).ToArray()
    };

    static string Clip(string text, int size) => text.Length <= size ? text : text[..size] + " …";

    static List<string> EscapedValues(string text)
    {
        var values = new List<string>();
        try
        {
            var reader = new Utf8JsonReader(System.Text.Encoding.UTF8.GetBytes(text));
            while (reader.Read())
                if (reader.TokenType == JsonTokenType.String && reader.ValueIsEscaped)
                    values.Add(reader.GetString());
        }
        catch (JsonException) { values.Clear(); } // Tool errors can be plain text.
        return values;
    }

    static string Evidence(string text, string match)
    {
        if (match != null)
        {
            int index = text.IndexOf(match, StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
                return Clip(text[Math.Max(0, index - 60)..], 380);
        }
        if (text.StartsWith('{'))
        {
            try
            {
                if (JsonNode.Parse(text)?["events"] is JsonArray events)
                    foreach (var e in events.Reverse())
                        if (e?["Data"] is JsonObject data && data["text"] is JsonValue message)
                            return Clip(message.ToString(), 380);
            }
            catch (JsonException) { }
        }
        return Clip(text, 380);
    }

    public static int Run(JsonObject scenario, string install, string serverBuild, int port,
        Func<string, JsonObject, ToolReply> call, bool verbose, string report)
    {
        if (scenario["metadata"]?["review_required"]?.GetValue<bool>() == true)
        {
            Console.Error.WriteLine("Incomplete replay draft. Review omitted actions, add the expected result and clear metadata.review_required.");
            return 2;
        }
        var actions = (scenario["steps"] ?? scenario["client"])?.AsArray();
        if (actions == null || actions.Count == 0)
        {
            Console.Error.WriteLine("Scenario needs at least one step.");
            return 2;
        }
        string name = (string)scenario["name"] ?? "scenario";
        var steps = new List<object>();
        void Checkpoint()
        {
            if (report == null)
                return;
            string tmp = report + ".tmp";
            using (var stream = File.Create(tmp))
                JsonSerializer.Serialize(stream, new { schema = 1, name, client_build = TestConfig.ClientBuild,
                    server_build = serverBuild, install, port, steps });
            File.Move(tmp, report, true);
        }

        Console.WriteLine($"Scenario: {name}");
        int failures = 0, blocked = 0, skipped = 0;
        string stopped = null;
        Checkpoint();
        foreach (var node in actions)
        {
            var item = node.AsObject();
            int step = steps.Count + 1;
            string tool = (string)item["tool"], about = (string)item["about"] ?? tool;
            bool optional = (bool?)item["optional"] ?? false, required = (bool?)item["required"] ?? false;
            string[] issues = Strings(item["issues"] ?? item["issue"]);
            string status, detail;
            bool truncated = false;
            if (stopped != null)
            {
                status = "blocked";
                detail = stopped;
                blocked++;
            }
            else
            {
                var reply = call(tool, item["args"]?.DeepClone().AsObject() ?? new JsonObject());
                string text = reply.Text;
                // Keep raw JSON assertions. A game message may also contain punctuation encoded as \u0027 etc.
                List<string> decoded = null;
                bool Contains(string token)
                {
                    if (token.Length == 0) return false;
                    if (text.Contains(token, StringComparison.OrdinalIgnoreCase)) return true;
                    if (!text.Contains('\\')) return false;
                    decoded ??= EscapedValues(text);
                    return decoded.Any(value => value.Contains(token, StringComparison.OrdinalIgnoreCase));
                }
                var missing = Strings(item["expect"]).Where(t => !Contains(t)).ToArray();
                var forbidden = Strings(item["forbid"]).Where(Contains).ToArray();
                string blocker = Strings(item["blocked_if"]).FirstOrDefault(Contains);
                // "any_of": alternatives for a result that legitimately varies (a realm point total with or without the
                // outnumbered bonus). One alternative must have all of its "expect" and none of its "forbid".
                bool noAlternative = item["any_of"] is JsonArray alternatives && !alternatives.Any(option =>
                    Strings(option["expect"]).All(Contains) && !Strings(option["forbid"]).Any(Contains));
                truncated = reply.Truncated;
                bool problem = !reply.Success || missing.Length > 0 || forbidden.Length > 0 || noAlternative;
                bool setup = (bool?)item["setup"] ?? (tool is "server_status" or "login");
                if (truncated || blocker != null || (problem && setup && !optional))
                    status = "blocked";
                else if (problem)
                    status = optional ? "skip" : "fail";
                else
                    status = "pass";

                var reasons = new List<string>();
                if (truncated) reasons.Add("Incomplete event history");
                if (blocker != null) reasons.Add("Prerequisite unmet: " + blocker);
                if (!reply.Success) reasons.Add("Tool error");
                reasons.AddRange(missing.Select(x => "missing: " + x));
                reasons.AddRange(forbidden.Select(x => "found: " + x));
                if (noAlternative) reasons.Add("no any_of alternative matched");
                detail = reasons.Count == 0 ? "passed" : Clip(string.Join(", ", reasons), 420) + " | " +
                    Evidence(text, blocker ?? forbidden.FirstOrDefault());
                if (status == "fail") failures++;
                if (status == "skip") skipped++;
                if (status == "blocked") blocked++;
                if (required && (status == "fail" || status == "blocked"))
                    stopped = $"Not reached after required step {step} ({about})";
                Console.WriteLine($"  {status.ToUpperInvariant()} {step}. {about}");
                if (status != "pass")
                    Console.WriteLine($"       {detail}");
                if (verbose)
                    Console.WriteLine("       " + text);
            }
            steps.Add(new { step, tool, about, issues, status, detail, required, optional, truncated });
            Checkpoint();    // Timeouts keep the last finished step, including earlier successful issues.
        }
        Console.WriteLine(failures + blocked + skipped == 0 ? "All steps passed."
            : $"{failures} failed, {blocked} blocked, {skipped} skipped of {steps.Count} steps.");
        return failures + blocked == 0 ? 0 : 1;
    }
}
