using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace A5Monitor;

/// <summary>Gibt dem Handy die Werte. Hört nur auf diesen PC selbst; das Handy kommt über das USB-Kabel hierher.</summary>
sealed class PhoneServer(string token, Action<string> onCommand) : IDisposable
{
    /// <summary>Ton vom Mikrofon am Handy. Er kommt über eine eigene Verbindung, damit er die Anzeige nie aufhält.</summary>
    public delegate void Audio(ReadOnlySpan<byte> pcm);
    public Audio? OnAudio; Client? _mic;
    public const int Port = 47800;
    static readonly Regex Commands = new(@"^(play|next|prev|mute|mic|out|spotify|discord|vol \d{1,3}|step -?\d{1,2}|app [0-9A-F]{8} \d{1,3}|appmute [0-9A-F]{8}|seek \d{1,5}|jump -?\d{1,3}|hist|restore|lang (de|en)|lyrics|devices|outnext|apps|sounds|soundstop|soundfolder|cable|viz [0-2]|autopause [01]|board [01]|voice \d{1,2}|voiceflip \d{1,2}|voicetest|selfhear [01]|micfail|soundvol \d{1,3}|(outdev|micdev|run|appicon|sound) [0-9A-F]{8}|micvol [0-9A-F]{8} \d{1,3}|keys [a-z0-9+]{1,40}|(kill|close) [0-9A-F]{8}|notify [01]|toasts|toastclose \d{1,10}|toastopen \d{1,10}|update|updask|updauto [01]|bgpick|bgpic|lamps|lampsoff|lampsetup|lamp [0-9A-F]{8} [0-2]|lampdim [0-9A-F]{8} \d{1,3}|lampct [0-9A-F]{8} \d{4,5}|lampcol [0-9A-F]{8} [0-9A-F]{6}|ha|hawatch( [0-9A-F]{8}){0,250}|hado [0-9A-F]{8} (toggle|run|on|off|open|close|stop|lock|unlock|play|next|prev|start|home|(pos|temp|vol|num|opt) -?\d{1,7}(\.\d{1,4})?|mode [a-z_]{1,20})|spot|spotset|spotgo [0-9A-F]{8}|spotvol [0-9A-F]{8} \d{1,3}|powsrc|pow pc - - [dwmya] \d{1,3}|pow ([0-9A-F]{8}|-) ([0-9A-F]{8}|-) ([0-9A-F]{8}|-|\*) [hdwmya] \d{1,3}|backup [A-Za-z0-9+/=]{1,60000})$", RegexOptions.CultureInvariant);

    sealed class Client(TcpClient tcp) { public readonly TcpClient Tcp = tcp; public int Art = -1; public readonly HashSet<string> Icons = []; }
    readonly List<Client> _clients = [];
    readonly TcpListener _l = new(IPAddress.Loopback, Port);
    volatile bool _closed;

    public Action? OnPhone;
    public bool HasClient { get { lock (_clients) return _clients.Count > 0; } }

    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16));

    public void Start() { _l.Start(); _ = Accept(); }

    async Task Accept()
    {
        while (!_closed)
            try { _ = Serve(await _l.AcceptTcpClientAsync()); }
            catch (Exception e) when (e is SocketException or ObjectDisposedException or InvalidOperationException) { if (!_closed) await Task.Delay(500); }
    }

    async Task Serve(TcpClient tcp)
    {
        var c = new Client(tcp);
        try
        {
            tcp.NoDelay = true; tcp.SendTimeout = 3000;
            var buf = new byte[256]; int n = 0; bool ok = false;
            var s = tcp.GetStream();
            using var hello = new CancellationTokenSource(5000);
            while (true)
            {
                int got = await s.ReadAsync(buf.AsMemory(n), ok ? CancellationToken.None : hello.Token);
                if (got == 0) return;
                n += got;
                int nl;
                while ((nl = Array.IndexOf(buf, (byte)'\n', 0, n)) >= 0)
                {
                    string line = Encoding.ASCII.GetString(buf, 0, nl).Trim();
                    Array.Copy(buf, nl + 1, buf, 0, n -= nl + 1);
                    if (!ok)
                    {
                        if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(line), Encoding.ASCII.GetBytes("A5M " + token))) { await Hear(c, s, buf[..n]); return; }
                        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(line), Encoding.ASCII.GetBytes("A5 " + token))) return;
                        ok = true;
                        lock (_clients) _clients.Add(c);
                        OnPhone?.Invoke();
                    }
                    else if (line.StartsWith("C ") && Commands.IsMatch(line[2..])) onCommand(line[2..]);
                }
                // Nur die Sicherung der Einstellungen ist länger als eine kurze Zeile.
                if (n == buf.Length) { if (!ok || n > 64_000) return; Array.Resize(ref buf, n * 2); }
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException or OperationCanceledException or SocketException) { }
        finally { Drop(c); }
    }

    async Task Hear(Client c, NetworkStream s, byte[] first)
    {
        // Es zählt immer die neueste Verbindung, die alte ist nach einem Wackler oft noch halb offen.
        var old = Interlocked.Exchange(ref _mic, c); old?.Tcp.Dispose();
        var buf = new byte[8192]; int n = first.Length; first.CopyTo(buf, 0);
        try
        {
            while (true)
            {
                int even = n & ~1; if (even > 0) OnAudio?.Invoke(buf.AsSpan(0, even));
                if (n > even) buf[0] = buf[even]; n -= even;
                int got = await s.ReadAsync(buf.AsMemory(n)); if (got == 0) return; n += got;
            }
        }
        finally { Interlocked.CompareExchange(ref _mic, null, c); }
    }

    void Drop(Client c) { lock (_clients) _clients.Remove(c); c.Tcp.Dispose(); }

    /// <param name="icons">Symbole der Programme. Jedes Handy bekommt jedes nur einmal.</param>
    public void Send(string json, string art, int artVersion, IEnumerable<(string key, string png)>? icons = null)
    {
        Client[] all; lock (_clients) all = _clients.ToArray();
        foreach (var c in all)
            try
            {
                lock (c)
                {
                    var s = c.Tcp.GetStream();
                    s.Write(Encoding.UTF8.GetBytes("D " + json + "\n"));
                    if (c.Art != artVersion) { s.Write(Encoding.UTF8.GetBytes("I " + art + "\n")); c.Art = artVersion; }
                    foreach (var (key, png) in icons ?? []) if (png != "" && c.Icons.Add(key)) s.Write(Encoding.UTF8.GetBytes($"P {key} {png}\n"));
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { Drop(c); }
    }

    /// <summary>Einzelne Antwort: H Tagebuch, R gesicherte Einstellungen, T Satz zum Anzeigen, B Verabschiedung.</summary>
    public void Reply(char kind, string json)
    {
        Client[] all; lock (_clients) all = _clients.ToArray();
        foreach (var c in all)
            try { lock (c) c.Tcp.GetStream().Write(Encoding.UTF8.GetBytes($"{kind} {json}\n")); }
            catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { Drop(c); }
    }

    public void DropAll() { Client[] all; lock (_clients) all = _clients.ToArray(); foreach (var c in all) Drop(c); _mic?.Tcp.Dispose(); }

    public void Dispose() { _closed = true; _l.Stop(); DropAll(); }
}
