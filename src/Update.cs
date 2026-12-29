using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Leistenhelden;

enum UpState { Idle, Checking, Current, Found, Loading, Failed }

/// <summary>Eine Veröffentlichung auf GitHub, die zu dieser Programmdatei passt</summary>
sealed record Release(Version Version, string Page, string Url, string Sha256, long Size);

/// <summary>
/// Sucht auf GitHub nach einer neueren Version und tauscht auf Wunsch die Programmdatei aus.
/// Gefragt wird nur nach der neuesten Veröffentlichung, übertragen wird nichts über den Spieler.
/// Installiert wird nie von allein, immer erst nach einem Klick.
/// </summary>
sealed class Updater : IDisposable
{
    public const string Repo = "Delido/leistenhelden", ExeName = "Leistenhelden.exe", Home = "https://github.com/" + Repo;
    const long MaxSize = 400L << 20;
    public static readonly Version Mine = Clean(Assembly.GetExecutingAssembly().GetName().Version!);

    /// <summary>Nur für Tests: anderer Server, und auch das nur auf diesem Rechner und mit eigenem Spielstandordner</summary>
    static readonly string? TestServer = Save.Test && Environment.GetEnvironmentVariable("TD_UPDATE") is { } t && t.StartsWith("http://127.0.0.1:") ? t : null;
    static string Api => TestServer != null ? TestServer + "/latest" : $"https://api.github.com/repos/{Repo}/releases/latest";
    static string Files => TestServer != null ? TestServer + "/" : Home + "/releases/download/";

    readonly HttpClient _http = new() { Timeout = Timeout.InfiniteTimeSpan }; readonly CancellationTokenSource _stop = new(); readonly Func<Settings> _set; readonly Action _saveNow, _quit;
    public UpState State { get; private set; } public Release? New { get; private set; } public string Error { get; private set; } = ""; public int Percent { get; private set; }
    /// <summary>Etwas hat sich geändert, die Anzeige soll nachziehen</summary>
    public event Action? Changed; public event Action<Release>? Found;

    public Updater(Func<Settings> set, Action saveNow, Action quit)
    {
        _set = set; _saveNow = saveNow; _quit = quit; _http.DefaultRequestHeaders.UserAgent.ParseAdd("Leistenhelden/" + Mine); _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json, application/octet-stream");
    }

