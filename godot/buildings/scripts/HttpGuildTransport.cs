using System;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using GameCore;

namespace SecondCrownBuildings;

/// <summary>
/// The network half of the HTTP guild adapter: POSTs a <see cref="GuildHttpRequest"/> body to <c>{BaseUrl}{Path}</c>
/// with System.Net.Http and hands back the status and body. Parsing, failures and authority live in the core's
/// <see cref="RemoteGuildService"/>. The request runs off the main thread (ConfigureAwait(false)); the caller's
/// <c>await</c> in <see cref="Main"/> resumes on Godot's main thread, so nodes are only touched there.
/// Throws when nothing came back (no route, refused, timeout after <see cref="Timeout"/>).
/// Raid-defender notices ("notifications" in a fetch reply, server/notices.mjs) are copied into <see cref="Notices"/>
/// as the reply arrives; the core never sees them, and <see cref="Main"/> drains the queue on the main thread.
/// </summary>
public sealed class HttpGuildTransport : IGuildTransport, IDisposable
{
    private readonly HttpClient _http;

    public string Endpoint { get; }

    /// <summary>Defender notices from replies, oldest first (filled off the main thread, drained on it).</summary>
    public ConcurrentQueue<DefenderNotice> Notices { get; } = new();
    public TimeSpan Timeout => _http.Timeout;

    /// <param name="baseUrl">"http://localhost:8790" or "http://129.153.17.72:8787" (no trailing slash needed).</param>
    public HttpGuildTransport(string baseUrl, int timeoutMs = GuildServiceConfig.DefaultTimeoutMs)
    {
        Endpoint = baseUrl.TrimEnd('/');
        _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMilliseconds(Math.Clamp(timeoutMs, 500, 60_000)),
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SecondCrownPrototype/0.3");
    }

    /// <summary>
    /// POSTs the body. A request with a <see cref="GuildHttpRequest.Bearer"/> token carries
    /// <c>Authorization: Bearer &lt;token&gt;</c> (set per request, never on the shared client); without one no
    /// Authorization header is sent, so the server falls back to the body's "actor".
    /// </summary>
    public async Task<GuildHttpResponse> Send(GuildHttpRequest request)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, Endpoint + request.Path)
        {
            Content = new StringContent(request.Body, Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrEmpty(request.Bearer))
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.Bearer);
        using var response = await _http.SendAsync(message).ConfigureAwait(false);
        string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
            foreach (var notice in DefenderNotice.FromReply(body)) Notices.Enqueue(notice);
        return new GuildHttpResponse((int)response.StatusCode, body);
    }

    public void Dispose() => _http.Dispose();
}
