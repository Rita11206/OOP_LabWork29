using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LabWork29
{
    public partial class Form1 : Form
    {
        bool alive = false;
        UdpClient client;
        int localPort;
        int remotePort;
        const int TTL = 20;
        string host;
        IPAddress groupAddress;
        string userName;

        // Елементи інтерфейсу
        TextBox userNameTextBox, addressTextBox, portTextBox, chatTextBox, messageTextBox;
        Button loginButton, logoutButton, fontButton, saveLogButton, sendButton;

        public Form1()
        {
            InitializeUI(); // Програмне створення інтерфейсу
            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            chatTextBox.ReadOnly = true;
        }

        // --- 1. Ініціалізація простого інтерфейсу ---
        private void InitializeUI()
        {
            this.Text = "UDP Chat - ЛР 29";
            this.Size = new Size(460, 530);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            // Налаштування
            this.Controls.Add(new Label() { Text = "Ім'я:", Location = new Point(10, 15), AutoSize = true });
            userNameTextBox = new TextBox() { Location = new Point(50, 10), Width = 100 };

            this.Controls.Add(new Label() { Text = "IP:", Location = new Point(160, 15), AutoSize = true });
            addressTextBox = new TextBox() { Text = "235.5.5.1", Location = new Point(185, 10), Width = 100 };

            this.Controls.Add(new Label() { Text = "Порт:", Location = new Point(295, 15), AutoSize = true });
            portTextBox = new TextBox() { Text = "8001", Location = new Point(335, 10), Width = 50 };

            // Кнопки керування
            loginButton = new Button() { Text = "Вхід", Location = new Point(10, 40), Width = 70 };
            loginButton.Click += loginButton_Click;

            logoutButton = new Button() { Text = "Вихід", Location = new Point(90, 40), Width = 70 };
            logoutButton.Click += logoutButton_Click;

            fontButton = new Button() { Text = "Шрифт", Location = new Point(170, 40), Width = 70 };
            fontButton.Click += fontButton_Click;

            saveLogButton = new Button() { Text = "Зберегти лог", Location = new Point(250, 40), Width = 100 };
            saveLogButton.Click += saveLogButton_Click;

            // Чат та повідомлення
            chatTextBox = new TextBox() { Location = new Point(10, 70), Width = 420, Height = 350, Multiline = true, ScrollBars = ScrollBars.Vertical };
            messageTextBox = new TextBox() { Location = new Point(10, 430), Width = 330 };

            sendButton = new Button() { Text = "Відправити", Location = new Point(350, 428), Width = 80 };
            sendButton.Click += sendButton_Click;

            this.Controls.AddRange(new Control[] { userNameTextBox, addressTextBox, portTextBox, loginButton, logoutButton, fontButton, saveLogButton, chatTextBox, messageTextBox, sendButton });
            this.FormClosing += Form1_FormClosing;
        }

        // --- Логіка чату ---
        private void loginButton_Click(object sender, EventArgs e)
        {
            userName = userNameTextBox.Text;
            host = addressTextBox.Text;

            if (string.IsNullOrWhiteSpace(userName))
            {
                MessageBox.Show("Введіть ім'я користувача!");
                return;
            }

            if (!int.TryParse(portTextBox.Text, out localPort))
                localPort = 8001;

            remotePort = localPort;

            try
            {
                client = new UdpClient(localPort);
                groupAddress = IPAddress.Parse(host);
                client.JoinMulticastGroup(groupAddress, TTL);

                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                string message = userName + " увійшов(ла) в чат";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);

                loginButton.Enabled = false;
                logoutButton.Enabled = true;
                sendButton.Enabled = true;
                userNameTextBox.ReadOnly = true;
                addressTextBox.ReadOnly = true;
                portTextBox.ReadOnly = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void ReceiveMessages()
        {
            alive = true;
            try
            {
                while (alive)
                {
                    IPEndPoint remoteIp = null;
                    byte[] data = client.Receive(ref remoteIp);
                    string message = Encoding.Unicode.GetString(data);

                    this.Invoke(new MethodInvoker(() =>
                    {
                        string time = DateTime.Now.ToShortTimeString();
                        chatTextBox.Text = time + " " + message + "\r\n" + chatTextBox.Text;
                    }));
                }
            }
            catch (ObjectDisposedException)
            {
                if (!alive) return;
                throw;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void sendButton_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(messageTextBox.Text)) return;

                string message = String.Format("{0}: {1}", userName, messageTextBox.Text);
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);
                messageTextBox.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void logoutButton_Click(object sender, EventArgs e)
        {
            ExitChat();
        }

        private void ExitChat()
        {
            if (!alive) return;
            string message = userName + " покидає чат";
            byte[] data = Encoding.Unicode.GetBytes(message);
            client.Send(data, data.Length, host, remotePort);
            client.DropMulticastGroup(groupAddress);
            alive = false;
            client.Close();

            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            userNameTextBox.ReadOnly = false;
            addressTextBox.ReadOnly = false;
            portTextBox.ReadOnly = false;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive) ExitChat();
        }

        // --- 2. Функція налаштування шрифтів ---
        private void fontButton_Click(object sender, EventArgs e)
        {
            using (FontDialog fontDialog = new FontDialog())
            {
                fontDialog.Font = chatTextBox.Font;
                if (fontDialog.ShowDialog() == DialogResult.OK)
                {
                    chatTextBox.Font = fontDialog.Font;
                    messageTextBox.Font = fontDialog.Font;
                }
            }
        }

        // --- 3. Функція зберігання лога чату у текстовий файл ---
        private void saveLogButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(chatTextBox.Text))
            {
                MessageBox.Show("Чат порожній, немає чого зберігати.");
                return;
            }

            using (SaveFileDialog saveFileDialog = new SaveFileDialog())
            {
                saveFileDialog.Filter = "Text Files (*.txt)|*.txt";
                saveFileDialog.DefaultExt = "txt";
                saveFileDialog.FileName = "ChatLog.txt";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    File.WriteAllText(saveFileDialog.FileName, chatTextBox.Text);
                    MessageBox.Show("Лог чату успішно збережено!", "Успіх", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }
    }
}