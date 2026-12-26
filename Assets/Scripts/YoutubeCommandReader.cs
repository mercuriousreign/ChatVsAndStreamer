//using System.Collections.Concurrent;
//using System.Linq;
//using UnityEngine;
//using YTLiveChat.Contracts.Models;
//using YTLiveChat.Services;

//public struct PlayerCommand
//{
//    public string UserId;
//    public string DisplayName;
//    public string Action;
//}

//public class YoutubeCommandReader : MonoBehaviour
//{
//    [SerializeField] private string channelHandle = "@YourChannelHandle";
//    private readonly ConcurrentQueue<PlayerCommand> _commandQueue = new();
//    private IYTLiveChat _ytChat;

//    void Start()
//    {
//        // Assumes _ytChat is initialized via your service setup
//        _ytChat.ChatReceived += (_, e) =>
//        {
//            ChatItem item = e.ChatItem;

//            // Extract plain text from MessagePart[]
//            string rawText = string.Concat(
//                item.Message.OfType<TextPart>().Select(t => t.Text)
//            ).ToLower().Trim();

//            if (rawText is "up" or "down" or "left" or "right" or "a" or "b")
//            {
//                _commandQueue.Enqueue(new PlayerCommand
//                {
//                    UserId = item.Author.ChannelId,
//                    DisplayName = item.Author.Name,
//                    Action = rawText
//                });
//            }
//        };

//        _ytChat.Start(handle: channelHandle);
//    }

//    void Update()
//    {
//        while (_commandQueue.TryDequeue(out PlayerCommand cmd))
//        {
//            Debug.Log($"{cmd.DisplayName} ({cmd.UserId}) pressed {cmd.Action}");
//            // Apply cooldowns using cmd.UserId or display cmd.DisplayName in UI
//        }
//    }

//    void OnDestroy() => _ytChat?.Stop();
//}
