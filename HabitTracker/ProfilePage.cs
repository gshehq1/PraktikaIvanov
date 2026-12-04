#nullable disable
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Профиль текущего пользователя: данные, статистика, изменение данных и пароля.</summary>
    public class ProfilePage : UserControl, IPage
    {
        public event Action ProfileChanged;

        private readonly Panel card = new Panel { Left = 24, Top = 8, Width = 760, Height = 250, BackColor = Theme.Surface };
        private readonly Panel statsHost = new Panel { Left = 16, Top = 270, Width = 800, Height = 112, BackColor = Theme.Background };
        private readonly Panel buttonsHost = new Panel { Left = 24, Top = 396, Width = 760, Height = 52, BackColor = Theme.Background };

        public ProfilePage()
        {
            Dock = DockStyle.Fill;
            AutoScroll = true;
            BackColor = Theme.Background;

            var btnEdit = Ui.Btn("Изменить данные", EditProfile, 190);
            var btnPassword = Ui.Btn("Сменить пароль", ChangePassword, 190);
            btnEdit.Left = 0;
            btnEdit.Top = 8;
            btnPassword.Left = 200;
            btnPassword.Top = 8;
            buttonsHost.Controls.Add(btnEdit);
            buttonsHost.Controls.Add(btnPassword);

            Controls.Add(card);
            Controls.Add(statsHost);
            Controls.Add(buttonsHost);
        }

        public void Reload()
        {
            DataTable data = Db.Query(
                "SELECT CAST(u.login AS text) AS login, CAST(u.full_name AS text) AS full_name, " +
                "CAST(u.email AS text) AS email, u.registered_at, r.role_name, " +
                "COALESCE(CAST(cu.full_name AS text), '') AS curator " +
                "FROM users u JOIN roles r ON r.role_id = u.role_id " +
                "LEFT JOIN users cu ON cu.user_id = u.curator_id WHERE u.user_id = @u",
                Db.P("u", Session.UserId));
            if (data.Rows.Count == 0) return;
            DataRow row = data.Rows[0];

            // карточка с данными
            Ui.ClearControls(card);
            string fullName = row["full_name"].ToString();
            var avatar = new AvatarPanel(fullName, 96) { Left = 28, Top = 28 };
            avatar.BackColor = Theme.Surface;
            card.Controls.Add(avatar);

            card.Controls.Add(new Label
            {
                Text = fullName,
                Font = new Font("Segoe UI Semibold", 18F),
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 150,
                Top = 28,
                Width = 580,
                Height = 38
            });

            var chip = Ui.Chip(row["role_name"].ToString(), Theme.PrimaryLight, Theme.Primary);
            chip.Left = 152;
            chip.Top = 70;
            card.Controls.Add(chip);

            AddInfo(Icons.Person, "Логин: " + row["login"], 112);
            AddInfo(Icons.Mail, "Email: " + row["email"], 146);
            AddInfo(Icons.Calendar, "Дата регистрации: " + ((DateTime)row["registered_at"]).ToString("dd.MM.yyyy"), 180);
            if (Session.Role == RoleNames.User)
            {
                string curator = row["curator"].ToString();
                AddInfo(Icons.People, "Куратор: " + (curator.Length == 0 ? "не назначен" : curator), 214);
            }

            // карточки со статистикой
            Ui.ClearControls(statsHost);
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Theme.Background };
            Label a, b, c;
            if (Session.Role == RoleNames.User)
            {
                flow.Controls.Add(Theme.Card("Привычек", Icons.Check, out a));
                flow.Controls.Add(Theme.Card("Отметок «выполнено»", Icons.Calendar, out b));
                flow.Controls.Add(Theme.Card("Новых рекомендаций", Icons.Chat, out c));
                a.Text = Db.Scalar("SELECT COUNT(*) FROM habits WHERE user_id = @u", Db.P("u", Session.UserId)).ToString();
                b.Text = Db.Scalar(
                    "SELECT COUNT(*) FROM habit_logs l JOIN habits h ON h.habit_id = l.habit_id " +
                    "WHERE h.user_id = @u AND l.is_done", Db.P("u", Session.UserId)).ToString();
                c.Text = Db.Scalar(
                    "SELECT COUNT(*) FROM habit_comments c JOIN habits h ON h.habit_id = c.habit_id " +
                    "WHERE h.user_id = @u AND NOT c.is_read", Db.P("u", Session.UserId)).ToString();
            }
            else if (Session.Role == RoleNames.Manager)
            {
                flow.Controls.Add(Theme.Card("Подопечных", Icons.People, out a));
                flow.Controls.Add(Theme.Card("Рекомендаций", Icons.Chat, out b));
                flow.Controls.Add(Theme.Card("Не прочитано", Icons.Mail, out c));
                a.Text = Db.Scalar("SELECT COUNT(*) FROM users WHERE curator_id = @m", Db.P("m", Session.UserId)).ToString();
                b.Text = Db.Scalar("SELECT COUNT(*) FROM habit_comments WHERE manager_id = @m", Db.P("m", Session.UserId)).ToString();
                c.Text = Db.Scalar("SELECT COUNT(*) FROM habit_comments WHERE manager_id = @m AND NOT is_read", Db.P("m", Session.UserId)).ToString();
            }
            else
            {
                flow.Controls.Add(Theme.Card("Пользователей", Icons.People, out a));
                flow.Controls.Add(Theme.Card("Привычек", Icons.Check, out b));
                flow.Controls.Add(Theme.Card("Рекомендаций", Icons.Chat, out c));
                a.Text = Db.Scalar("SELECT COUNT(*) FROM users").ToString();
                b.Text = Db.Scalar("SELECT COUNT(*) FROM habits").ToString();
                c.Text = Db.Scalar("SELECT COUNT(*) FROM habit_comments").ToString();
            }
            statsHost.Controls.Add(flow);
        }

        private void AddInfo(string glyph, string text, int top)
        {
            var icon = Ui.Icon(glyph, 11F, Theme.Primary);
            icon.Left = 150;
            icon.Top = top - 4;
            card.Controls.Add(icon);
            card.Controls.Add(new Label
            {
                Text = text,
                Font = Theme.BaseFont,
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 190,
                Top = top,
                Width = 540,
                Height = 24
            });
        }

        private void EditProfile()
        {
            using (var dialog = new ProfileEditDialog())
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    Reload();
                    if (ProfileChanged != null) ProfileChanged();
                }
            }
        }

        private void ChangePassword()
        {
            using (var dialog = new PasswordDialog())
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) Ui.Info("Пароль изменён.");
            }
        }
    }

    /// <summary>Изменение ФИО и почты текущего пользователя.</summary>
    public class ProfileEditDialog : BaseDialog
    {
        private readonly TextBox txtName;
        private readonly TextBox txtEmail;

        public ProfileEditDialog() : base("Изменение данных профиля")
        {
            txtName = Add("ФИО *", new TextBox { MaxLength = 100 });
            txtEmail = Add("Email *", new TextBox { MaxLength = 100 });
            Finish();

            DataTable data = Db.Query(
                "SELECT CAST(full_name AS text) AS full_name, CAST(email AS text) AS email FROM users WHERE user_id = @u",
                Db.P("u", Session.UserId));
            if (data.Rows.Count > 0)
            {
                txtName.Text = data.Rows[0]["full_name"].ToString();
                txtEmail.Text = data.Rows[0]["email"].ToString();
            }
        }

        protected override void OnSave()
        {
            string name = txtName.Text.Trim();
            string email = txtEmail.Text.Trim();

            string error = Validators.FullName(name) ?? Validators.Email(email);
            if (error != null)
            {
                Ui.Warn(error);
                return;
            }

            Db.Execute("UPDATE users SET full_name = @n, email = @e WHERE user_id = @u",
                Db.P("n", name), Db.P("e", email), Db.P("u", Session.UserId));
            Session.FullName = name;
            DialogResult = DialogResult.OK;
        }
    }

    /// <summary>Смена пароля: нужно ввести текущий пароль.</summary>
    public class PasswordDialog : BaseDialog
    {
        private readonly TextBox txtOld;
        private readonly TextBox txtNew;
        private readonly TextBox txtRepeat;

        public PasswordDialog() : base("Смена пароля")
        {
            txtOld = Add("Текущий пароль *", new TextBox { UseSystemPasswordChar = true, MaxLength = 100 });
            txtNew = Add("Новый пароль *", new TextBox { UseSystemPasswordChar = true, MaxLength = 100 });
            txtRepeat = Add("Повтор пароля *", new TextBox { UseSystemPasswordChar = true, MaxLength = 100 });
            Finish();
        }

        protected override void OnSave()
        {
            object found = Db.Scalar(
                "SELECT 1 FROM users WHERE user_id = @u AND password_hash = @h",
                Db.P("u", Session.UserId), Db.P("h", Hashing.Sha256(txtOld.Text)));
            if (found == null)
            {
                Ui.Warn("Текущий пароль указан неверно.");
                return;
            }

            string error = Validators.Password(txtNew.Text);
            if (error == null && txtNew.Text != txtRepeat.Text) error = "Новые пароли не совпадают.";
            if (error != null)
            {
                Ui.Warn(error);
                return;
            }

            Db.Execute("UPDATE users SET password_hash = @h WHERE user_id = @u",
                Db.P("h", Hashing.Sha256(txtNew.Text)), Db.P("u", Session.UserId));
            DialogResult = DialogResult.OK;
        }
    }
}
