using System;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab16
{
    public partial class Form1 : Form
    {
        TextBox userNameTextBox, messageTextBox;
        RichTextBox chatTextBox;
        Button loginButton, logoutButton, sendButton;

        bool alive = false;
        UdpClient client;
        const int LOCALPORT = 8001;
        const int REMOTEPORT = 8001;
        const int TTL = 20;
        const string HOST = "235.5.5.1";
        IPAddress groupAddress;
        string userName;

        public Form1()
        {
            this.Text = "UDP Чат";
            this.Size = new Size(400, 430);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormClosing += Form1_FormClosing;

            InitUI();
        }

        private void InitUI()
        {
            Label lblName = new Label() { Text = "Введіть ім'я:", Left = 10, Top = 15, Width = 80 };
            userNameTextBox = new TextBox() { Left = 100, Top = 12, Width = 100 };

            loginButton = new Button() { Text = "Вхід", Left = 210, Top = 10, Width = 75 };
            loginButton.Click += loginButton_Click;

            logoutButton = new Button() { Text = "Вихід", Left = 295, Top = 10, Width = 75, Enabled = false };
            logoutButton.Click += logoutButton_Click;

            chatTextBox = new RichTextBox() { Left = 10, Top = 40, Width = 360, Height = 250, ReadOnly = true, BackColor = Color.White };

            messageTextBox = new TextBox() { Left = 10, Top = 300, Width = 270, Height = 70, Multiline = true };

            sendButton = new Button() { Text = "Відправити", Left = 290, Top = 300, Width = 80, Height = 70, Enabled = false };
            sendButton.Click += sendButton_Click;

            this.Controls.AddRange(new Control[] { lblName, userNameTextBox, loginButton, logoutButton, chatTextBox, messageTextBox, sendButton });

            groupAddress = IPAddress.Parse(HOST);
        }

        private void loginButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(userNameTextBox.Text))
            {
                MessageBox.Show("Спочатку введіть ім'я!");
                return;
            }

            userName = userNameTextBox.Text;
            userNameTextBox.ReadOnly = true;

            try
            {
                client = new UdpClient();
                client.ExclusiveAddressUse = false;
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                client.Client.Bind(new IPEndPoint(IPAddress.Any, LOCALPORT));
                client.JoinMulticastGroup(groupAddress, TTL);

                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                string message = userName + " увійшов(ла) в чат";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, HOST, REMOTEPORT);

                loginButton.Enabled = false;
                logoutButton.Enabled = true;
                sendButton.Enabled = true;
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
                client.Send(data, data.Length, HOST, REMOTEPORT);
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
            string message = userName + " залишає чат";
            byte[] data = Encoding.Unicode.GetBytes(message);
            client.Send(data, data.Length, HOST, REMOTEPORT);
            client.DropMulticastGroup(groupAddress);

            alive = false;
            client.Close();

            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;
            userNameTextBox.ReadOnly = false;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive)
                ExitChat();
        }
    }
}