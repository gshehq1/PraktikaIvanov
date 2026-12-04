#nullable disable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>
    /// Статистика выполнения привычек в виде полос прогресса.
    /// all = false — статистика текущего пользователя по его привычкам;
    /// all = true — сводный отчёт по всем пользователям (менеджер и администратор).
    /// </summary>
    public class StatsPage : UserControl, IPage
    {
        private readonly bool all;
        private readonly CardList list = new CardList();
        private DataTable lastData;

        public StatsPage(bool all)
        {
            this.all = all;
            Dock = DockStyle.Fill;
            Controls.Add(list);

            var bottom = Ui.Bar(DockStyle.Bottom);
            bottom.Controls.Add(Ui.Btn("Обновить", Reload));
            bottom.Controls.Add(Ui.Btn("Отчёт в Excel", Export));
            Controls.Add(bottom);
        }

        public void Reload()
        {
            DataTable data;
            if (all)
            {
                data = Db.Query(
                    "SELECT u.user_id AS \"Код\", CAST(u.full_name AS text) AS \"Пользователь\", " +
                    "COUNT(DISTINCT h.habit_id) AS \"Привычек\", COUNT(l.log_id) AS \"Отметок\", " +
                    "COUNT(l.log_id) FILTER (WHERE l.is_done) AS \"Выполнено\", " +
                    "COALESCE(ROUND(100.0 * COUNT(l.log_id) FILTER (WHERE l.is_done) / NULLIF(COUNT(l.log_id), 0), 1), 0) AS \"Процент выполнения\" " +
                    "FROM users u " +
                    "JOIN roles r ON r.role_id = u.role_id " +
                    "LEFT JOIN habits h ON h.user_id = u.user_id " +
                    "LEFT JOIN habit_logs l ON l.habit_id = h.habit_id " +
                    "WHERE r.role_name = @role " +
                    "GROUP BY u.user_id, u.full_name " +
                    "ORDER BY \"Процент выполнения\" DESC, u.full_name",
                    Db.P("role", RoleNames.User));
            }
            else
            {
                data = Db.Query(
                    "SELECT h.habit_id AS \"Код\", CAST(h.name AS text) AS \"Привычка\", " +
                    "COUNT(l.log_id) AS \"Отметок\", " +
                    "COUNT(l.log_id) FILTER (WHERE l.is_done) AS \"Выполнено\", " +
                    "COALESCE(ROUND(100.0 * COUNT(l.log_id) FILTER (WHERE l.is_done) / NULLIF(COUNT(l.log_id), 0), 1), 0) AS \"Процент выполнения\" " +
                    "FROM habits h " +
                    "LEFT JOIN habit_logs l ON l.habit_id = h.habit_id " +
                    "WHERE h.user_id = @uid " +
                    "GROUP BY h.habit_id, h.name " +
                    "ORDER BY \"Процент выполнения\" DESC, h.name",
                    Db.P("uid", Session.UserId));
            }
            lastData = data;

            var cards = new List<Control>();
            foreach (DataRow row in data.Rows)
            {
                string name = row[all ? "Пользователь" : "Привычка"].ToString();
                double percent = Convert.ToDouble(row["Процент выполнения"]);
                string summary = "Отметок: " + row["Отметок"] + "   •   выполнено: " + row["Выполнено"];
                if (all) summary = "Привычек: " + row["Привычек"] + "   •   " + summary;
                cards.Add(BuildRow(name, summary, percent));
            }

            list.Fill(cards, all
                ? "Пока нет данных для отчёта."
                : "Здесь появится статистика, когда вы добавите привычки и начнёте их отмечать.");
        }

        private Panel BuildRow(string name, string summary, double percent)
        {
            var card = new Panel { Height = 88, BackColor = Theme.Surface };
            card.Width = list.CardWidth;

            var lblName = new Label
            {
                Text = name,
                Font = new Font("Segoe UI Semibold", 12F),
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 20,
                Top = 10,
                Width = card.Width - 160,
                Height = 26
            };
            lblName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var lblPercent = new Label
            {
                Text = Math.Round(percent) + "%",
                Font = new Font("Segoe UI Semibold", 16F),
                ForeColor = Theme.Primary,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Left = card.Width - 120,
                Top = 6,
                Width = 100,
                Height = 34
            };
            lblPercent.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            var lblSummary = new Label
            {
                Text = summary,
                Font = Theme.BaseFont,
                ForeColor = Theme.Muted,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 20,
                Top = 38,
                Width = card.Width - 40,
                Height = 22
            };
            lblSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var bar = new BarPanel { Left = 20, Top = 66, Width = card.Width - 40, Height = 10, Fraction = percent / 100.0 };
            bar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            card.Controls.Add(lblName);
            card.Controls.Add(lblPercent);
            card.Controls.Add(lblSummary);
            card.Controls.Add(bar);
            return card;
        }

        private void Export()
        {
            Reports.ExportToExcel(lastData, all ? "Сводный отчёт" : "Моя статистика");
        }
    }
}
