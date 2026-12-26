using System;
using System.Text;
using UnityEngine;
using NativeWebSocket;

public class TwitchCommandReader : MonoBehaviour
{
    [Header("Twitch Settings")]
    [Tooltip("Your Twitch channel name in lowercase. TWITCH_CHANNEL in .env overrides this when set.")]
    public string channelName = "your_channel_name";

    private WebSocket websocket;
    private StreamerBotListener listener;

    async void Start()
    {
        listener = GetComponent<StreamerBotListener>();
        if (listener == null)
            listener = StreamerBotListener.Instance;
        if (listener == null)
        {
            Debug.LogError("[TwitchCommandReader] Add StreamerBotListener on the same GameObject.");
            return;
        }

        string envChannel = Environment.GetEnvironmentVariable("TWITCH_CHANNEL");
        if (!string.IsNullOrWhiteSpace(envChannel))
            channelName = envChannel.Trim();

        if (string.IsNullOrWhiteSpace(channelName) || channelName == "your_channel_name")
        {
            Debug.LogError("[TwitchCommandReader] Set channelName or TWITCH_CHANNEL.");
            return;
        }

        websocket = new WebSocket("wss://irc-ws.chat.twitch.tv:443");

        websocket.OnOpen += () =>
        {
            Debug.Log("Connected to Twitch IRC!");
            string anonUser = "justinfan" + UnityEngine.Random.Range(10000, 99999);
            websocket.SendText("PASS SCHMOOPIIE");
            websocket.SendText($"NICK {anonUser}");
            websocket.SendText($"JOIN #{channelName.ToLower()}");
        };

        websocket.OnMessage += (bytes) =>
        {
            string rawMessage = Encoding.UTF8.GetString(bytes);
            string[] lines = rawMessage.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
                HandleRawIRC(line);
        };

        websocket.OnError += (e) => Debug.LogError("Twitch IRC Error: " + e);
        websocket.OnClose += (e) => Debug.Log("Disconnected from Twitch IRC.");

        await websocket.Connect();
    }

    void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        websocket?.DispatchMessageQueue();
#endif
    }

    private void HandleRawIRC(string raw)
    {
        if (raw.StartsWith("PING"))
        {
            websocket.SendText("PONG :tmi.twitch.tv");
            return;
        }

        // :username!username@username.tmi.twitch.tv PRIVMSG #channel :!command args
        if (!raw.Contains("PRIVMSG"))
            return;

        int userEnd = raw.IndexOf('!');
        if (userEnd <= 1)
            return;

        string username = raw.Substring(1, userEnd - 1);
        int msgStart = raw.IndexOf("PRIVMSG");
        int textStart = raw.IndexOf(':', msgStart);
        if (msgStart < 0 || textStart < 0 || textStart + 1 >= raw.Length)
            return;

        string message = raw.Substring(textStart + 1).Trim();
        ProcessChatMessage(username, message);
    }

    private void ProcessChatMessage(string username, string message)
    {
        if (string.IsNullOrWhiteSpace(message) || !message.StartsWith("!"))
            return;

        Debug.Log($"[TwitchCommandReader] {username}: {message}");
        listener.ReceiveChat(message, "twitch:" + username);
    }

    private async void OnApplicationQuit()
    {
        if (websocket != null)
            await websocket.Close();
    }
}
