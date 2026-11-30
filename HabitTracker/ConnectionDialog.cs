#nullable disable
using System;
using System.Windows.Forms;
using Npgsql;

namespace HabitTracker
{
    /// <summary>Окно «Подключение к базе данных»: появляется при первом запуске или если подключиться не удалось.</summary>
    public class ConnectionDialog : BaseDialog
    {
        private readonly TextBox txtHost;
        private readonly TextBox txtPort;
        private readonly TextBox txtDatabase;
        private readonly TextBox txtUser;
        private readonly TextBox txtPassword;

        public string ConnectionString { get; private set; }

        public ConnectionDialog() : base("Подключение к базе данных")
        {
            StartPosition = FormStartPosition.CenterScreen;

            txtHost = Add("Сервер", new TextBox { Text = "localhost" });
            txtPort = Add("Порт", new TextBox { Text = "5432" });
            txtDatabase = Add("База данных *", new TextBox());
            txtUser = Add("Пользователь *", new TextBox { Text = "postgres" });
            txtPassword = Add("Пароль", new TextBox { UseSystemPasswordChar = true });

            BtnOk.Text = "Подключиться";
            Finish();
            BtnOk.SetBounds(ClientSize.Width - 235, BtnOk.Top, 120, 34);
            Controls.Add(new Label
            {
                Text = "Те же данные, что и при входе в pgAdmin.",
                ForeColor = Theme.Muted,
                AutoSize = false,
                Left = 12,
                Top = BtnOk.Top + 8,
                Width = ClientSize.Width - 260,
                Height = 20
            });
        }

        protected override void OnSave()
        {
            string host = txtHost.Text.Trim();
            string database = txtDatabase.Text.Trim();
            string user = txtUser.Text.Trim();

            int port;
            if (!int.TryParse(txtPort.Text.Trim(), out port) || port <= 0 || port > 65535)
            {
                Ui.Warn("Порт — это число, обычно 5432.");
                return;
            }
            if (host.Length == 0 || database.Length == 0 || user.Length == 0)
            {
                Ui.Warn("Заполните сервер, название базы данных и пользователя.");
                return;
            }

            string connectionString = ConnectionSettings.Build(host, port, database, user, txtPassword.Text);

            // проверяем подключение до сохранения
            using (var connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();
            }

            ConnectionString = connectionString;
            ConnectionSettings.Save(connectionString);
            DialogResult = DialogResult.OK;
        }
    }
}
