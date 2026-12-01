using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using GameCore;
using GameCoreServer;

// Local guild + raid test server for the Godot prototype's HTTP adapter (not the game's server/).
//   dotnet run --project godot/core/Game.Core.Server                      http://localhost:8790, files in ./guild-server-data
//   dotnet run --project godot/core/Game.Core.Server -- --port 8791 --dir C:\temp\guild
// It runs the same in-process stub the prototype uses (LocalGuildService) behind the GuildApi endpoints, on this
// machine's clock. Point the game at it with  -- --guild-url=http://localhost:8790  (or Staff ▸ Server ▸ Use HTTP).
// Ctrl+C stops it; the guild and raid ledger stay in the data folder.

int port = 8790;
string dir = "guild-server-data";
for (int i = 0; i < args.Length - 1; i++)
{
    if (args[i] == "--port" && int.TryParse(args[i + 1], out int p)) port = p;
    if (args[i] == "--dir") dir = args[i + 1];
}
dir = Path.GetFullPath(dir);
Directory.CreateDirectory(dir);

var service = new LocalGuildService(
    new FileGuildStore(Path.Combine(dir, "guild.json")),
    () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    new FileGuildStore(Path.Combine(dir, "raids.json")))
{
    ResearchStore = new FileGuildStore(Path.Combine(dir, "research.json")), // research progress (POST /api/research/*)
};
if (service.UnavailableReason != null) Console.Error.WriteLine($"guild.json not loaded: {service.UnavailableReason} (the file is left as it is)");
if (service.RaidUnavailableReason != null) Console.Error.WriteLine($"raids.json not loaded: {service.RaidUnavailableReason} (the file is left as it is)");
if (service.ResearchUnavailableReason != null) Console.Error.WriteLine($"research.json not loaded: {service.ResearchUnavailableReason} (the file is left as it is)");

using var host = new GuildHttpHost(service, $"http://localhost:{port}/");
try { host.Start(); }
catch (HttpListenerException e)
{
    Console.Error.WriteLine($"Cannot listen on port {port}: {e.Message}. Try another port with --port.");
    return 1;
}
Console.WriteLine($"Guild test server on {host.BaseUrl}  (data: {dir})");
Console.WriteLine("Endpoints (POST JSON): " + string.Join(", ", GuildApi.Paths));
Console.WriteLine("Ctrl+C to stop.");

var quit = new ManualResetEventSlim();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; quit.Set(); };
quit.Wait();
service.Flush();
service.FlushRaids();
Console.WriteLine($"Stopped after {host.Served} requests.");
return 0;
