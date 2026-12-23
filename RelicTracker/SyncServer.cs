using System;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RelicTracker;

/// <summary>
/// A read-only HTTP server on the loopback address. It uses a plain socket because HttpListener depends on
/// http.sys, which is unreliable under Wine. Any web page can reach this port, so requests need the token.
/// </summary>
public sealed class SyncServer : IDisposable
{
    private const int MaxRequestBytes = 16 * 1024;
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(5);

    private readonly TcpListener listener;
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim slots = new(8);
    private readonly byte[] expectedAuthorization;
    private readonly Func<string?> getSnapshot;

    /// <exception cref="SocketException">The port is already in use.</exception>
    public SyncServer(int port, string token, Func<string?> getSnapshot)
    {
        this.getSnapshot = getSnapshot;
        expectedAuthorization = Encoding.ASCII.GetBytes($"Bearer {token}");
        listener = new TcpListener(IPAddress.Loopback, port);
        listener.Start();
        _ = Task.Run(AcceptLoop);
    }

    public static string NewToken() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    public void Dispose()
    {
        stop.Cancel();
        listener.Stop();
    }

    private async Task AcceptLoop()
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await slots.WaitAsync(stop.Token);
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync(stop.Token);
                }
                catch
                {
                    slots.Release();
                    throw;
                }

                _ = Handle(client);
            }
            catch (SocketException) when (!stop.IsCancellationRequested)
            {
                // The browser gave up before the connection was accepted.
            }
            catch (Exception) when (stop.IsCancellationRequested)
            {
                return;
            }
        }
    }

    private async Task Handle(TcpClient client)
    {
        try
        {
            using (client)
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
            {
                timeout.CancelAfter(RequestTimeout);
                var stream = client.GetStream();
                var request = await ReadHead(stream, timeout.Token);
                if (request != null)
                    await stream.WriteAsync(Respond(request), timeout.Token);
            }
        }
        catch (Exception)
        {
            // A broken connection only affects that one request; the page asks again.
        }
        finally
        {
            slots.Release();
        }
    }

    private static async Task<string?> ReadHead(NetworkStream stream, CancellationToken cancel)
    {
        var buffer = new byte[MaxRequestBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(length), cancel);
            if (read == 0) return null;
            length += read;
            var end = buffer.AsSpan(0, length).IndexOf("\r\n\r\n"u8);
            if (end >= 0) return Encoding.ASCII.GetString(buffer, 0, end);
        }

        return null;
    }

    private byte[] Respond(string head)
    {
        var lines = head.Split("\r\n");
        var requestLine = lines[0].Split(' ');
        if (requestLine.Length != 3) return Response("400 Bad Request");
        if (requestLine[1] != "/v1/state") return Response("404 Not Found");
        if (requestLine[0] == "OPTIONS") return Response("204 No Content");
        if (requestLine[0] != "GET") return Response("405 Method Not Allowed");

        var authorization = "";
        foreach (var line in lines)
            if (line.StartsWith("Authorization:", StringComparison.OrdinalIgnoreCase))
                authorization = line["Authorization:".Length..].Trim();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(authorization), expectedAuthorization))
            return Response("401 Unauthorized");

        return getSnapshot() is { } json ? Response("200 OK", json) : Response("503 Service Unavailable");
    }

    private static byte[] Response(string status, string body = "")
    {
        var content = Encoding.UTF8.GetBytes(body);
        var head = $"HTTP/1.1 {status}\r\n" +
                   "Access-Control-Allow-Origin: *\r\n" +
                   "Access-Control-Allow-Headers: Authorization\r\n" +
                   "Access-Control-Allow-Methods: GET\r\n" +
                   "Access-Control-Allow-Private-Network: true\r\n" +
                   "Cache-Control: no-store\r\n" +
                   "Content-Type: application/json; charset=utf-8\r\n" +
                   (status.StartsWith("204") ? "" : $"Content-Length: {content.Length}\r\n") +
                   "Connection: close\r\n\r\n";
        return [.. Encoding.ASCII.GetBytes(head), .. content];
    }
}
