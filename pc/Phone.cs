using System.Diagnostics;
using System.Text.RegularExpressions;

namespace A5Monitor;

enum PhoneState { None, NeedsPermission, Offline, OtherPhone, Ready }

/// <summary>Ein angestecktes Android-Gerät. sdk ist die Android-Stufe, ab 21 (Android 5) läuft die App.</summary>
sealed record Plugged(string serial, PhoneState state, string title, int sdk, string android);

/// <summary>Spricht über adb mit dem gewählten Handy. Andere Android-Geräte werden nie angefasst.</summary>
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

    /// <summary>Alle angesteckten Android-Geräte, für die Auswahl in der Einrichtung.</summary>
    public List<Plugged> List()
    {
        var l = new List<Plugged>();
        foreach (var (serial, state) in ParseDevices(Adb(20_000, "devices").text))
        {
            if (state != "device") { l.Add(new Plugged(serial, state is "unauthorized" or "authorizing" ? PhoneState.NeedsPermission : PhoneState.Offline, "", 0, "")); continue; }
            var (code, text) = Adb(8000, "-s", serial, "shell", "getprop ro.product.manufacturer; getprop ro.product.model; getprop ro.build.version.sdk; getprop ro.build.version.release");
            var p = text.Split('\n').Select(x => x.Trim()).ToArray();
            l.Add(code == 0 && p.Length >= 4 && int.TryParse(p[2], out int sdk) ? new Plugged(serial, PhoneState.Ready, Title(p[0], p[1]), sdk, p[3]) : new Plugged(serial, PhoneState.Offline, "", 0, ""));
        }
        return l;
    }

    internal static string Title(string maker, string model)
    {
        if (maker != "") maker = char.ToUpperInvariant(maker[0]) + maker[1..];
        return model.StartsWith(maker, StringComparison.OrdinalIgnoreCase) ? model : (maker + " " + model).Trim();
    }

    public void Choose(string serial) => Serial = serial;

    /// <summary>Sucht das Handy aus der Einrichtung. Alle anderen bleiben unberührt.</summary>
    public PhoneState Find()
    {
        var all = ParseDevices(Adb(20_000, "devices").text); string want = Config.Now.serial; bool other = false;
        foreach (var (serial, state) in all.Where(x => x.state == "device"))
        {
            if (serial == want) { Serial = serial; return PhoneState.Ready; }
            // Bis Version 2.5 gab es keine Auswahl, da war es immer ein Galaxy A5 (2017).
            if (want == "" && Adb(8000, "-s", serial, "shell", "getprop ro.product.model") is (0, var model) && model.Trim().StartsWith("SM-A520", StringComparison.OrdinalIgnoreCase))
            { Config.Now.serial = serial; Config.Now.model = Title("Samsung", model.Trim()); Config.Now.Save(); Serial = serial; return PhoneState.Ready; }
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

    static readonly (string where, string key, string value)[] Tuned = [("system", "screen_off_timeout", "15000"), ("global", "stay_on_while_plugged_in", "0")];

    /// <summary>Einmalige Einstellungen. Ist das Handy nur für die Anzeige da, geht der Bildschirm ohne PC schnell aus und kein Sperrbildschirm stört.</summary>
    public void Prepare(bool onlyDisplay)
    {
        var old = Config.Now.before;
        if (onlyDisplay)
        {
            foreach (var (where, key, value) in Tuned)
            {
                if (!old.ContainsKey(key) && Shell($"settings get {where} {key}") is (0, var was) && was.Trim() is var w && w != value && w.All(char.IsAsciiDigit)) old[key] = w;
                Run($"settings put {where} {key} {value}");
            }
            if (!old.ContainsKey("lock") && Shell("locksettings get-disabled") is (0, var off) && off.Trim() == "false") old["lock"] = "false";
            Run("locksettings set-disabled true"); Run("dumpsys deviceidle whitelist +" + App); Config.Now.Save();
        }
        // Vorher war es nur für die Anzeige da, jetzt nicht mehr
        else if (old.Count > 0) { Restore(); Run("dumpsys deviceidle whitelist -" + App); old.Clear(); Config.Now.Save(); }
        Run(AllowMic);
        // Welcher Browser die Anzeige zeichnet, hilft beim Nachstellen von Darstellungsfehlern.
        Run("dumpsys webviewupdate | grep -i current");
    }
    void Run(string c) { var (code, text) = Shell(c); Log.Write($"Handy: {c} -> {code} {text}"); }

    /// <summary>Läutet es oder wird gerade telefoniert? Dann hat die Anzeige Pause.</summary>
    public bool InCall() => Regex.IsMatch(Shell("dumpsys telephony.registry | grep mCallState", 4000).text, @"mCallState=[12]");

    /// <summary>Legt nur die Leitung über das Kabel. Öffnet jemand die App selbst, findet sie damit den PC.</summary>
    public bool Link()
    {
        if (Dev(8000, "reverse", $"tcp:{PhoneServer.Port}", $"tcp:{PhoneServer.Port}") is not { code: not 0 } r) return true;
        Log.Write("Handy: Verbindung über Kabel: " + r.text); return false;
    }

    public bool Wake(string token)
    {
        if (!Link()) return false;
        var (code, text) = Shell($"input keyevent KEYCODE_WAKEUP; am start -n {App}/.MainActivity --es token {token}", 12_000);
        if (code != 0 || text.Contains("Error")) { Log.Write("Handy: Start: " + text); return false; }
        return true;
    }

    public void Sleep() { if (Serial != null) Shell("input keyevent KEYCODE_SLEEP", 2500); }

    /// <summary>Nimmt die App vom Handy und stellt zurück, was Prepare geändert hat.</summary>
    public void Uninstall()
    {
        if (Serial == null) return;
        Dev(20_000, "uninstall", App); if (Config.Now.only) Restore();
    }

    void Restore()
    {
        var old = Config.Now.before;
        foreach (var (where, key, _) in Tuned) if (old.TryGetValue(key, out var was) && was != "" && was.All(char.IsAsciiDigit)) Shell($"settings put {where} {key} {was}");
        if (!old.ContainsKey("screen_off_timeout")) Shell("settings put system screen_off_timeout 30000");
        if (old.GetValueOrDefault("lock") == "false") Shell("locksettings set-disabled false");
    }
}

/// <summary>
/// Entscheidet, wann die Anzeige von selbst nach vorne kommt. Ist das Handy nur für sie da, immer wieder.
/// Bei einem normalen Handy nur zu einem Anlass: PC gestartet oder aufgewacht, Handy neu angesteckt oder am PC gewünscht.
/// Wer die Anzeige danach verlässt, wird nicht zurückgeholt.
/// </summary>
sealed class WakeRule
{
    const int Every = 8000, Tries = 3;
    readonly object _gate = new(); bool _due = true; int _tries, _gone; long _at = -Every;

    public void Fresh() { lock (_gate) { _due = true; _tries = 0; _at = -Every; } }
    public void Connected() { lock (_gate) { _due = false; _gone = 0; _at = -Every; } }
    /// <summary>Kein Handy da. Ein einzelner Aussetzer von adb ist noch kein Abstecken.</summary>
    public void Gone() { lock (_gate) if (++_gone >= 2) { _due = true; _tries = 0; } }
    /// <summary>Das Handy ist da, aber nicht verbunden. Nach einem Versuch braucht die App ein paar Sekunden, bis sie sich meldet.</summary>
    public bool Now(bool only, long now) { lock (_gate) { _gone = 0; if (now - _at < Every || !only && (!_due || _tries >= Tries)) return false; _at = now; _tries++; return true; } }
    /// <summary>Der Versuch fiel aus, weil telefoniert wird. Er zählt nicht.</summary>
    public void Later() { lock (_gate) _tries--; }
    /// <summary>Am Handy ist gerade etwas anderes offen, und das soll so bleiben.</summary>
    public bool Resting(bool only) { lock (_gate) return !only && (!_due || _tries >= Tries); }
}
