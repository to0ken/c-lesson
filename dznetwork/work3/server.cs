using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ChatShared;

namespace ChatServer
{
    class User
    {
        public string Name { get; set; } = "";
        public string Password { get; set; } = "";
        public TcpClient Client { get; set; }
        public StreamWriter Writer { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsBanned { get; set; }
        public DateTime? BanUntil { get; set; }
        public string CurrentRoom { get; set; } = "General";
    }

    class Room
    {
        public string Name { get; set; } = "";
        public HashSet<string> Members { get; set; } = new();
    }

    class Server
    {
        private const int Port = 8080;
        private const string AdminPassword = "admin123";
        
        private readonly ConcurrentDictionary<string, User> _users = new();
        private readonly ConcurrentDictionary<string, Room> _rooms = new();
        private readonly HashSet<string> _bannedWords = new(StringComparer.OrdinalIgnoreCase)
        {
            "дурак", "идиот", "тупой", "сиксевен", "бурмалдин"
        };
        private readonly List<string> _censorshipLog = new();

        public async Task RunAsync()
        {
            // Создаём комнату по умолчанию
            _rooms["General"] = new Room { Name = "General" };

            var listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            Console.WriteLine($"Сервер чата запущен на порту {Port}");
            Console.WriteLine($"Пароль админа: {AdminPassword}");
            Console.WriteLine($"Запрещённые слова: {string.Join(", ", _bannedWords)}\n");

            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = HandleClientAsync(client);
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            var stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };
            User? user = null;

