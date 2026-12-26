using System;
using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using UnityEngine;
using YTLiveChat.Contracts;
using YTLiveChat.Contracts.Models;
using YTLiveChat.Contracts.Services;
using YTLiveChat.Services;

public class YoutubeCommandReader : MonoBehaviour
{
    [SerializeField]
    [Tooltip("YouTube channel handle, including @. YOUTUBE_CHANNEL in .env overrides this when set.")]
    private string channelHandle = "@YourChannelHandle";

    private IYTLiveChat ytChat;
    private HttpClient httpClient;
    private StreamerBotListener listener;

    void Start()
    {
        listener = GetComponent<StreamerBotListener>();
        if (listener == null)
            listener = StreamerBotListener.Instance;
        if (listener == null)
        {
            Debug.LogError("[YoutubeCommandReader] Add StreamerBotListener on the same GameObject.");
            return;
        }

        string envHandle = Environment.GetEnvironmentVariable("YOUTUBE_CHANNEL");
        if (!string.IsNullOrWhiteSpace(envHandle))
            channelHandle = envHandle.Trim();

        if (string.IsNullOrWhiteSpace(channelHandle) || channelHandle == "@YourChannelHandle")
        {
            Debug.LogError("[YoutubeCommandReader] Set channelHandle or YOUTUBE_CHANNEL.");
            return;
        }

        if (!channelHandle.StartsWith("@"))
            channelHandle = "@" + channelHandle;

        try
        {
            var options = new YTLiveChatOptions
            {
                YoutubeBaseUrl = "https://www.youtube.com",
                RequestFrequency = 1000
            };
            httpClient = new HttpClient { BaseAddress = new Uri(options.YoutubeBaseUrl) };
            var ytHttpClient = new YTHttpClient(httpClient, NullLogger<YTHttpClient>.Instance);
            ytChat = new YTLiveChat.Services.YTLiveChat(options, ytHttpClient, NullLogger<YTLiveChat.Services.YTLiveChat>.Instance);

            ytChat.ChatReceived += OnChatReceived;
            ytChat.ErrorOccurred += OnChatError;
            ytChat.ChatStopped += (_, e) => Debug.Log("[YoutubeCommandReader] Chat stopped: " + e.Reason);
            ytChat.Start(handle: channelHandle);
            Debug.Log("[YoutubeCommandReader] Listening to " + channelHandle);
        }
        catch (Exception e)
        {
            Debug.LogError("[YoutubeCommandReader] Could not start: " + e.Message);
        }
    }

    // ChatReceived can fire off the main thread. ReceiveChat only queues the line.
    void OnChatReceived(object sender, ChatReceivedEventArgs e)
    {
        ChatItem item = e?.ChatItem;
        if (item == null)
            return;

        string message = ReadMessage(item);
        if (string.IsNullOrWhiteSpace(message) || !message.StartsWith("!"))
            return;

        string name = item.Author != null && !string.IsNullOrWhiteSpace(item.Author.Name)
            ? item.Author.Name
            : item.Author != null ? item.Author.ChannelId : "youtube";

        listener.ReceiveChat(message, "youtube:" + name);
    }

    void OnChatError(object sender, ErrorOccurredEventArgs e)
    {
        Exception error = e != null ? e.GetException() : null;
        Debug.LogWarning("[YoutubeCommandReader] " + (error != null ? error.Message : "Unknown error"));
    }

    static string ReadMessage(ChatItem item)
    {
        if (item.Message == null || item.Message.Length == 0)
            return "";

        var text = new StringBuilder();
        foreach (MessagePart part in item.Message)
        {
            if (part is TextPart textPart)
                text.Append(textPart.Text);
            else if (part is EmojiPart emojiPart)
                text.Append(emojiPart.EmojiText ?? emojiPart.Alt ?? "");
        }

        return text.ToString().Trim();
    }

    void OnDestroy()
    {
        if (ytChat != null)
        {
            ytChat.ChatReceived -= OnChatReceived;
            ytChat.ErrorOccurred -= OnChatError;
            ytChat.Stop();
        }

        httpClient?.Dispose();
        httpClient = null;
    }
}
