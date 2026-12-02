using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using ChatLib;

namespace ChatServer
{
    public class ServerForm : Form
    {
        private ChatCore _chat;
        private BotResponder _bot;
        private bool _isBotMode;

        private NumericUpDown nudPort;
        private Button btnStart;
        private RadioButton rbHuman, rbBot;
        private RichTextBox rtbLog;
        private TextBox txtMessage;
        private Button btnSend, btnBye;
        private Label lblStatus;

        public ServerForm()
        {
            Text = "Сервер чата";
            Size = new Size(600, 500);
            StartPosition = FormStartPosition.CenterScreen;
            FormClosing += (s, e) => _chat?.Disconnect();

            // Верхняя панель
            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 100 };

            var lblPort = new Label { Text = "Порт:", Location = new Point(10, 10) };
            nudPort = new NumericUpDown { Location = new Point(50, 10), Width = 80, Minimum = 1024, Maximum = 65535, Value = 8080 };

            btnStart = new Button { Text = "Запустить сервер", Location = new Point(150, 8), Width = 120 };
            btnStart.Click += async (s, e) => await StartServer();

            var lblMode = new Label { Text = "Режим:", Location = new Point(10, 40) };
            rbHuman = new RadioButton { Text = "Человек", Location = new Point(60, 38), Checked = true };
            rbBot = new RadioButton { Text = "Компьютер", Location = new Point(150, 38) };

            lblStatus = new Label { Text = "Сервер не запущен", Location = new Point(10, 70), Width = 500 };

            pnlTop.Controls.AddRange(new Control[] { lblPort, nudPort, btnStart, lblMode, rbHuman, rbBot, lblStatus });

            // Центральная панель (лог)
            rtbLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true
            };

            // Нижняя панель
            var pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 60 };

            txtMessage = new TextBox { Location = new Point(10, 10), Width = 350 };
            txtMessage.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) await SendCurrentMessage(); };

            btnSend = new Button { Text = "Отправить", Location = new Point(370, 8), Width = 100, Enabled = false };
            btnSend.Click += async (s, e) => await SendCurrentMessage();

            btnBye = new Button { Text = "Попрощаться (Bye)", Location = new Point(480, 8), Width = 100, Enabled = false };
            btnBye.Click += async (s, e) => await SendBye();

            pnlBottom.Controls.AddRange(new Control[] { txtMessage, btnSend, btnBye });

            // Сборка формы
            Controls.Add(rtbLog);
            Controls.Add(pnlBottom);
            Controls.Add(pnlTop);

            // Инициализация
            _chat = new ChatCore();
            _bot = new BotResponder();

            // Подписка на события
            _chat.OnMessageReceived += msg => Invoke((Action)(() => OnIncomingMessage(msg)));
            _chat.OnStatusChanged += status => Invoke((Action)(() => lblStatus.Text = status));
            _chat.OnDisconnected += () => Invoke((Action)(OnDisconnect));
        }

        private async Task StartServer()
        {
            _isBotMode = rbBot.Checked;
            btnStart.Enabled = false;
            nudPort.Enabled = false;
            rbHuman.Enabled = false;
            rbBot.Enabled = false;

            AppendLog($"[Сервер] Запущен в режиме: {(_isBotMode ? "КОМПЬЮТЕР" : "ЧЕЛОВЕК")}");
            await _chat.StartServerAsync((int)nudPort.Value);

            btnSend.Enabled = !_isBotMode;
            btnBye.Enabled = true;
            txtMessage.Enabled = !_isBotMode;
        }

        private async Task SendCurrentMessage()
        {
            if (string.IsNullOrWhiteSpace(txtMessage.Text)) return;
            var text = txtMessage.Text.Trim();
            await _chat.SendMessageAsync(text);
            AppendLog($"[Сервер -> Клиент]: {text}");
            txtMessage.Clear();
        }

        private async Task SendBye()
        {
            await _chat.SendMessageAsync("Bye");
            AppendLog("[Сервер -> Клиент]: Bye");
            AppendLog("[Сервер] Соединение завершено по нашей инициативе.");
            _chat.Disconnect();
        }

        private async void OnIncomingMessage(string message)
        {
            AppendLog($"[Клиент -> Сервер]: {message}");

            if (message.Trim().Equals("Bye", StringComparison.OrdinalIgnoreCase))
            {
                AppendLog("[Сервер] Клиент попрощался. Соединение закрыто.");
                return;
            }

            if (_isBotMode && _chat.IsConnected)
            {
                await Task.Delay(500);
                var reply = _bot.GetRandomPhrase();
                await _chat.SendMessageAsync(reply);
                AppendLog($"[Сервер-бот -> Клиент]: {reply}");
            }
        }

        private void OnDisconnect()
        {
            btnSend.Enabled = false;
            btnBye.Enabled = false;
            txtMessage.Enabled = false;
            btnStart.Enabled = true;
            nudPort.Enabled = true;
            rbHuman.Enabled = true;
            rbBot.Enabled = true;
        }


        private void AppendLog(string text)
        {
            rtbLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}\n");
            rtbLog.ScrollToCaret();
        }
    }
}
