using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class DirectDiscordBot : MonoBehaviour
{
    [Header("Discord Settings")]
    [SerializeField] private string botToken = "YOUR_BOT_TOKEN";
    [SerializeField] private string targetChannelId = "YOUR_CHANNEL_ID";

    private ClientWebSocket ws;
    private CancellationTokenSource cts;
    private int? lastSequence = null;
    private readonly ConcurrentQueue<(string user, string cmd)> commandQueue = new();
    private readonly HashSet<string> validCommands = new() { "up", "down", "left", "right", "a", "b", "start" };

    async void Start()
    {
        cts = new CancellationTokenSource();
        ws = new ClientWebSocket();

        try
        {
            await ws.ConnectAsync(new Uri("wss://gateway.discord.gg/?v=10&encoding=json"), cts.Token);
            Debug.Log("Connected directly to Discord Gateway!");
            _ = ReceiveLoop();
        }
        catch (Exception e)
        {
            Debug.LogError($"Discord connection failed: {e.Message}");
        }
    }

    private async Task ReceiveLoop()
    {
        var buffer = new byte[8192];
        var sb = new StringBuilder();

        while (ws.State == WebSocketState.Open && !cts.IsCancellationRequested)
        {
            WebSocketReceiveResult result;
            sb.Clear();

            do
            {
                result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token);
                if (result.MessageType == WebSocketMessageType.Close) return;
                sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
            } while (!result.EndOfMessage);

            HandleGatewayPayload(sb.ToString());
        }
    }

    private void HandleGatewayPayload(string json)
    {
        var payload = JsonUtility.FromJson<GatewayPayload>(json);
        if (payload.s != 0) lastSequence = payload.s;

        // Op 10: Hello -> Start Heartbeat & Send Identify
        if (payload.op == 10)
        {
            int interval = payload.d.heartbeat_interval;
            _ = HeartbeatLoop(interval);
            _ = SendIdentify();
        }
        // Op 0: Dispatch Event -> Check for MESSAGE_CREATE
        else if (payload.op == 0 && payload.t == "MESSAGE_CREATE")
        {
            if (payload.d.channel_id != targetChannelId || payload.d.author.bot) return;

            string text = payload.d.content.Trim().ToLower();
            if (validCommands.Contains(text))
            {
                commandQueue.Enqueue((payload.d.author.username, text));
            }
        }
    }

    private async Task HeartbeatLoop(int intervalMs)
    {
        while (ws.State == WebSocketState.Open && !cts.IsCancellationRequested)
        {
            await Task.Delay(intervalMs, cts.Token);
            string seq = lastSequence.HasValue ? lastSequence.Value.ToString() : "null";
            await SendJson($"{{\"op\":1,\"d\":{seq}}}");
        }
    }

    private async Task SendIdentify()
    {
        // Intents: 33281 = Guilds (1) + GuildMessages (512) + MessageContent (32768)
        string identifyJson = $@"{{
            ""op"": 2,
            ""d"": {{
                ""token"": ""{botToken}"",
                ""intents"": 33281,
                ""properties"": {{ ""os"": ""windows"", ""browser"": ""unity"", ""device"": ""unity"" }}
            }}
        }}";
        await SendJson(identifyJson);
    }

    private async Task SendJson(string json)
    {
        if (ws.State != WebSocketState.Open) return;
        byte[] bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, cts.Token);
    }

    void Update()
    {
        while (commandQueue.TryDequeue(out var item))
        {
            Debug.Log($"[{item.user}] -> {item.cmd}");
            // Trigger your Unity movement / input here!
        }
    }

    async void OnDestroy()
    {
        cts?.Cancel();
        if (ws != null && ws.State == WebSocketState.Open)
            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Quit", CancellationToken.None);
    }

    // Minimal JSON mapping classes for Unity's built-in JsonUtility
    [Serializable] private class GatewayPayload { public int op; public int s; public string t; public EventData d; }
    [Serializable] private class EventData { public int heartbeat_interval; public string channel_id; public string content; public AuthorData author; }
    [Serializable] private class AuthorData { public string username; public bool bot; }
}