            try
            {
                while (true)
                {
                    var json = await reader.ReadLineAsync();
                    if (json == null) break;

                    var msg = JsonHelper.Deserialize(json);
                    if (msg == null) continue;

                    switch (msg.Type)
                    {
                        case MessageType.Register:
                            await HandleRegister(msg, writer);
                            break;

                        case MessageType.Login:
                            user = await HandleLogin(msg, writer, client);
                            break;

                        case MessageType.AdminLogin:
                            user = await HandleAdminLogin(msg, writer, client);
                            break;

                        case MessageType.PublicMessage:
                            if (user != null) await HandlePublicMessage(user, msg);
                            break;

                        case MessageType.PrivateMessage:
                            if (user != null) await HandlePrivateMessage(user, msg);
                            break;

                        case MessageType.CreateRoom:
                            if (user != null) await HandleCreateRoom(user, msg);
                            break;

                        case MessageType.JoinRoom:
                            if (user != null) HandleJoinRoom(user, msg);
                            break;

                        case MessageType.RoomMessage:
                            if (user != null) await HandleRoomMessage(user, msg);
                            break;

                        case MessageType.GetUsers:
                            if (user?.IsAdmin == true) await SendUserList(user);
                            break;

                        case MessageType.GetRooms:
                            if (user != null) await SendRoomList(user);
                            break;

                        case MessageType.BanUser:
                            if (user?.IsAdmin == true) HandleBan(msg, permanent: true);
                            break;

                        case MessageType.TempBanUser:
                            if (user?.IsAdmin == true) HandleBan(msg, permanent: false);
                            break;

                        case MessageType.KickUser:
                            if (user?.IsAdmin == true) await HandleKick(msg);
                            break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
            finally
            {
                if (user != null)
                {
                    _users.TryRemove(user.Name, out _);
                    await BroadcastSystemAsync($"{user.Name} вышел из чата", user.CurrentRoom);
                }
                client.Close();
            }
        }

        private async Task HandleRegister(NetworkMessage msg, StreamWriter writer)
        {
            if (_users.ContainsKey(msg.Sender))
            {
                await SendToUser(writer, MessageType.AuthResult, "Пользователь уже существует");
                return;
            }
            _users[msg.Sender] = new User 
            { 
                Name = msg.Sender, 
                Password = msg.Password,
                Writer = writer
            };
            await SendToUser(writer, MessageType.AuthResult, "Регистрация успешна! Теперь войдите.");
            Log($"Новый пользователь: {msg.Sender}");
        }

        private async Task<User?> HandleLogin(NetworkMessage msg, StreamWriter writer, TcpClient client)
        {
            if (!_users.TryGetValue(msg.Sender, out var user))
            {
                await SendToUser(writer, MessageType.AuthResult, "Пользователь не найден");
                return null;
            }
            if (user.Password != msg.Password)
            {
                await SendToUser(writer, MessageType.AuthResult, "Неверный пароль");
                return null;
            }
            if (user.IsBanned || (user.BanUntil.HasValue && user.BanUntil > DateTime.Now))
            {
                var remaining = user.BanUntil.HasValue 
                    ? (user.BanUntil.Value - DateTime.Now).TotalMinutes 
                    : -1;
                await SendToUser(writer, MessageType.Banned, 
                    remaining > 0 ? $"Вы забанены. Осталось: {remaining:F0} мин" : "Вы забанены навсегда");
                return null;
            }

            user.Client = client;
            user.Writer = writer;
            await SendToUser(writer, MessageType.AuthResult, $"Добро пожаловать, {user.Name}!");
            await BroadcastSystemAsync($"{user.Name} вошёл в чат", "General");
            Log($"Вошёл: {user.Name}");
            return user;
        }

        private async Task<User?> HandleAdminLogin(NetworkMessage msg, StreamWriter writer, TcpClient client)
        {
            if (msg.Password != AdminPassword)
            {
                await SendToUser(writer, MessageType.AuthResult, "Неверный пароль админа");
                return null;
            }
            var admin = new User
            {
                Name = msg.Sender,
                IsAdmin = true,
                Client = client,
                Writer = writer
            };
            _users[msg.Sender] = admin;
            await SendToUser(writer, MessageType.AuthResult, "Вход администратора выполнен");
            Log($"Вошёл админ: {msg.Sender}");
            return admin;
        }

        private async Task HandlePublicMessage(User user, NetworkMessage msg)
        {
            var censored = ApplyCensorship(msg.Content, user.Name);
            await BroadcastAsync(user.Name, censored, user.CurrentRoom);
        }

        private async Task HandlePrivateMessage(User user, NetworkMessage msg)
        {
            if (!_users.TryGetValue(msg.Receiver, out var target))
            {
                await SendToUser(user.Writer, MessageType.SystemMessage, 
                    $"Пользователь {msg.Receiver} не найден");
                return;
            }
            var censored = ApplyCensorship(msg.Content, user.Name);
            
            var response = new NetworkMessage
            {
                Type = MessageType.ChatMessage,
                Sender = user.Name,
                Content = $"[ЛС от {user.Name}]: {censored}"
            };
            await target.Writer.WriteLineAsync(JsonHelper.Serialize(response));
            await SendToUser(user.Writer, MessageType.ChatMessage, 
                $"[ЛС для {msg.Receiver}]: {censored}");
        }

        private async Task HandleCreateRoom(User user, NetworkMessage msg)
        {
            if (_rooms.ContainsKey(msg.Content))
            {
                await SendToUser(user.Writer, MessageType.SystemMessage, "Комната уже существует");
                return;
            }
            _rooms[msg.Content] = new Room { Name = msg.Content };
            await SendToUser(user.Writer, MessageType.SystemMessage, $"Комната '{msg.Content}' создана");
            Log($"{user.Name} создал комнату {msg.Content}");
        }

        private void HandleJoinRoom(User user, NetworkMessage msg)
        {
            if (!_rooms.ContainsKey(msg.Content))
            {
                SendToUser(user.Writer, MessageType.SystemMessage, "Комната не найдена").Wait();
                return;
            }
            var oldRoom = user.CurrentRoom;
            _rooms[oldRoom].Members.Remove(user.Name);
            user.CurrentRoom = msg.Content;
            _rooms[msg.Content].Members.Add(user.Name);
            SendToUser(user.Writer, MessageType.SystemMessage, $"Вы вошли в комнату '{msg.Content}'").Wait();
        }

        private async Task HandleRoomMessage(User user, NetworkMessage msg)
        {
            var censored = ApplyCensorship(msg.Content, user.Name);
            await BroadcastAsync(user.Name, censored, msg.Receiver);
        }

        private void HandleBan(NetworkMessage msg, bool permanent)
        {
            if (!_users.TryGetValue(msg.Receiver, out var target)) return;
            
            if (permanent)
            {
                target.IsBanned = true;
                Log($"Админ забанил {msg.Receiver} НАВСЕГДА");
            }
            else
            {
                target.BanUntil = DateTime.Now.AddMinutes(msg.BanMinutes);
                Log($"Админ забанил {msg.Receiver} на {msg.BanMinutes} мин");
            }
            
            SendToUser(target.Writer, MessageType.Banned, 
                permanent ? "Вы забанены навсегда" : $"Вы забанены на {msg.BanMinutes} мин").Wait();
            target.Client.Close();
        }

        private async Task HandleKick(NetworkMessage msg)
        {
            if (!_users.TryGetValue(msg.Receiver, out var target)) return;
            await SendToUser(target.Writer, MessageType.SystemMessage, "Вы были кикнуты администратором");
            target.Client.Close();
            Log($"Админ кикнул {msg.Receiver}");
        }

        private async Task SendUserList(User admin)
        {
            var list = _users.Keys.Where(k => k != admin.Name).ToList();
            var msg = new NetworkMessage { Type = MessageType.UserList, List = list };
            await admin.Writer.WriteLineAsync(JsonHelper.Serialize(msg));
        }

        private async Task SendRoomList(User user)
        {
            var list = _rooms.Keys.ToList();
            var msg = new NetworkMessage { Type = MessageType.RoomList, List = list };
            await user.Writer.WriteLineAsync(JsonHelper.Serialize(msg));
        }

        private string ApplyCensorship(string text, string sender)
        {
            var result = text;
            bool hasBadWord = false;
            foreach (var word in _bannedWords)
            {
                if (text.Contains(word, StringComparison.OrdinalIgnoreCase))
                {
                    result = result.Replace(word, new string('#', word.Length), StringComparison.OrdinalIgnoreCase);
                    hasBadWord = true;
                }
            }
            if (hasBadWord)
            {
                var logEntry = $"[{DateTime.Now:HH:mm:ss}] {sender}: {text}";
                _censorshipLog.Add(logEntry);
                Console.WriteLine($"⚠ ЦЕНЗУРА: {logEntry}");
            }
            return result;
        }

        private async Task BroadcastAsync(string sender, string message, string room)
        {
            if (!_rooms.TryGetValue(room, out var roomObj)) return;
            
            var msg = new NetworkMessage
            {
                Type = MessageType.ChatMessage,
                Sender = sender,
                Receiver = room,
                Content = message
            };
            var json = JsonHelper.Serialize(msg);

            foreach (var user in _users.Values.Where(u => u.CurrentRoom == room))
            {
                try { await user.Writer.WriteLineAsync(json); } catch { }
            }
        }

        private async Task BroadcastSystemAsync(string message, string room)
        {
            var msg = new NetworkMessage
            {
                Type = MessageType.SystemMessage,
                Content = message
            };
            var json = JsonHelper.Serialize(msg);

            foreach (var user in _users.Values.Where(u => u.CurrentRoom == room))
            {
                try { await user.Writer.WriteLineAsync(json); } catch { }
            }
        }

        private async Task SendToUser(StreamWriter writer, MessageType type, string content)
        {
            var msg = new NetworkMessage { Type = type, Content = content };
            await writer.WriteLineAsync(JsonHelper.Serialize(msg));
        }

        private void Log(string msg) => Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {msg}");
    }

    class Program
    {
        static async Task Main() => await new Server().RunAsync();
    }
}
