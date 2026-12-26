using System;
using System.Collections;
using System.Text;
using UnityEngine;
using NativeWebSocket;

public class DiscordCommandReader : MonoBehaviour
{
    [Header("Discord Settings")]
    [Tooltip("Your Discord Bot Token from the Developer Portal")]
    public string botToken = "YOUR_BOT_TOKEN_HERE";

    [Tooltip("The Channel ID where players type commands")]
    public string targetChannelId = "YOUR_CHANNEL_ID_HERE";

    private WebSocket websocket;
    private StreamerBotListener listener;
    private Coroutine heartbeatCoroutine;
    private int? lastSequence = null;

    // Intents: Guilds (1 << 0 = 1) + GuildMessages (1 << 9 = 512) + MessageContent (1 << 15 = 32768) = 33281
    private const int GATEWAY_INTENTS = 33281;

    // Helper classes for Unity's JsonUtility
    [Serializable]
    private class GatewayPayload
    {
        public int op;
        public int? s;
        public string t;
    }

    [Serializable]
    private class HelloEvent { public HelloData d; }
    [Serializable]
    private class HelloData { public int heartbeat_interval; }

    [Serializable]
    private class MessageCreateEvent { public MessageData d; }
    [Serializable]
    private class MessageData
    {
        public string channel_id;
        public string content;
        public AuthorData author;
    }
    [Serializable]
    private class AuthorData
    {
        public string username;
        public bool bot;
    }

    async void Start()
    {
        listener = GetComponent<StreamerBotListener>();
        if (listener == null)
            listener = StreamerBotListener.Instance;
        if (listener == null)
        {
            Debug.LogError("[DiscordCommandReader] Add StreamerBotListener on the same GameObject.");
            return;
        }

        string envToken = System.Environment.GetEnvironmentVariable("DISCORD_API");
        if (!string.IsNullOrWhiteSpace(envToken))
            botToken = envToken.Trim();

        string envChannel = System.Environment.GetEnvironmentVariable("DISCORD_CHANNEL");
        if (!string.IsNullOrWhiteSpace(envChannel))
            targetChannelId = envChannel.Trim();

        if (string.IsNullOrWhiteSpace(botToken) || botToken == "YOUR_BOT_TOKEN_HERE")
        {
            Debug.LogError("[DiscordCommandReader] Set DISCORD_API.");
            return;
        }

        if (string.IsNullOrWhiteSpace(targetChannelId) || targetChannelId == "YOUR_CHANNEL_ID_HERE")
        {
            Debug.LogError("[DiscordCommandReader] Set DISCORD_CHANNEL.");
            return;
        }

        // Connect directly to Discord's WebSocket Gateway
        websocket = new WebSocket("wss://gateway.discord.gg/?v=10&encoding=json");

        websocket.OnOpen += () =>
        {
            Debug.Log("Connected to Discord Gateway!");
        };

        websocket.OnMessage += (bytes) =>
        {
            string rawJson = Encoding.UTF8.GetString(bytes);
            HandleGatewayPayload(rawJson);
        };

        websocket.OnError += (e) => Debug.LogError("Discord Gateway Error: " + e);
        websocket.OnClose += (e) =>
        {
            Debug.Log("Disconnected from Discord Gateway.");
            if (heartbeatCoroutine != null) StopCoroutine(heartbeatCoroutine);
        };

        await websocket.Connect();
    }

    void Update()
    {
        // NativeWebSocket dispatches messages directly onto Unity's Main Thread
#if !UNITY_WEBGL || UNITY_EDITOR
        websocket?.DispatchMessageQueue();
#endif
    }

    private void HandleGatewayPayload(string rawJson)
    {
        GatewayPayload payload = JsonUtility.FromJson<GatewayPayload>(rawJson);
        if (payload == null) return;

        // Track sequence number for heartbeats
        if (payload.s.HasValue && payload.s.Value > 0)
        {
            lastSequence = payload.s.Value;
        }

        // op 10 = HELLO (Discord tells us how often to heartbeat, then we send IDENTIFY)
        if (payload.op == 10)
        {
            HelloEvent hello = JsonUtility.FromJson<HelloEvent>(rawJson);
            float intervalSeconds = hello.d.heartbeat_interval / 1000f;

            if (heartbeatCoroutine != null) StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = StartCoroutine(HeartbeatLoop(intervalSeconds));

            SendIdentify();
        }
        // op 0 = DISPATCH (Actual events like MESSAGE_CREATE)
        else if (payload.op == 0 && payload.t == "MESSAGE_CREATE")
        {
            MessageCreateEvent msgEvent = JsonUtility.FromJson<MessageCreateEvent>(rawJson);
            if (msgEvent?.d == null) return;

            // Ignore bots and other channels
            if (msgEvent.d.author != null && msgEvent.d.author.bot) return;
            if (msgEvent.d.channel_id != targetChannelId) return;

            string username = msgEvent.d.author != null ? msgEvent.d.author.username : "Unknown";
            string message = msgEvent.d.content.Trim();

            ProcessChatMessage(username, message);
        }
    }

    private void SendIdentify()
    {
        string identifyJson = $@"{{
            ""op"": 2,
            ""d"": {{
                ""token"": ""{botToken}"",
                ""intents"": {GATEWAY_INTENTS},
                ""properties"": {{
                    ""os"": ""windows"",
                    ""browser"": ""unity"",
                    ""device"": ""unity""
                }}
            }}
        }}";

        websocket.SendText(identifyJson);
    }

    private IEnumerator HeartbeatLoop(float intervalSeconds)
    {
        while (websocket != null && websocket.State == WebSocketState.Open)
        {
            yield return new WaitForSeconds(intervalSeconds);
            string seqValue = lastSequence.HasValue ? lastSequence.Value.ToString() : "null";
            websocket.SendText($"{{\"op\": 1, \"d\": {seqValue}}}");
        }
    }

    private void ProcessChatMessage(string username, string message)
    {
        if (string.IsNullOrWhiteSpace(message) || !message.StartsWith("!"))
            return;

        Debug.Log($"[DiscordCommandReader] {username}: {message}");
        listener.ReceiveChat(message, "discord:" + username);
    }

    private async void OnApplicationQuit()
    {
        if (heartbeatCoroutine != null) StopCoroutine(heartbeatCoroutine);
        if (websocket != null)
        {
            await websocket.Close();
        }
    }
}

