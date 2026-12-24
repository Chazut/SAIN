using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SAIN.Helpers;
using SAIN.Preset.Shared.Models.WS;
using SPTushonka.Common.Http;

namespace SAIN.Preset.Server;

/// <summary>
/// Live preset sync with the server mod's websocket (/sain/websocket/).
/// SPT 5.0: websocket-sharp is gone, so this uses .NET's ClientWebSocket. Messages arrive on a worker thread and
/// are queued; <see cref="Resync"/> applies them on the main thread (no Unity calls off the main thread).
/// </summary>
public sealed class PresetSyncWebSocket
{
    private const int RECONNECT_DELAY_MS = 10_000;

    private static readonly ConcurrentQueue<SAINPresetSyncMessage> _pending = new();

    public static PresetSyncWebSocket Instance { get; private set; }

    private static bool _startAttempted;
    private static volatile bool _resyncRequested;

    public static void Start()
    {
        if (_startAttempted)
        {
            return;
        }

        _startAttempted = true;
        try
        {
            _ = new PresetSyncWebSocket();
        }
        catch (Exception ex)
        {
            Logger.LogWarning($"[SAIN] Preset sync unavailable: {ex.Message}");
        }
    }

    private readonly Uri _uri;
    private readonly CancellationTokenSource _cts = new();
    private volatile ClientWebSocket _webSocket;

    public bool Connected
    {
        get { return _webSocket?.State == WebSocketState.Open; }
    }

    public PresetSyncWebSocket()
    {
        Instance = this;

        string host = RequestHandler.Host.Replace("http", "ws");
        _uri = new Uri($"{host}/sain/websocket/");

        Task.Run(runLoop);
    }

    public void Close()
    {
        try
        {
            _cts.Cancel();
            _webSocket?.Abort();
        }
        catch (Exception ex)
        {
            Logger.LogDebug($"[SAIN] Error closing preset sync socket: {ex.Message}");
        }
    }

    private async Task runLoop()
    {
        CancellationToken token = _cts.Token;
        while (!token.IsCancellationRequested)
        {
            using (var socket = new ClientWebSocket())
            {
                _webSocket = socket;
                // The SPT server uses a self-signed certificate.
                socket.Options.RemoteCertificateValidationCallback = (_, _, _, _) => true;
                socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(15);
                try
                {
                    if (!string.IsNullOrEmpty(RequestHandler.SessionId))
                    {
                        // Use the same cookie as SPT's HTTP client so a save is not echoed to its sender.
                        socket.Options.Cookies = new CookieContainer();
                        socket.Options.Cookies.Add(_uri, new Cookie("PHPSESSID", RequestHandler.SessionId, "/sain/websocket/"));
                    }

                    await socket.ConnectAsync(_uri, token).ConfigureAwait(false);
                    _resyncRequested = true;
                    Logger.LogInfo("[SAIN] Preset sync socket connected; resyncing custom presets.");
                    await receiveLoop(socket, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Logger.LogDebug($"[SAIN] Preset sync socket error: {ex.Message}");
                }
            }
            _webSocket = null;

            try
            {
                await Task.Delay(RECONNECT_DELAY_MS, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private static async Task receiveLoop(ClientWebSocket socket, CancellationToken token)
    {
        var buffer = new byte[16 * 1024];
        using var message = new MemoryStream();
        while (socket.State == WebSocketState.Open && !token.IsCancellationRequested)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token).ConfigureAwait(false);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                return;
            }
            message.Write(buffer, 0, result.Count);
            if (!result.EndOfMessage)
            {
                continue;
            }
            if (result.MessageType == WebSocketMessageType.Text)
            {
                onMessage(Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length));
            }
            message.SetLength(0);
        }
    }

    private static void onMessage(string data)
    {
        if (string.IsNullOrEmpty(data))
        {
            return;
        }

        try
        {
            var message = SAINJson.Deserialize<SAINPresetSyncMessage>(data);
            if (message == null)
            {
                return;
            }

            if (message.Change != EPresetSyncChange.ConfigChanged && string.IsNullOrEmpty(message.PresetName))
            {
                return;
            }

            _pending.Enqueue(message);
        }
        catch (Exception ex)
        {
            Logger.LogError($"[SAIN] Malformed preset sync message: {ex.Message}");
        }
    }

    public static void Resync()
    {
        if (_resyncRequested)
        {
            _resyncRequested = false;
            try
            {
                PresetSync.ResyncCustomPresets();
                PresetSync.ApplyRemoteConfigChange();
                PresetSync.RefreshTactics();
            }
            catch (Exception ex)
            {
                Logger.LogError($"[SAIN] Preset resync after connect failed: {ex.Message}");
            }
        }

        // A change that happened in raid is applied once the raid ends.
        PresetSync.ProcessDeferred();

        while (_pending.TryDequeue(out var message))
        {
            try
            {
                if (message.Change == EPresetSyncChange.TacticsChanged)
                {
                    PresetSync.RefreshTactics();
                }
                else if (message.Change == EPresetSyncChange.ConfigChanged)
                {
                    PresetSync.ApplyRemoteConfigChange();
                }
                else
                {
                    PresetSync.ApplyRemoteChange(message);
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"[SAIN] Failed to apply pushed change '{message.PresetName}': {ex}");
            }
        }
    }
}
