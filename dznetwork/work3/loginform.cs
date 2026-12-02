using System;
using System.Drawing;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ChatShared;

namespace ChatClient
{
    public class LoginForm : Form
    {
        private TextBox txtLogin, txtPassword;
        private Button btnLogin, btnRegister, btnAdmin;
        private Label lblStatus;

        public LoginForm()
        {
            Text = "Вход в чат";
            Size = new Size(350, 250);
            StartPosition = FormStartPosition.CenterScreen;

            var lblLogin = new Label { Text = "Логин:", Location = new Point(20, 20), AutoSize = true };
            txtLogin = new TextBox { Location = new Point(100, 17), Width = 200 };

            var lblPass = new Label { Text = "Пароль:", Location = new Point(20, 60), AutoSize = true };
            txtPassword = new TextBox { Location = new Point(100, 57), Width = 200, UseSystemPasswordChar = true };

            btnLogin = new Button { Text = "Войти", Location = new Point(20, 100), Width = 90 };
            btnLogin.Click += async (s, e) => await TryLogin(false);

            btnRegister = new Button { Text = "Регистрация", Location = new Point(120, 100), Width = 100 };
            btnRegister.Click += async (s, e) => await TryLogin(true);

            btnAdmin = new Button { Text = "Войти как админ", Location = new Point(20, 140), Width = 280 };
            btnAdmin.Click += async (s, e) => await TryAdminLogin();

            lblStatus = new Label { Text = "", Location = new Point(20, 180), Width = 300, ForeColor = Color.Red };

            Controls.AddRange(new Control[] { lblLogin, txtLogin, lblPass, txtPassword, 
                btnLogin, btnRegister, btnAdmin, lblStatus });
        }

        private async Task TryLogin(bool isRegister)
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblStatus.Text = "Заполните все поля";
                return;
            }

            try
            {
                var client = new TcpClient();
                await client.ConnectAsync("127.0.0.1", 8080);
                var stream = client.GetStream();
                var reader = new StreamReader(stream);
                var writer = new StreamWriter(stream) { AutoFlush = true };

                var msg = new NetworkMessage
                {
                    Type = isRegister ? MessageType.Register : MessageType.Login,
                    Sender = txtLogin.Text,
                    Password = txtPassword.Text
                };
                await writer.WriteLineAsync(JsonHelper.Serialize(msg));

                var response = await reader.ReadLineAsync();
                var respMsg = JsonHelper.Deserialize(response);

                if (respMsg?.Type == MessageType.AuthResult)
                {
                    if (respMsg.Content.Contains("успешн") || respMsg.Content.Contains("Добро пожаловать"))
                    {
                        Hide();
                        var chatForm = new ChatForm(client, reader, writer, txtLogin.Text, isAdmin: false);
                        chatForm.FormClosed += (s, e) => Show();
                        chatForm.Show();
                    }
                    else
                    {
                        lblStatus.Text = respMsg.Content;
                        client.Close();
                    }
                }
                else if (respMsg?.Type == MessageType.Banned)
                {
                    lblStatus.Text = respMsg.Content;
                    client.Close();
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Ошибка: {ex.Message}";
            }
        }

        private async Task TryAdminLogin()
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblStatus.Text = "Введите логин и пароль админа";
                return;
            }

            try
            {
                var client = new TcpClient();
                await client.ConnectAsync("127.0.0.1", 8080);
                var stream = client.GetStream();
                var reader = new StreamReader(stream);
                var writer = new StreamWriter(stream) { AutoFlush = true };

                var msg = new NetworkMessage
                {
                    Type = MessageType.AdminLogin,
                    Sender = txtLogin.Text,
                    Password = txtPassword.Text
                };
                await writer.WriteLineAsync(JsonHelper.Serialize(msg));

                var response = await reader.ReadLineAsync();
                var respMsg = JsonHelper.Deserialize(response);

                if (respMsg?.Content.Contains("администратора") == true)
                {
                    Hide();
                    var adminForm = new AdminForm(client, reader, writer, txtLogin.Text);
                    adminForm.FormClosed += (s, e) => Show();
                    adminForm.Show();
                }
                else
                {
                    lblStatus.Text = respMsg?.Content ?? "Ошибка входа";
                    client.Close();
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Ошибка: {ex.Message}";
            }
        }
    }
}
