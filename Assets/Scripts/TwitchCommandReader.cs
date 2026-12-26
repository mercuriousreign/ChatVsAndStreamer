using System;
using System.Text;
using UnityEngine;
using NativeWebSocket;

public class TwitchCommandReader : MonoBehaviour
{
    [Header("Twitch Settings")]
    [Tooltip("Your Twitch channel name in lowercase")]
    public string channelName = "your_channel_name";

    private WebSocket websocket;

    private StreamerBotMovement movementScript;

    async void Start()
    {
         channelName = System.Environment.GetEnvironmentVariable("TWITCH_CHANNEL");

        movementScript = GetComponent<StreamerBotMovement>();
        // Connect to Twitch's secure WebSocket IRC server
        websocket = new WebSocket("wss://irc-ws.chat.twitch.tv:443");

        websocket.OnOpen += () =>
        {
            Debug.Log("Connected to Twitch IRC!");
            // Anonymous read-only login requires no password or OAuth token
            string anonUser = "justinfan" + UnityEngine.Random.Range(10000, 99999);
            websocket.SendText("PASS SCHMOOPIIE");
            websocket.SendText($"NICK {anonUser}");
            websocket.SendText($"JOIN #{channelName.ToLower()}");
        };

        websocket.OnMessage += (bytes) =>
        {
            string rawMessage = Encoding.UTF8.GetString(bytes);

            // Handle multiple IRC lines bundled in a single WebSocket packet
            string[] lines = rawMessage.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                HandleRawIRC(line);
            }
        };

        websocket.OnError += (e) => Debug.LogError("Twitch IRC Error: " + e);
        websocket.OnClose += (e) => Debug.Log("Disconnected from Twitch IRC.");

        await websocket.Connect();
    }

    void Update()
    {
        // NativeWebSocket requires DispatchMessageQueue on non-WebGL platforms
#if !UNITY_WEBGL || UNITY_EDITOR
        websocket?.DispatchMessageQueue();
#endif
    }

    private void HandleRawIRC(string raw)
    {
        // 1. Reply to Twitch's heartbeat PING so you stay connected
        if (raw.StartsWith("PING"))
        {
            websocket.SendText("PONG :tmi.twitch.tv");
            return;
        }

        // 2. Filter for actual chat messages (PRIVMSG)
        // Raw format: :username!username@username.tmi.twitch.tv PRIVMSG #channel :!command args
        if (raw.Contains("PRIVMSG"))
        {
            int userEnd = raw.IndexOf('!');
            string username = raw.Substring(1, userEnd - 1);

            int msgStart = raw.IndexOf("PRIVMSG");
            int textStart = raw.IndexOf(':', msgStart) + 1;
            string message = raw.Substring(textStart).Trim();

            ProcessChatMessage(username, message);
        }
    }

    private void ProcessChatMessage(string username, string message)
    {
        // Only react to messages starting with '!'
        if (!message.StartsWith("!")) return;

        string[] parts = message.Split(' ');
        string command = parts[0].ToLower();
        string argument = parts.Length > 1 ? parts[1] : "";

        Debug.Log($"[Command] {username} made the player {argument}");
        if (movementScript != null)
        { movementScript.ParseUDPMessage(message); }

            // Trigger your game logic here (already safely on Unity's Main Thread)
            //switch (command)
            //{
            //    case "!jump":
            //        Debug.Log($"[Command] {username} made the player jump!");
            //        break;
            //    case "!spawn":
            //        Debug.Log($"[Command] {username} spawned: {argument}");
            //        break;
            //    case "!accel":
            //        Debug.Log($"[Command] {username} spawned: {argument}");
            //        if (movementScript != null)
            //            movementScript.ParseUDPMessage(message);
            //        break;
            //    case "!turn":
            //        Debug.Log($"[Command] {username} spawned: {argument}");
            //        if (movementScript != null)
            //            movementScript.ParseUDPMessage(message);
            //        break;

            //}
    }

    private async void OnApplicationQuit()
    {
        if (websocket != null)
        {
            await websocket.Close();
        }
    }
}
