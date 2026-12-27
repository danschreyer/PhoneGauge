using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace A5Monitor;

/// <summary>Versionen 1.2 bis 1.5 trugen eine Statuszeile in Claude Code ein. Hier wird sie wieder ausgetragen, eine eigene bleibt unangetastet.</summary>
static class Claude
{
    public const string Script = "claude-statusline.ps1";

    /// <summary>Die Einstellungen ohne unsere Statuszeile, null wenn es nichts zu ändern gibt.</summary>
    internal static string? Without(string settings)
    {
        if (JsonNode.Parse(settings, null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) is not JsonObject root) return null;
        if (root["statusLine"] is not JsonObject o || o["command"]?.ToString().Contains(Script) != true) return null;
        root.Remove("statusLine");
        return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }

    public static void Disconnect()
    {
        string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "settings.json");
        try
        {
            if (File.Exists(f) && Without(File.ReadAllText(f)) is { } text) { File.WriteAllText(f, text); Log.Write("Claude Code: Statuszeile entfernt"); }
            File.Delete(Path.Combine(Program.InstallDir, Script)); File.Delete(Path.Combine(Program.DataDir, "claude.json"));
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { Log.Write("Claude Code: " + e.Message); }
    }
}
