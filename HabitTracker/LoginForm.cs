#nullable disable
using System;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Вход в систему.</summary>
    public class LoginForm : Form
    {
        private readonly TextBox txtLogin = new TextBox { MaxLength = 50 };
        private readonly TextBox txtPassword = new TextBox { UseSystemPasswordChar = true, MaxLength = 100 };

        public LoginForm()
        {
            Theme.ApplyForm(this);
            BackColor = Theme.Surface;
            Text = "Трекер привычек — вход";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            ClientSize = new Size(720, 420);

            // левая цветная панель с названием
            var side = new Panel { Dock = DockStyle.Left, Width = 290, BackColor = Theme.Primary };
            var lblBrand = new Label
            {
                Text = "Трекер привычек",
                Font = new Font("Segoe UI Semibold", 24F),
                ForeColor = Color.White,
                AutoSize = false,
                Left = 28,
                Top = 120,
                Width = 240,
                Height = 100
            };
            var lblTag = new Label
            {
                Text = "Создавай полезные привычки и отмечай прогресс каждый день",
                Font = new Font("Segoe UI", 11F),
                ForeColor = Theme.PrimaryLight,
                AutoSize = false,
                Left = 30,
                Top = 232,
                Width = 230,
                Height = 80
            };
            var logo = Ui.Icon(Icons.Check, 18F, Theme.Primary);
            logo.BackColor = Color.White;
            logo.SetBounds(30, 50, 60, 60);
            var logoPath = new System.Drawing.Drawing2D.GraphicsPath();
            logoPath.AddEllipse(0, 0, 60, 60);
            logo.Region = new Region(logoPath);
            side.Controls.Add(lblBrand);
            side.Controls.Add(lblTag);
            side.Controls.Add(logo);

            // правая часть с полями входа
            int x = 330;
            int w = 350;

            var lblTitle = new Label
            {
                Text = "Вход в систему",
                Font = new Font("Segoe UI Semibold", 18F),
                ForeColor = Theme.TextColor,
                AutoSize = true,
                Left = x,
                Top = 52
            };
            var lblLogin = new Label { Text = "Логин", ForeColor = Theme.Muted, Left = x, Top = 118, Width = w, Height = 22 };
            txtLogin.Font = new Font("Segoe UI", 11F);
            txtLogin.BorderStyle = BorderStyle.FixedSingle;
            txtPassword.BorderStyle = BorderStyle.FixedSingle;
            txtLogin.SetBounds(x, 142, w, 30);

            var lblPassword = new Label { Text = "Пароль", ForeColor = Theme.Muted, Left = x, Top = 188, Width = w, Height = 22 };
            txtPassword.Font = new Font("Segoe UI", 11F);
            txtPassword.SetBounds(x, 212, w, 30);

            var btnLogin = new Button { Text = "Войти", Left = x, Top = 274, Width = 170, Height = 42 };
            Theme.StyleButton(btnLogin);
            var btnRegister = new Button { Text = "Регистрация", Left = x + 180, Top = 274, Width = 170, Height = 42 };
            Theme.StyleOutline(btnRegister);
            btnLogin.Click += (s, e) => DoLogin();
            btnRegister.Click += (s, e) => DoRegister();

            Controls.Add(lblTitle);
            Controls.Add(lblLogin);
            Controls.Add(txtLogin);
            Controls.Add(lblPassword);
            Controls.Add(txtPassword);
            Controls.Add(btnLogin);
            Controls.Add(btnRegister);
            Controls.Add(side);
            AcceptButton = btnLogin;
        }

        private void DoLogin()
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Text;

            if (login.Length == 0 || password.Length == 0)
            {
                Ui.Warn("Введите логин и пароль.");
                return;
            }

            try
            {
                // Параметры @l и @h: введённый текст никогда не попадает в SQL как команда
                var result = Db.Query(
                    "SELECT u.user_id, CAST(u.full_name AS text) AS full_name, r.role_name " +
                    "FROM users u JOIN roles r ON r.role_id = u.role_id " +
                    "WHERE u.login = @l AND u.password_hash = @h",
                    Db.P("l", login), Db.P("h", Hashing.Sha256(password)));

                if (result.Rows.Count == 0)
                {
                    Ui.Warn("Неверный логин или пароль.");
                    return;
                }

                Session.UserId = Convert.ToInt32(result.Rows[0]["user_id"]);
                Session.FullName = result.Rows[0]["full_name"].ToString();
                Session.Role = result.Rows[0]["role_name"].ToString();
            }
            catch (Exception ex)
            {
                Errors.Show(ex);
                return;
            }

            var main = new MainForm();
            main.FormClosed += (s, e) =>
            {
                if (main.LoggedOut)
                {
                    Session.Clear();
                    txtPassword.Clear();
                    Show();
                }
                else
                {
                    Close();
                }
            };
            Hide();
            main.Show();
        }

        private void DoRegister()
        {
            using (var dialog = new RegisterForm())
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    txtLogin.Text = dialog.RegisteredLogin;
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
        }
    }
}
