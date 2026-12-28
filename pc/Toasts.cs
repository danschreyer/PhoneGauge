using System.Runtime.InteropServices;
using System.Text.Json;
using Windows.Foundation;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace A5Monitor;

/// <summary>Eine Benachrichtigung vom PC. k: Kürzel der App, a: ihr Name, t: Überschrift, b: Text.</summary>
record Toast(uint id, string k, string a, string t, string b, string at);

/// <summary>Reicht Windows-Benachrichtigungen ans Handy weiter. Der Inhalt bleibt im Speicher und steht nie im Protokoll.</summary>
sealed class Toasts(Action<char, string> reply)
{
    readonly HashSet<uint> _seen = []; readonly HashSet<string> _icons = []; readonly SemaphoreSlim _one = new(1);
    /// <summary>Welches Programm zu welcher Nachricht gehört, auch wenn sie am PC inzwischen weg ist.</summary>
    readonly Dictionary<uint, (string app, string name, string[] texts)> _from = [];
    volatile bool _on; bool _first = true; long _next; string _last = "";
    /// <summary>Für die Messwerte: was Windows zum Zugriff sagt.</summary>
    public string State { get; private set; } = "aus";

    public void Want(bool on) { if (on && !_on) _first = true; _on = on; _next = 0; if (!on) State = "aus"; }
    /// <summary>Ein neu verbundenes Handy hat noch keine Symbole.</summary>
    public void NewPhone() { lock (_icons) _icons.Clear(); }

    /// <summary>Wird jede Sekunde gerufen und fragt alle drei Sekunden nach. Das Ereignis von Windows gibt es nur für Apps aus dem Store.</summary>
    public void Watch()
    {
        if (!_on || Environment.TickCount64 < _next) return;
        _next = Environment.TickCount64 + 3000; _ = Task.Run(() => Poll(false));
    }

    public Task SendAll() => Poll(true);

    async Task Poll(bool all)
    {
        if (all) await _one.WaitAsync(); else if (!_one.Wait(0)) return;
        try
        {
            var l = UserNotificationListener.Current; var access = l.GetAccessStatus();
            if (access != UserNotificationListenerAccessStatus.Allowed) access = await l.RequestAccessAsync();
            State = access.ToString();
            if (access != UserNotificationListenerAccessStatus.Allowed) { _next = Environment.TickCount64 + 60_000; if (all) reply('M', "null"); return; }
            var now = await l.GetNotificationsAsync(NotificationKinds.Toast); var list = new List<Toast>();
            foreach (var n in now)
            {
                bool fresh = _seen.Add(n.Id);
                if (!all && (!fresh || _first)) continue;
                if (Read(n) is not { } t) continue;
                await Icon(n, t.k); list.Add(t);
            }
            _seen.IntersectWith(now.Select(n => n.Id).ToHashSet());
            if (all) reply('M', JsonSerializer.Serialize(list.OrderByDescending(t => t.id).Take(40)));
            else foreach (var t in list) reply('N', JsonSerializer.Serialize(t));
            _first = false; _last = "";
        }
        catch (Exception e)
        {
            State = $"Fehler {e.HResult:X8}"; if (e.Message != _last) Log.Write("Benachrichtigungen: " + e.GetType().Name + " " + State); _last = e.Message; _next = Environment.TickCount64 + 30_000;
            if (all) reply('M', "null");
        }
        finally { _one.Release(); }
    }

    Toast? Read(UserNotification n)
    {
        string app = "Windows", id = "windows";
        try { app = n.AppInfo.DisplayInfo.DisplayName; id = n.AppInfo.AppUserModelId; } catch (Exception e) when (e is COMException or NullReferenceException or InvalidOperationException) { }
        if (n.Notification.Visual?.GetBinding(KnownNotificationBindings.ToastGeneric) is not { } b) return null;
        var text = b.GetTextElements().Select(x => x.Text.Trim()).Where(x => x != "").ToArray();
        if (text.Length == 0) return null;
        lock (_from) { if (_from.Count > 300) foreach (var old in _from.Keys.Order().Take(150).ToArray()) _from.Remove(old); _from[n.Id] = (id, app, text); }
        return new Toast(n.Id, AppInfo.KeyOf(id), Cut(app, 40), Cut(text[0], 120), Cut(string.Join("\n", text.Skip(1)), 600), n.CreationTime.LocalDateTime.ToString("HH:mm"));
    }
    static string Cut(string s, int n) => s.Length > n ? s[..(char.IsHighSurrogate(s[n - 1]) ? n - 1 : n)] + "…" : s;

    async Task Icon(UserNotification n, string key)
    {
        lock (_icons) if (!_icons.Add(key)) return;
        try
        {
            using var s = await n.AppInfo.DisplayInfo.GetLogo(new Windows.Foundation.Size(96, 96)).OpenReadAsync(); if (s.Size is 0 or > 60_000) return;
            var b = new byte[s.Size]; using var r = s.AsStreamForRead(); await r.ReadExactlyAsync(b); reply('P', key + " " + Convert.ToBase64String(b));
        }
        catch (Exception e) when (e is COMException or NullReferenceException or InvalidOperationException or IOException or ArgumentException) { }
    }

    /// <summary>Öffnet das Programm zur Nachricht und räumt sie weg, so wie ein Klick am PC.</summary>
    public async Task<bool> Open(uint id)
    {
        (string app, string name, string[] texts) f; lock (_from) if (!_from.TryGetValue(id, out f)) return false;
        bool ok = await Task.Run(() => ToastOpen.Open(id, f.app, f.name, f.texts));
        if (ok) try { await Remove(id); } catch (Exception e) when (e is COMException or ArgumentException) { }
        return ok;
    }

    /// <param name="id">0 räumt alle weg.</param>
    public async Task Remove(uint id)
    {
        var l = UserNotificationListener.Current;
        if (id == 0) foreach (var n in await l.GetNotificationsAsync(NotificationKinds.Toast)) l.RemoveNotification(n.Id); else l.RemoveNotification(id);
    }
}
