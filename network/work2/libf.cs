using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Messenger.Shared
{
// 4
    public enum MessageType { News, Tech, Sports, Emergency }


    public class NetworkMessage
    {
        public string Command { get; set; } = ""; 
        public MessageType Type { get; set; }
        public string Content { get; set; } = "";
        public List<MessageType> Subscriptions { get; set; } = new();
    }

    public static class JsonHelper
    {
        private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };
        public static string Serialize(object obj) => JsonSerializer.Serialize(obj, Options);
        public static NetworkMessage? Deserialize(string json) => JsonSerializer.Deserialize<NetworkMessage>(json);
    }
}
