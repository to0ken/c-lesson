using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using Messenger.Shared;

namespace Messenger.Server
{
    public class ServerCore
    {
        private const int Port = 8080;
        private readonly TcpListener _listener;
        private readonly ConcurrentDictionary<TcpClient, ClientInfo> _clients = new();

        public event Action<string>? OnClientConnected;
        public event Action<string>? OnClientDisconnected;
        public event Action<string>? OnMessageSent;

        private class ClientInfo
        {
            public string Name { get; set; } = "Unknown";
            public List<MessageType> Subscriptions { get; set; } = new();
            public StreamWriter Writer { get; set; }
        }

        public ServerCore()
        {
            _listener = new TcpListener(IPAddress.Any, Port);
        }

        public async Task StartAsync()
        {
            _listener.Start();
            Log($"Сервер запущен на порту {Port}");

            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync();
                _ = HandleClientAsync(client);
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            var stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };
            var info = new ClientInfo { Writer = writer };

            try
            {

                var json = await reader.ReadLineAsync();
                if (string.IsNullOrEmpty(json)) return;

                var msg = JsonHelper.Deserialize(json);
                if (msg?.Command != "SUBSCRIBE") return;

                info.Name = msg.Content;
                info.Subscriptions = msg.Subscriptions;

                _clients[client] = info;
                OnClientConnected?.Invoke($"[{info.Name}] подключился. Подписки: {string.Join(", ", info.Subscriptions)}");

                // Цикл чтения (на случай, если клиент захочет отписаться или выйти)
                while (true)
                {
                    var line = await reader.ReadLineAsync();
                    if (line == null) break;
                    var req = JsonHelper.Deserialize(line);
                    if (req?.Command == "UNSUBSCRIBE")
                    {
                        info.Subscriptions = req.Subscriptions;
                        OnMessageSent?.Invoke($"[{info.Name}] обновил подписки.");
                    }
                }
            }
            catch (Exception) {}
            finally
            {
                _clients.TryRemove(client, out _);
                client.Close();
                OnClientDisconnected?.Invoke($"[{info.Name}] отключился");
            }
        }

        public async Task BroadcastAsync(MessageType type, string content)
        {
            bool isEmergency = (type == MessageType.Emergency);
            var msg = new NetworkMessage { Command = "MSG", Type = type, Content = content };
            string json = JsonHelper.Serialize(msg);

            foreach (var kvp in _clients)
            {
                var client = kvp.Key;
                var info = kvp.Value;


                if (isEmergency || info.Subscriptions.Contains(type))
                {
                    try
                    {
                        await info.Writer.WriteLineAsync(json);
                    }
                    catch
                    {
                    }
                }
            }
        }


        public async Task KickClientAsync(string clientName)
        {
            var target = _clients.FirstOrDefault(x => x.Value.Name.Equals(clientName, StringComparison.OrdinalIgnoreCase));
            if (target.Key == null)
            {
                return;
            }

            var kickMsg = new NetworkMessage { Command = "KICK", Content = "Вы были отключены администратором." };
            try
            {
                await target.Value.Writer.WriteLineAsync(JsonHelper.Serialize(kickMsg));
            }
            catch { }

            target.Key.Close(); 
            _clients.TryRemove(target.Key, out _);
        }

        private int CountReceivers(MessageType type)
        {
            return type == MessageType.Emergency 
                ? _clients.Count 
                : _clients.Values.Count(c => c.Subscriptions.Contains(type));
        }
    }
}
