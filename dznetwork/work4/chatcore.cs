using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ChatLib
{

    public class ChatCore
    {
        private TcpClient? _client;
        private TcpListener? _listener;
        private StreamReader? _reader;
        private StreamWriter? _writer;
        private bool _isRunning;
        public event Action<string>? OnMessageReceived;
        public event Action<string>? OnStatusChanged;
        public event Action? OnDisconnected;
        public bool IsConnected => _client?.Connected ?? false;


        public async Task StartServerAsync(int port)
        {
            try
            {
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
                OnStatusChanged?.Invoke($"Сервер запущен на порту {port}. Ожидание клиента...");

                _client = await _listener.AcceptTcpClientAsync();
                InitStreams();
                _isRunning = true;
                OnStatusChanged?.Invoke($"Клиент подключился: {((IPEndPoint)_client.Client.RemoteEndPoint).Address}");
                _ = ReceiveLoopAsync();
            }
            catch (Exception ex)
            {
                OnStatusChanged?.Invoke($"Ошибка сервера: {ex.Message}");
            }
        }

        public async Task ConnectAsync(string ip, int port)
        {
            try
            {
                _client = new TcpClient();
                OnStatusChanged?.Invoke($"Подключение к {ip}:{port}...");
                await _client.ConnectAsync(ip, port);
                InitStreams();
                _isRunning = true;
                OnStatusChanged?.Invoke("Соединение установлено");
                _ = ReceiveLoopAsync();
            }
            catch (Exception ex)
            {
                OnStatusChanged?.Invoke($"Ошибка подключения: {ex.Message}");
            }
        }

        public async Task SendMessageAsync(string text)
        {
            if (_writer == null || !IsConnected) return;
            try
            {
                await _writer.WriteLineAsync(text);
            }
            catch (Exception ex)
            {
                OnStatusChanged?.Invoke($"Ошибка отправки: {ex.Message}");
                Disconnect();
            }
        }


        public void Disconnect()
        {
            _isRunning = false;
            try { _client?.Close(); } catch { }
            try { _listener?.Stop(); } catch { }
            _client = null;
            _listener = null;
            _reader = null;
            _writer = null;
            OnDisconnected?.Invoke();
        }

        private void InitStreams()
        {
            var stream = _client!.GetStream();
            _reader = new StreamReader(stream, Encoding.UTF8);
            _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
        }

        private async Task ReceiveLoopAsync()
        {
            try
            {
                while (_isRunning && _reader != null)
                {
                    var message = await _reader.ReadLineAsync();
                    if (message == null) break;

                    if (message.Trim().Equals("Bye", StringComparison.OrdinalIgnoreCase))
                    {
                        Disconnect();
                        break;
                    }
                }
            }
            catch (Exception) {}
            finally
            {
                if (_isRunning)
                {
                    OnStatusChanged?.Invoke("Соединение разорвано");
                    Disconnect();
                }
            }
        }
    }
}
