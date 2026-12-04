#nullable disable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Обзор системы для администратора: общие счётчики и привычки по категориям.</summary>
    public class OverviewPage : UserControl, IPage
    {
        private readonly CardList list = new CardList();
        private readonly Label lblUsers;
        private readonly Label lblManagers;
        private readonly Label lblHabits;
        private readonly Label lblToday;

        public OverviewPage()
        {
            Dock = DockStyle.Fill;
            Controls.Add(list);

            var cards = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Theme.Background,
                Padding = new Padding(8, 4, 8, 0)
            };
            cards.Controls.Add(Theme.Card("Пользователей", Icons.People, out lblUsers));
            cards.Controls.Add(Theme.Card("Менеджеров", Icons.Person, out lblManagers));
            cards.Controls.Add(Theme.Card("Привычек", Icons.Check, out lblHabits));
            cards.Controls.Add(Theme.Card("Отмечено сегодня", Icons.Calendar, out lblToday));
            Controls.Add(cards);
        }

        public void Reload()
        {
            lblUsers.Text = Db.Scalar(
                "SELECT COUNT(*) FROM users u JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = @r",
                Db.P("r", RoleNames.User)).ToString();
            lblManagers.Text = Db.Scalar(
                "SELECT COUNT(*) FROM users u JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = @r",
                Db.P("r", RoleNames.Manager)).ToString();
            lblHabits.Text = Db.Scalar("SELECT COUNT(*) FROM habits").ToString();
            lblToday.Text = Db.Scalar(
                "SELECT COUNT(*) FROM habit_logs WHERE log_date = CURRENT_DATE AND is_done").ToString();

            DataTable data = Db.Query(
                "SELECT c.category_name AS name, COUNT(h.habit_id) AS cnt " +
                "FROM categories c LEFT JOIN habits h ON h.category_id = c.category_id " +
                "GROUP BY c.category_id, c.category_name ORDER BY cnt DESC, c.category_name");

            long max = 1;
            foreach (DataRow row in data.Rows) max = Math.Max(max, Convert.ToInt64(row["cnt"]));

            var rows = new List<Control>();
            rows.Add(Heading("Привычки по категориям"));
            foreach (DataRow row in data.Rows)
            {
                long count = Convert.ToInt64(row["cnt"]);
                rows.Add(BuildRow(row["name"].ToString(), count, (double)count / max));
            }
            list.Fill(rows, "Категорий пока нет.");
        }

        private Control Heading(string text)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 12F),
                ForeColor = Theme.TextColor,
                AutoSize = false,
                Height = 34,
                TextAlign = ContentAlignment.MiddleLeft
            };
        }

        private Panel BuildRow(string name, long count, double fraction)
        {
            var card = new Panel { Height = 64, BackColor = Theme.Surface };
            card.Width = list.CardWidth;

            var lblName = new Label
            {
                Text = name,
                Font = Theme.BoldFont,
                ForeColor = Theme.TextColor,
                AutoSize = false,
                Left = 20,
                Top = 10,
                Width = card.Width - 160,
                Height = 22
            };
            lblName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var lblCount = new Label
            {
                Text = count + " шт.",
                Font = Theme.BoldFont,
                ForeColor = Theme.Primary,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Left = card.Width - 120,
                Top = 10,
                Width = 100,
                Height = 22
            };
            lblCount.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            var bar = new BarPanel { Left = 20, Top = 40, Width = card.Width - 40, Height = 10, Fraction = fraction };
            bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            card.Controls.Add(lblName);
            card.Controls.Add(lblCount);
            card.Controls.Add(bar);
            return card;
        }
    }
}
