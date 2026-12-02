using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ChatShared
{

    public enum MessageType
    {
        Register,           // регистрация
        Login,              // вход
        PublicMessage,      // сообщение в общий чат
        PrivateMessage,     // личное сообщение
        CreateRoom,         // создать комнату
        JoinRoom,           // войти в комнату
        RoomMessage,        // сообщение в комнату
        KickUser,           // кикнуть пользователя
        BanUser,            // бан навсегда
        TempBanUser,        // временный бан
        GetUsers,           // получить список пользователей
        GetRooms,           // получить список комнат
        AdminLogin,         // вход как админ


        AuthResult,         // результат авторизации
        ChatMessage,        // сообщение чата
        UserList,           // список пользователей
        RoomList,           // список комнат
        SystemMessage,      // системное сообщение
        Banned              // сообщение о бане
    }

    public class NetworkMessage
    {
        public MessageType Type { get; set; }
        public string Sender { get; set; } = "";
        public string Receiver { get; set; } = "";  
        public string Content { get; set; } = "";
        public string Password { get; set; } = "";
        public int BanMinutes { get; set; }
        public List<string> List { get; set; } = new();
    }

    public static class JsonHelper
    {
        public static string Serialize(NetworkMessage msg) => JsonSerializer.Serialize(msg);
        public static NetworkMessage? Deserialize(string json) => 
            JsonSerializer.Deserialize<NetworkMessage>(json);
    }
}
