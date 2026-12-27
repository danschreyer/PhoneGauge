using System.Diagnostics;
using System.Text.RegularExpressions;

namespace A5Monitor;

enum PhoneState { None, NeedsPermission, Offline, OtherPhone, Ready }

/// <summary>Spricht über adb mit dem A5. Andere Android-Geräte werden nie angefasst.</summary>
sealed class Phone(string adb)
{
    public const string App = "at.a5monitor";
    public string? Serial { get; private set; }

    public (int code, string text) Adb(int timeoutMs, params string[] args)
    {
        var i = new ProcessStartInfo(adb) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) i.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(i)!;
            var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
            if (!p.WaitForExit(timeoutMs)) { p.Kill(); return (-1, "Zeit abgelaufen"); }
            // Der adb-Dienst kann die Ausgabe offen halten, deshalb nicht endlos warten.
            Task.WaitAll([o, e], 1000);
            return (p.ExitCode, ((o.IsCompletedSuccessfully ? o.Result : "") + (e.IsCompletedSuccessfully ? e.Result : "")).Trim());
        }
        catch (Exception x) when (x is System.ComponentModel.Win32Exception or InvalidOperationException) { return (-1, x.Message); }
    }

    (int code, string text) Dev(int timeoutMs, params string[] args) => Adb(timeoutMs, ["-s", Serial!, .. args]);
    public (int code, string text) Shell(string cmd, int timeoutMs = 8000) => Dev(timeoutMs, "shell", cmd);

    internal static List<(string serial, string state)> ParseDevices(string text) =>
        text.Split('\n').Select(l => Regex.Match(l.Trim(), @"^(\S+)\s+(device|unauthorized|offline|authorizing|connecting|recovery|no permissions.*)$"))
            .Where(m => m.Success).Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToList();

    public PhoneState Find()
    {
        var all = ParseDevices(Adb(20_000, "devices").text);
        bool other = false;
        foreach (var (serial, state) in all.Where(x => x.state == "device"))
        {
            if (serial == Serial) return PhoneState.Ready;
            var (code, model) = Adb(8000, "-s", serial, "shell", "getprop ro.product.model");
            if (code == 0 && model.Trim().StartsWith("SM-A520", StringComparison.OrdinalIgnoreCase)) { Serial = serial; return PhoneState.Ready; }
            other = true;
        }
        Serial = null;
        if (all.Any(x => x.state is "unauthorized" or "authorizing")) return PhoneState.NeedsPermission;
        return other ? PhoneState.OtherPhone : all.Count > 0 ? PhoneState.Offline : PhoneState.None;
    }

    public (bool ok, string text) Install(string apk)
    {
        var (code, text) = Dev(90_000, "install", "-r", apk);
        return (code == 0 && text.Contains("Success"), text);
    }

    public const string AllowMic = "pm grant " + App + " android.permission.RECORD_AUDIO";

    /// <summary>Einmalige Einstellungen, damit der Bildschirm ohne PC ausgeht und kein Sperrbildschirm stört.</summary>
    public void Prepare()
    {
        foreach (var c in new[] {
            "settings put system screen_off_timeout 15000",
            "settings put global stay_on_while_plugged_in 0",
            "locksettings set-disabled true",
            "dumpsys deviceidle whitelist +" + App,
            AllowMic,
            // Welcher Browser die Anzeige zeichnet, hilft beim Nachstellen von Darstellungsfehlern.
            "dumpsys webviewupdate | grep -i current" })
        {
            var (code, text) = Shell(c);
            Log.Write($"Handy: {c} -> {code} {text}");
        }
    }

    public bool Wake(string token)
    {
        if (Dev(8000, "reverse", $"tcp:{PhoneServer.Port}", $"tcp:{PhoneServer.Port}") is { code: not 0 } r) { Log.Write("Handy: Verbindung über Kabel: " + r.text); return false; }
        var (code, text) = Shell($"input keyevent KEYCODE_WAKEUP; am start -n {App}/.MainActivity --es token {token}", 12_000);
        if (code != 0 || text.Contains("Error")) { Log.Write("Handy: Start: " + text); return false; }
        return true;
    }

    public void Sleep() { if (Serial != null) Shell("input keyevent KEYCODE_SLEEP", 2500); }

    public void Uninstall() { if (Serial != null) { Dev(20_000, "uninstall", App); Shell("settings put system screen_off_timeout 30000"); } }
}
