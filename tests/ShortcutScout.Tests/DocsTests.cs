using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using ShortcutScout.Core;

namespace ShortcutScout.Tests;

/// <summary>
/// The docs describe the code. These tests fail when they stop.
///
/// The repo's rule is that tests and code are the truth and the docs describe them. A rule
/// nobody checks is a wish, and this repo already drifted: the README claimed 142 tests,
/// motion only while invisible, and a JSON Schema that did not exist. Each test here turns
/// one of those promises into a build failure.
/// </summary>
[TestClass]
public class DocsTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "ShortcutScout.sln")))
            dir = dir.Parent;

        Assert.IsNotNull(dir, "could not find ShortcutScout.sln above the test output folder");
        return dir!.FullName;
    }

    private static string Read(string relative) =>
        File.ReadAllText(Path.Combine(RepoRoot(), relative));

    private static HashSet<string> JsonNames(Type type) =>
        type.GetProperties()
            .Select(p => p.GetCustomAttribute<System.Text.Json.Serialization.JsonPropertyNameAttribute>()?.Name)
            .Where(n => n != null)
            .Select(n => n!)
            .ToHashSet(StringComparer.Ordinal);

    [TestMethod]
    public void Readme_TestCountMatchesTheSuite()
    {
        var methods = typeof(DocsTests).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                                           BindingFlags.Instance | BindingFlags.Static |
                                           BindingFlags.DeclaredOnly))
            .Where(m => m.GetCustomAttributes<TestMethodAttribute>(inherit: true).Any())
            .ToList();

        // A DataRow method runs once per row; anything else runs once.
        var cases = methods.Sum(m =>
        {
            var rows = m.GetCustomAttributes<DataRowAttribute>(inherit: true).Count();
            return rows > 0 ? rows : 1;
        });

        var readme = Read("README.md");
        var match = Regex.Match(readme, @"\*\*(\d+) passing\*\*");
        Assert.IsTrue(match.Success, "README.md no longer states `**N passing**`");
        Assert.AreEqual(cases.ToString(), match.Groups[1].Value,
            "README's test count is stale. Update it, or fix the suite.");
    }

    [TestMethod]
    public void ConfigKeys_MatchTheDocsAndTheSchema()
    {
        var overlayInCode = JsonNames(typeof(OverlaySettings));
        var overlayInDocs = KeysInOverlayTable(Read("docs/CONFIG.md"));

        Assert.IsTrue(overlayInCode.SetEquals(overlayInDocs),
            "docs/CONFIG.md and OverlaySettings disagree. Only in code: " +
            string.Join(", ", overlayInCode.Except(overlayInDocs)) +
            ". Only in docs: " + string.Join(", ", overlayInDocs.Except(overlayInCode)));

        var schema = JsonDocument.Parse(Read("config/schema/shortcuts.schema.json")).RootElement;
        var defs = schema.GetProperty("$defs");

        var overlayInSchema = NamesOf(defs.GetProperty("overlay").GetProperty("properties"));
        Assert.IsTrue(overlayInCode.SetEquals(overlayInSchema),
            "the schema and OverlaySettings disagree. Only in code: " +
            string.Join(", ", overlayInCode.Except(overlayInSchema)) +
            ". Only in schema: " + string.Join(", ", overlayInSchema.Except(overlayInCode)));

        var appInCode = JsonNames(typeof(AppConfig));
        var appInSchema = NamesOf(defs.GetProperty("app").GetProperty("properties"));
        Assert.IsTrue(appInCode.SetEquals(appInSchema),
            "the schema and AppConfig disagree. Only in code: " +
            string.Join(", ", appInCode.Except(appInSchema)) +
            ". Only in schema: " + string.Join(", ", appInSchema.Except(appInCode)));

        var shortcutInCode = JsonNames(typeof(Shortcut));
        var shortcutInSchema = NamesOf(defs.GetProperty("shortcut").GetProperty("properties"));
        Assert.IsTrue(shortcutInCode.SetEquals(shortcutInSchema),
            "the schema and Shortcut disagree. Only in code: " +
            string.Join(", ", shortcutInCode.Except(shortcutInSchema)) +
            ". Only in schema: " + string.Join(", ", shortcutInSchema.Except(shortcutInCode)));

        // The shipped files are the contract people copy from, so they must not use keys the
        // schema does not describe.
        foreach (var file in Directory.GetFiles(Path.Combine(RepoRoot(), "config", "apps"), "*.json"))
            AssertKnownKeys(file, appInCode.Concat(shortcutInCode).ToHashSet());

        AssertKnownKeys(Path.Combine(RepoRoot(), "config", "shortcuts.json"),
            appInCode.Concat(shortcutInCode).Concat(overlayInCode).Concat(new[] { "apps", "overlay" }).ToHashSet());
    }

    private static void AssertKnownKeys(string file, HashSet<string> known)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var unknown = new List<string>();
        CollectUnknownKeys(doc.RootElement, known, unknown);

        Assert.AreEqual(0, unknown.Count,
            $"{Path.GetFileName(file)} uses keys no schema describes: {string.Join(", ", unknown.Distinct())}");
    }

    private static void CollectUnknownKeys(JsonElement element, HashSet<string> known, List<string> unknown)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (!known.Contains(property.Name)) unknown.Add(property.Name);
                    CollectUnknownKeys(property.Value, known, unknown);
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray()) CollectUnknownKeys(item, known, unknown);
                break;
        }
    }

    private static HashSet<string> NamesOf(JsonElement properties) =>
        properties.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);

    private static HashSet<string> KeysInOverlayTable(string config)
    {
        var start = config.IndexOf("## Overlay settings", StringComparison.Ordinal);
        Assert.IsTrue(start >= 0, "docs/CONFIG.md lost its overlay settings section");

        var end = config.IndexOf("\n###", start, StringComparison.Ordinal);
        Assert.IsTrue(end > start, "docs/CONFIG.md's overlay table has no section after it");

        return Regex.Matches(config[start..end], @"^\|\s*`([a-z0-9_]+)`", RegexOptions.Multiline)
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);
    }
}
