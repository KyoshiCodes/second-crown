#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GameCore;

namespace GameCoreServer;

/// <summary>
/// A small HTTP host for <see cref="GuildApi"/>: it moves request and reply strings between an HttpListener and an
/// <see cref="IGuildService"/> (the test server passes <see cref="LocalGuildService"/>). Requests are answered one at a
/// time, so the service never sees two at once. <c>GET /</c> answers a plain-text index (a quick "is it up?" check in
/// a browser). Also compiled into the Godot prototype for its <c>-- --guild</c> check.
/// </summary>
public sealed class GuildHttpHost : IDisposable
{
    private readonly HttpListener _listener = new();
    private readonly IGuildService _service;
    private readonly CancellationTokenSource _stop = new();
    private Task? _loop;

    /// <summary>Requests answered so far.</summary>
    public int Served { get; private set; }

    /// <summary>
    /// Optional game accounts: token → account id (null = unknown token). When set, the host behaves like the Node
    /// server: a request with <c>Authorization: Bearer &lt;token&gt;</c> plays as that account, an unknown token is answered
    /// 401, and a request with no Authorization header uses the body's "actor". When null (the default dev server) tokens
    /// are ignored and "actor" is always used.
    /// </summary>
    public Func<string, string?>? Accounts { get; set; }

    /// <summary>The Authorization header of the last POST (null when it had none), for checks.</summary>
    public string? LastAuthorization { get; private set; }

    /// <summary>The base URL clients use ("http://localhost:8790").</summary>
    public string BaseUrl { get; }

    /// <param name="prefix">An HttpListener prefix ending in '/', e.g. "http://localhost:8790/".</param>
    public GuildHttpHost(IGuildService service, string prefix)
    {
        _service = service;
        if (!prefix.EndsWith('/')) prefix += "/";
        _listener.Prefixes.Add(prefix);
        BaseUrl = prefix.TrimEnd('/');
    }

    /// <summary>Starts listening. Throws HttpListenerException when the port is taken or the prefix is not allowed.</summary>
    public void Start()
    {
        _listener.Start();
        _loop = Task.Run(Loop);
    }

    private async Task Loop()
    {
        while (!_stop.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync(); }
            catch (Exception) when (_stop.IsCancellationRequested || !_listener.IsListening) { return; }
            catch (HttpListenerException) { continue; }
            try { await Serve(ctx); }
            catch (Exception e) { Console.Error.WriteLine($"guild host: {e.Message}"); }
        }
    }

    private async Task Serve(HttpListenerContext ctx)
    {
        var req = ctx.Request;
        string path = req.Url?.AbsolutePath ?? "/";
        GuildHttpResponse reply;
        if (req.HttpMethod == "GET" && (path == "/" || path == "/api" || path == "/api/"))
            reply = new GuildHttpResponse(200, "Second Crown guild test server\nPOST JSON to:\n" + string.Join("\n", GuildApi.Paths) + "\n");
        else if (req.HttpMethod != "POST")
            reply = new GuildHttpResponse(405, "use POST");
        else
        {
            string body;
            using (var reader = new StreamReader(req.InputStream, Encoding.UTF8)) body = await reader.ReadToEndAsync();
            string? authorization = LastAuthorization = req.Headers["Authorization"];
            string? account = null;
            if (Accounts != null && authorization != null)
            {
                string token = authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? authorization[7..].Trim() : "";
                account = token.Length > 0 ? Accounts(token) : null;
            }
            reply = Accounts != null && authorization != null && account == null
                ? GuildApi.Unauthorized(path)
                : await GuildApi.Handle(_service, path, body, account);
        }
        Served++;
        byte[] bytes = Encoding.UTF8.GetBytes(reply.Body);
        ctx.Response.StatusCode = reply.Status;
        ctx.Response.ContentType = reply.Body.StartsWith('{') ? "application/json; charset=utf-8" : "text/plain; charset=utf-8";
        ctx.Response.ContentLength64 = bytes.Length;
        await ctx.Response.OutputStream.WriteAsync(bytes);
        ctx.Response.Close();
    }

    public void Dispose()
    {
        _stop.Cancel();
        try { _listener.Stop(); _listener.Close(); } catch (ObjectDisposedException) { }
        try { _loop?.Wait(1000); } catch (AggregateException) { }
    }
}

/// <summary>A JSON file for <see cref="LocalGuildService"/> on the test server (temp file + rename, like the prototype's).</summary>
public sealed class FileGuildStore : IGuildStore
{
    private readonly string _path;

    public FileGuildStore(string path) => _path = path;

    public string? Read() => File.Exists(_path) ? File.ReadAllText(_path) : null;

    public void Write(string text)
    {
        string tmp = $"{_path}.{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.WriteAllText(tmp, text);
            File.Move(tmp, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }
}
