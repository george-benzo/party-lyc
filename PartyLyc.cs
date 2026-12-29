// Party Lyc: animated lyrics for whatever Spotube is playing.
// One small program that holds the page, answers it on this PC only, and closes together with its window.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;

[assembly: AssemblyTitle("Party Lyc")]
[assembly: AssemblyProduct("Party Lyc")]
[assembly: AssemblyDescription("Party Lyc")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

static class PartyLyc
{
    const string Name = "Party Lyc";
    static int port = 47821;                       // fixed, so saved themes and pasted lyrics stay with the app
    static bool window = true;
    static DateTime lastRequest = DateTime.UtcNow;
    static int lookups;
    static GlobalSystemMediaTransportControlsSessionManager media;
    static readonly object mediaLock = new object();

    [STAThread]
    static void Main(string[] args)
    {
        for (int i = 0; i < args.Length; i++)      // for tests: --port 47822 --no-window
        {
            if (args[i] == "--port" && i + 1 < args.Length) int.TryParse(args[++i], out port);
            if (args[i] == "--no-window") window = false;
        }
        string url = "http://localhost:" + port + "/";
        var listener = new HttpListener();
        listener.Prefixes.Add(url);
        try { listener.Start(); }
        catch (HttpListenerException)              // already open: bring its window to the front
        {
            IntPtr open = FindLyrics();
            if (open != IntPtr.Zero) { if (IsIconic(open)) ShowWindow(open, 9); SetForegroundWindow(open); }
            else OpenWindow(url);
            return;
        }
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        listener.BeginGetContext(Accept, listener);
        if (window) { StartSpotube(); OpenWindow(url); }
        WaitForClose();
        listener.Close();
    }

    /* ----- the window ----- */
    static void StartSpotube()
    {
        string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\spotube\spotube.exe");
        try { if (File.Exists(exe) && Process.GetProcessesByName("spotube").Length == 0) Process.Start(exe); } catch { }
    }

    static void OpenWindow(string url)
    {
        if (!window) return;
        string[] roots = { Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetEnvironmentVariable("ProgramFiles(x86)"), Environment.GetEnvironmentVariable("LOCALAPPDATA") };
        foreach (string browser in new[] { @"Google\Chrome\Application\chrome.exe", @"Microsoft\Edge\Application\msedge.exe" })
            foreach (string root in roots)
            {
                if (string.IsNullOrEmpty(root)) continue;
                string exe = Path.Combine(root, browser);
                if (!File.Exists(exe)) continue;
                try { Process.Start(new ProcessStartInfo(exe, "--app=" + url + " --window-size=1280,760") { UseShellExecute = false }); return; } catch { }
            }
        try { Process.Start(url); } catch { }
    }

    // Ends a few seconds after the window is closed. Without a window of its own, two minutes after the page goes quiet.
    static void WaitForClose()
    {
        IntPtr mine = IntPtr.Zero;
        DateTime seen = DateTime.MinValue;
        while (true)
        {
            Thread.Sleep(1000);
            if (window && (mine == IntPtr.Zero || !IsWindow(mine)))
            {
                mine = FindLyrics();
                if (mine != IntPtr.Zero) Badge(mine);
            }
            if (mine != IntPtr.Zero) { seen = DateTime.UtcNow; continue; }
            double quiet = (DateTime.UtcNow - lastRequest).TotalSeconds;
            if (seen != DateTime.MinValue ? quiet > 4 && (DateTime.UtcNow - seen).TotalSeconds > 4 : quiet > 120) return;
        }
    }

    static IntPtr FindLyrics()
    {
        IntPtr found = IntPtr.Zero;
        while ((found = FindWindowEx(IntPtr.Zero, found, "Chrome_WidgetWin_1", Name)) != IntPtr.Zero) if (IsWindowVisible(found)) return found;
        return IntPtr.Zero;
    }

    // Gives the window its own place, name and icon on the taskbar, so it can be pinned like any other app.
    static void Badge(IntPtr hwnd)
    {
        try
        {
            Guid iid = typeof(IPropertyStore).GUID;
            IPropertyStore store;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out store) != 0) return;
            string exe = Assembly.GetExecutingAssembly().Location;
            Put(store, 2, "\"" + exe + "\""); Put(store, 3, exe + ",0"); Put(store, 4, Name); Put(store, 5, "PartyLyc.App");
            Marshal.ReleaseComObject(store);
        }
        catch { }
    }

    static void Put(IPropertyStore store, uint id, string text)
    {
        var key = new PropertyKey { Format = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = id };
        var value = new PropVariant { Type = 31, Text = Marshal.StringToCoTaskMemUni(text) };
        try { store.SetValue(ref key, ref value); store.Commit(); } finally { Marshal.FreeCoTaskMem(value.Text); }
    }

    /* ----- answers for the page ----- */
    static void Accept(IAsyncResult result)
    {
        var listener = (HttpListener)result.AsyncState;
        HttpListenerContext context;
        try { context = listener.EndGetContext(result); listener.BeginGetContext(Accept, listener); }
        catch { return; }
        lastRequest = DateTime.UtcNow;
        try { Answer(context); }
        catch { try { context.Response.StatusCode = 502; } catch { } }
        finally { try { context.Response.Close(); } catch { } }
    }

    static void Answer(HttpListenerContext context)
    {
        string path = context.Request.Url.AbsolutePath;
        if (path == "/") Send(context, "text/html; charset=utf-8", "no-store", Embedded("index.html"));
        else if (path == "/icon.png") Send(context, "image/png", "max-age=86400", Embedded("icon.png"));
        else if (path == "/now")
        {
            string body;
            try { body = NowPlaying(); } catch { context.Response.StatusCode = 503; body = "{\"active\":false}"; }
            Send(context, "application/json; charset=utf-8", "no-store", Encoding.UTF8.GetBytes(body));
        }
        else if (path == "/netease") NetEase(context);
        else if (Regex.IsMatch(path, @"^/store/[a-z]{1,20}\.jpg\z")) Send(context, "image/jpeg", "max-age=86400", Embedded(path.Substring(7)));
        else context.Response.StatusCode = 404;
    }

    static void Send(HttpListenerContext context, string type, string cache, byte[] bytes)
    {
        if (bytes == null) { context.Response.StatusCode = 404; return; }
        context.Response.ContentType = type;
        context.Response.Headers.Add("Cache-Control", cache);
        context.Response.ContentLength64 = bytes.Length;
        context.Response.OutputStream.Write(bytes, 0, bytes.Length);
    }

    static byte[] Embedded(string name)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (s == null) return null;
            var bytes = new byte[s.Length];
            for (int at = 0, n; at < bytes.Length && (n = s.Read(bytes, at, bytes.Length - at)) > 0; at += n) { }
            return bytes;
        }
    }

    // Lyrics from music.163.com, which a web page may not ask for directly.
    static void NetEase(HttpListenerContext context)
    {
        if (Interlocked.Increment(ref lookups) > 4) { Interlocked.Decrement(ref lookups); context.Response.StatusCode = 503; return; }
        try
        {
            var query = new Dictionary<string, string>();
            foreach (string part in context.Request.Url.Query.TrimStart('?').Split('&'))
            {
                int eq = part.IndexOf('=');
                if (eq > 0) query[part.Substring(0, eq)] = Uri.UnescapeDataString(part.Substring(eq + 1).Replace('+', ' '));
            }
            string id, q;
            query.TryGetValue("id", out id); query.TryGetValue("q", out q);
            string address = id != null && Regex.IsMatch(id, @"^[0-9]{1,15}\z")
                ? "https://music.163.com/api/song/lyric?lv=1&id=" + id
                : "https://music.163.com/api/search/get?type=1&limit=8&s=" + Uri.EscapeDataString(q ?? "");
            var request = (HttpWebRequest)WebRequest.Create(address);
            request.Timeout = 8000; request.ReadWriteTimeout = 8000; request.Referer = "https://music.163.com/";
            using (var reply = request.GetResponse())
            using (var copy = new MemoryStream())
            {
                reply.GetResponseStream().CopyTo(copy);
                Send(context, "application/json; charset=utf-8", "no-store", copy.ToArray());
            }
        }
        finally { Interlocked.Decrement(ref lookups); }
    }

    /* ----- what Spotube is playing, from the Windows media controls ----- */
    static T Wait<T>(IAsyncOperation<T> operation)
    {
        for (int ms = 0; operation.Status == AsyncStatus.Started; ms += 5) { if (ms > 3000) throw new TimeoutException(); Thread.Sleep(5); }
        return operation.GetResults();             // throws if Windows could not answer
    }

    static string NowPlaying()
    {
        lock (mediaLock)
        {
            if (media == null) media = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            var session = media.GetSessions().FirstOrDefault(s => s.SourceAppUserModelId.IndexOf("spotube", StringComparison.OrdinalIgnoreCase) >= 0);
            if (session == null) return "{\"active\":false}";
            var song = Wait(session.TryGetMediaPropertiesAsync());
            var time = session.GetTimelineProperties();
            bool playing = session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            double position = time.Position.TotalSeconds;
            if (playing)
            {
                double age = (DateTimeOffset.Now - time.LastUpdatedTime).TotalSeconds;
                if (age > 0 && age < 3600) position += age;
            }
            return "{\"active\":true,\"playing\":" + (playing ? "true" : "false") + ",\"title\":" + Quote(song.Title) + ",\"artist\":" + Quote(song.Artist) + ",\"album\":" + Quote(song.AlbumTitle)
                + ",\"position\":" + position.ToString("0.###", CultureInfo.InvariantCulture) + ",\"duration\":" + time.EndTime.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture) + "}";
        }
    }

    static string Quote(string text)
    {
        var s = new StringBuilder("\"");
        foreach (char c in text ?? "") if (c == '"' || c == '\\') s.Append('\\').Append(c); else if (c < ' ' || char.IsSurrogate(c)) s.Append("\\u").Append(((int)c).ToString("x4")); else s.Append(c);
        return s.Append('"').ToString();
    }

    /* ----- Windows ----- */
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct PropertyKey { public Guid Format; public uint Id; }
    [StructLayout(LayoutKind.Sequential)] struct PropVariant { public ushort Type; public ushort A, B, C; public IntPtr Text; public IntPtr Rest; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropVariant value);
        void SetValue(ref PropertyKey key, ref PropVariant value);
        void Commit();
    }
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int how);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
}
