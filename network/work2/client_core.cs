using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;
using Messenger.Shared;

namespace Messenger.Client
{
    public class ClientCore
    {
        private TcpClient? _client;
        private StreamReader? _reader;


        public event Action<string>? OnMessageReceived;
        public event Action<string>? OnSystemMessage;
        public event Action? OnDisconnected;

        public bool IsConnected => _client?.Connected ?? false;

        public async Task<bool> ConnectAsync(string serverIp, int port, string userName, List<MessageType> subscriptions)
        {
            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(serverIp, port);
                
                var stream = _client.GetStream();
                _reader = new StreamReader(stream);

                var msg = new NetworkMessage
                {
                    Command = "SUBSCRIBE",
                    Content = userName,
                    Subscriptions = subscriptions
                };

                var writer = new StreamWriter(stream) { AutoFlush = true };
                await writer.WriteLineAsync(JsonHelper.Serialize(msg));

                OnSystemMessage?.Invoke("Успешное подключение к серверу.");
                

                _ = ListenForMessagesAsync();
                return true;
            }
            catch (Exception ex)
            {
                OnSystemMessage?.Invoke($"Ошибка подключения: {ex.Message}");
                return false;
            }
        }

        private async Task ListenForMessagesAsync()
        {
            try
            {
                while (_client?.Connected == true)
                {
                    var json = await _reader!.ReadLineAsync();
                    if (json == null) break;

                    var msg = JsonHelper.Deserialize(json);
                    if (msg == null) continue;

                    if (msg.Command == "KICK")
                    {
                        OnSystemMessage?.Invoke($"СЕРВЕР: {msg.Content}");
                        Disconnect();
                        break;
                    }
                    else if (msg.Command == "MSG")
                    {

                        string prefix = msg.Type == MessageType.Emergency ? $"[{msg.Type}] ";
                        OnMessageReceived?.Invoke($"{prefix}{msg.Content}");
                    }
                }
            }
            catch (ObjectDisposedException) { }
            catch (Exception) { }
            finally
            {
                Disconnect();
            }
        }

        public void Disconnect()
        {
            if (_client != null)
            {
                _client.Close();
                _client = null;
                OnDisconnected?.Invoke();
            }
        }
    }
}