    static Version Clean(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));
    void Set(UpState s, string error = "") { State = s; Error = error; Changed?.Invoke(); }

    /// <summary>Läuft im Hintergrund mit: kurz nach dem Start und dann alle zwölf Stunden</summary>
    public async Task Watch()
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(TestServer != null ? 2 : 20), _stop.Token); Sweep();
            while (true) { if (_set().AutoUpdate && State is not (UpState.Loading or UpState.Checking)) await Check(true); await Task.Delay(TimeSpan.FromHours(12), _stop.Token); }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Fragt GitHub. quiet: eine fehlende Verbindung stört beim automatischen Suchen nicht</summary>
    public async Task Check(bool quiet = false)
    {
        if (State is UpState.Checking or UpState.Loading) return; var known = New?.Version; Set(UpState.Checking);
        try
        {
            using var time = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token); time.CancelAfter(TimeSpan.FromSeconds(20)); using var r = await _http.GetAsync(Api, time.Token);
            if (r.StatusCode == System.Net.HttpStatusCode.NotFound) { New = null; Set(UpState.Current); return; }   // noch nichts veröffentlicht
            r.EnsureSuccessStatusCode(); New = Read(await r.Content.ReadAsStringAsync(time.Token), Mine, Files);
            Set(New != null ? UpState.Found : UpState.Current); if (New != null && New.Version != known) Found?.Invoke(New);
        }
        catch (Exception) when (_stop.IsCancellationRequested) { }
        catch (Exception e) { Program.Log("Updatesuche: " + e.Message); if (New != null) Set(UpState.Found); else if (quiet) Set(UpState.Idle); else Set(UpState.Failed, "GitHub war nicht erreichbar. Versuch es später noch einmal."); }
    }

    /// <summary>Antwort von GitHub lesen. null = nichts Neueres. Nimmt nur Dateien aus dem eigenen Projekt und nur mit Prüfsumme.</summary>
    public static Release? Read(string json, Version mine, string files)
    {
        using var d = JsonDocument.Parse(json); var r = d.RootElement; if (r.TryGetProperty("draft", out var dr) && dr.GetBoolean() || r.TryGetProperty("prerelease", out var pr) && pr.GetBoolean()) return null;
        if (!Version.TryParse(r.GetProperty("tag_name").GetString()?.TrimStart('v'), out var v) || (v = Clean(v)) <= mine) return null;
        foreach (var a in r.GetProperty("assets").EnumerateArray())
        {
            if (a.GetProperty("name").GetString() != ExeName) continue; string url = a.GetProperty("browser_download_url").GetString() ?? "", sum = a.TryGetProperty("digest", out var g) ? g.GetString() ?? "" : ""; long size = a.GetProperty("size").GetInt64();
            if (!url.StartsWith(files, StringComparison.Ordinal)) throw new InvalidDataException("Die Datei liegt nicht im eigenen Projekt.");
            if (!sum.StartsWith("sha256:") || sum.Length != 71 || !sum[7..].All(char.IsAsciiHexDigit)) throw new InvalidDataException("Zur Datei fehlt die Prüfsumme.");
            if (size is <= 0 or > MaxSize) throw new InvalidDataException("Die Datei hat eine unerwartete Größe."); return new(v, $"{Home}/releases/tag/v{v}", url, sum[7..], size);
        }
        return null;
    }

    /// <summary>Selbst gebaute Fassungen bestehen aus vielen Dateien, die tauscht das Spiel nicht aus</summary>
    static string? Self => Environment.ProcessPath is { } p && Path.GetFileName(p).Equals(ExeName, StringComparison.OrdinalIgnoreCase) && !File.Exists(Path.ChangeExtension(p, ".dll")) ? p : null;
    public static void Browse(string url) { try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); } catch (Exception e) { Program.Log("Browser: " + e.Message); } }

    /// <summary>Laden, prüfen, Probelauf, Spielstand sichern, tauschen, neu starten. Geht etwas schief, bleibt alles beim Alten.</summary>
    public async Task Install()
    {
        if (New is not { } rel || State == UpState.Loading) return; if (Self is not { } exe) { Browse(rel.Page); return; }
        string fresh = exe + ".neu", old = exe + ".alt"; Percent = 0; Set(UpState.Loading);
        try
        {
            await Download(rel, fresh); var info = FileVersionInfo.GetVersionInfo(fresh);
            if (Clean(new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart)) != rel.Version) throw new InvalidDataException("Die geladene Datei hat eine andere Version als angekündigt.");
            _saveNow(); if (!await Probe(fresh)) throw new InvalidDataException("Die neue Version ist beim Probelauf nicht gestartet.");
            _saveNow(); Save.KeepForUpdate(Mine);
            File.Delete(old); File.Move(exe, old);   // Windows erlaubt das Umbenennen einer laufenden Datei
            try { File.Move(fresh, exe); Process.Start(new ProcessStartInfo(exe, "--updated") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! })!.Dispose(); }
            catch { File.Delete(exe); File.Move(old, exe); throw; }
        }
        catch (Exception) when (_stop.IsCancellationRequested) { Drop(fresh); return; }
        catch (Exception e)
        {
            Program.Log("Update: " + e); Drop(fresh); Set(UpState.Failed, e switch
            {
                InvalidDataException => e.Message + " Es wurde nichts verändert.", UnauthorizedAccessException => "Der Spielordner ist schreibgeschützt. Lade die neue Version von der Projektseite.",
                HttpRequestException or OperationCanceledException => "Der Download ist abgebrochen. Es wurde nichts verändert.", _ => "Das hat nicht geklappt, deine jetzige Version bleibt."
            }); return;
        }
        Program.Log($"Update von {Mine} auf {rel.Version}"); _quit();
    }

    async Task Download(Release rel, string to)
    {
        using var time = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token); time.CancelAfter(TimeSpan.FromMinutes(20));
        using var r = await _http.GetAsync(rel.Url, HttpCompletionOption.ResponseHeadersRead, time.Token); r.EnsureSuccessStatusCode(); await using var src = await r.Content.ReadAsStreamAsync(time.Token);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); long got = 0; var buf = new byte[1 << 17];
        await using (var f = new FileStream(to, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 17, true))
            while (await src.ReadAsync(buf, time.Token) is > 0 and var n)
            {
                if ((got += n) > rel.Size) throw new InvalidDataException("Die geladene Datei ist zu groß."); sha.AppendData(buf, 0, n); await f.WriteAsync(buf.AsMemory(0, n), time.Token);
                if ((int)(got * 100 / rel.Size) is var p && p != Percent) { Percent = p; Changed?.Invoke(); }
            }
        if (got != rel.Size || !Convert.ToHexString(sha.GetHashAndReset()).Equals(rel.Sha256, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Die geladene Datei ist beschädigt.");
    }

    /// <summary>Startet die neue Version unsichtbar mit einer Kopie des Spielstands. Erst wenn sie ihn lesen und das Menü aufbauen kann, wird getauscht.</summary>
    async Task<bool> Probe(string exe)
    {
        string copy = Path.Combine(Save.Dir, "probe.json"); File.Copy(Save.FileName, copy, true);
        try
        {
            using var p = Process.Start(new ProcessStartInfo(exe) { ArgumentList = { "--probe", copy }, UseShellExecute = false })!; using var time = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token); time.CancelAfter(TimeSpan.FromSeconds(90));
            try { await p.WaitForExitAsync(time.Token); return p.ExitCode == 0; } catch (OperationCanceledException) { p.Kill(); await p.WaitForExitAsync(); return false; }
        }
        finally { Drop(copy); }
    }

    static void Drop(string f) { try { File.Delete(f); } catch { } }
    /// <summary>Reste des letzten Updates wegräumen</summary>
    static void Sweep() { if (Self is { } exe) { Drop(exe + ".alt"); Drop(exe + ".neu"); } }
    public void Dispose() { _stop.Cancel(); _http.Dispose(); }
}
