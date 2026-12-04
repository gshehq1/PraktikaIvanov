#nullable disable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Подопечные менеджера: прогресс за неделю и быстрая рекомендация.</summary>
    public class WardsPage : UserControl, IPage
    {
        private readonly CardList list = new CardList();
        private readonly TextBox txtSearch = new TextBox { Width = 220, PlaceholderText = "Поиск по имени" };
        private readonly Label lblFound = new Label
        {
            AutoSize = true,
            Font = Theme.BoldFont,
            ForeColor = Theme.Primary,
            Margin = new Padding(14, 8, 0, 0)
        };

        public WardsPage()
        {
            Dock = DockStyle.Fill;
            Controls.Add(list);

            var top = Ui.Bar(DockStyle.Top);
            top.Controls.Add(Ui.Lbl("Поиск:"));
            top.Controls.Add(txtSearch);
            top.Controls.Add(Ui.Btn("Сбросить", () => txtSearch.Clear(), 100));
            top.Controls.Add(lblFound);
            Controls.Add(top);

            txtSearch.TextChanged += (s, e) =>
            {
                try { Reload(); }
                catch (Exception ex) { Errors.Show(ex); }
            };
        }

        public void Reload()
        {
            string search = txtSearch.Text.Trim();
            string filter = search.Length > 0 ? "AND CAST(u.full_name AS text) ILIKE @s " : "";

            DataTable data = Db.Query(
                "SELECT u.user_id AS id, CAST(u.full_name AS text) AS name, CAST(u.email AS text) AS email, " +
                "(SELECT COUNT(*) FROM habits h WHERE h.user_id = u.user_id) AS habits, " +
                "(SELECT ROUND(100.0 * COUNT(*) FILTER (WHERE l.is_done) / NULLIF(COUNT(*), 0)) " +
                " FROM habit_logs l JOIN habits h2 ON h2.habit_id = l.habit_id " +
                " WHERE h2.user_id = u.user_id AND l.log_date > CURRENT_DATE - 7) AS week " +
                "FROM users u WHERE u.curator_id = @m " + filter + "ORDER BY u.full_name",
                search.Length > 0
                    ? new[] { Db.P("m", Session.UserId), Db.P("s", "%" + Db.EscapeLike(search) + "%") }
                    : new[] { Db.P("m", Session.UserId) });

            var cards = new List<Control>();
            foreach (DataRow row in data.Rows) cards.Add(BuildCard(row));

            list.Fill(cards, search.Length > 0
                ? "Ничего не найдено."
                : "Вам пока не назначены подопечные.\nКуратора назначает администратор в разделе «Пользователи».");
            lblFound.Text = "Подопечных: " + data.Rows.Count;
        }

        private Panel BuildCard(DataRow row)
        {
            int id = Convert.ToInt32(row["id"]);
            string name = row["name"].ToString();
            long habits = Convert.ToInt64(row["habits"]);
            double week = row["week"] == DBNull.Value ? 0 : Convert.ToDouble(row["week"]);

            var card = new Panel { Height = 100, BackColor = Theme.Surface };
            card.Width = list.CardWidth;

            var avatar = new AvatarPanel(name, 54) { Left = 18, Top = 23 };
            avatar.BackColor = Theme.Surface;
            card.Controls.Add(avatar);

            var lblName = new Label
            {
                Text = name,
                Font = new Font("Segoe UI Semibold", 12F),
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 88,
                Top = 12,
                Width = card.Width - 88 - 240,
                Height = 26
            };
            lblName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var lblInfo = new Label
            {
                Text = row["email"] + "   •   привычек: " + habits,
                Font = Theme.BaseFont,
                ForeColor = Theme.Muted,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 88,
                Top = 40,
                Width = card.Width - 88 - 240,
                Height = 22
            };
            lblInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var bar = new BarPanel { Left = 88, Top = 72, Width = card.Width - 88 - 240, Height = 10, Fraction = week / 100.0 };
            bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var lblWeek = new Label
            {
                Text = Math.Round(week) + "% за 7 дней",
                Font = Theme.BoldFont,
                ForeColor = Theme.Primary,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Left = card.Width - 220,
                Top = 14,
                Width = 200,
                Height = 24
            };
            lblWeek.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            var btn = new Button { Text = "Рекомендация", Width = 200, Height = 36, Left = card.Width - 220, Top = 50 };
            Theme.StyleButton(btn);
            btn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn.Click += (s, e) =>
            {
                try
                {
                    using (var dialog = new RecommendationDialog(id))
                    {
                        if (dialog.ShowDialog(this) == DialogResult.OK) Ui.Info("Рекомендация отправлена.");
                    }
                }
                catch (Exception ex) { Errors.Show(ex); }
            };

            card.Controls.Add(lblName);
            card.Controls.Add(lblInfo);
            card.Controls.Add(bar);
            card.Controls.Add(lblWeek);
            card.Controls.Add(btn);
            return card;
        }
    }
}
