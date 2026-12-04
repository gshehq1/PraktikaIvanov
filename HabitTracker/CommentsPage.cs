#nullable disable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    public enum CommentsMode
    {
        User,      // пользователь читает рекомендации куратора
        Manager    // менеджер видит рекомендации, которые написал
    }

    /// <summary>
    /// Рекомендации куратора. Связанный процесс:
    /// администратор назначает куратора -> пользователь ведёт привычки ->
    /// менеджер пишет рекомендацию -> пользователь читает её и отмечает прочитанной.
    /// </summary>
    public class CommentsPage : UserControl, IPage
    {
        private readonly CommentsMode mode;
        private readonly CardList list = new CardList();
        private readonly Label lblFound = new Label
        {
            AutoSize = true,
            Font = Theme.BoldFont,
            ForeColor = Theme.Primary,
            Margin = new Padding(14, 8, 0, 0)
        };

        public CommentsPage(CommentsMode mode)
        {
            this.mode = mode;
            Dock = DockStyle.Fill;
            Controls.Add(list);

            var bottom = Ui.Bar(DockStyle.Bottom);
            if (mode == CommentsMode.User)
                bottom.Controls.Add(Ui.Btn("Отметить все прочитанными", MarkAllRead, 260));
            else
                bottom.Controls.Add(Ui.Btn("Написать рекомендацию", WriteComment, 210));
            bottom.Controls.Add(lblFound);
            Controls.Add(bottom);
        }

        public void Reload()
        {
            DataTable data;
            if (mode == CommentsMode.User)
            {
                data = Db.Query(
                    "SELECT c.comment_id, CAST(h.name AS text) AS habit_name, c.comment_text, " +
                    "CAST(m.full_name AS text) AS who, c.created_at, c.is_read " +
                    "FROM habit_comments c " +
                    "JOIN habits h ON h.habit_id = c.habit_id " +
                    "JOIN users m ON m.user_id = c.manager_id " +
                    "WHERE h.user_id = @u ORDER BY c.is_read, c.created_at DESC",
                    Db.P("u", Session.UserId));
            }
            else
            {
                data = Db.Query(
                    "SELECT c.comment_id, CAST(h.name AS text) AS habit_name, c.comment_text, " +
                    "CAST(o.full_name AS text) AS who, c.created_at, c.is_read " +
                    "FROM habit_comments c " +
                    "JOIN habits h ON h.habit_id = c.habit_id " +
                    "JOIN users o ON o.user_id = h.user_id " +
                    "WHERE c.manager_id = @m ORDER BY c.created_at DESC",
                    Db.P("m", Session.UserId));
            }

            int unread = 0;
            var cards = new List<Control>();
            int shown = Math.Min(data.Rows.Count, 60);
            for (int i = 0; i < data.Rows.Count; i++)
            {
                if (!(bool)data.Rows[i]["is_read"]) unread++;
            }
            for (int i = 0; i < shown; i++) cards.Add(BuildCard(data.Rows[i]));

            list.Fill(cards, mode == CommentsMode.User
                ? "Пока нет рекомендаций.\nКогда куратор напишет совет по вашей привычке, он появится здесь."
                : "Вы ещё не писали рекомендаций.\nНажмите «Написать рекомендацию», чтобы поддержать подопечного.");

            lblFound.Text = mode == CommentsMode.User
                ? "Новых: " + unread
                : "Всего: " + data.Rows.Count;
        }

        private Panel BuildCard(DataRow row)
        {
            int id = Convert.ToInt32(row["comment_id"]);
            bool read = (bool)row["is_read"];
            DateTime created = (DateTime)row["created_at"];

            var card = new Panel { Height = 104, BackColor = Theme.Surface };
            card.Width = list.CardWidth;

            var icon = Ui.Icon(Icons.Chat, 14F, Theme.Primary);
            icon.BackColor = Theme.PrimaryLight;
            icon.SetBounds(18, 24, 46, 46);
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddEllipse(0, 0, 46, 46);
            icon.Region = new Region(path);
            card.Controls.Add(icon);

            string title = mode == CommentsMode.User
                ? "К привычке «" + row["habit_name"] + "»"
                : row["who"] + " — «" + row["habit_name"] + "»";
            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI Semibold", 11.5F),
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 80,
                Top = 12,
                Width = card.Width - 80 - 170,
                Height = 26
            };
            lblTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            var lblText = new Label
            {
                Text = row["comment_text"].ToString(),
                Font = Theme.BaseFont,
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 80,
                Top = 42,
                Width = card.Width - 80 - 24,
                Height = 24
            };
            lblText.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            string meta = (mode == CommentsMode.User ? "Куратор: " + row["who"] + "   •   " : "")
                          + created.ToString("dd.MM.yyyy HH:mm");
            var lblMeta = new Label
            {
                Text = meta,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Theme.Muted,
                AutoSize = false,
                Left = 80,
                Top = 72,
                Width = card.Width - 80 - 24,
                Height = 20
            };
            lblMeta.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label chip;
            if (mode == CommentsMode.User)
                chip = read ? Ui.Chip("Прочитано", Theme.Line, Theme.Muted)
                            : Ui.Chip("Новая", ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309"));
            else
                chip = read ? Ui.Chip("Прочитана", ColorTranslator.FromHtml("#DCFCE7"), ColorTranslator.FromHtml("#15803D"))
                            : Ui.Chip("Не прочитана", Theme.Line, Theme.Muted);
            chip.Left = card.Width - chip.Width - 20;
            chip.Top = 14;
            chip.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblText);
            card.Controls.Add(lblMeta);
            card.Controls.Add(chip);

            // менеджер может удалить свою рекомендацию, пользователь — отметить прочитанной
            if (mode == CommentsMode.Manager)
            {
                var btnDelete = Ui.IconButton(Icons.Delete, "Удалить рекомендацию", Theme.Danger,
                    ColorTranslator.FromHtml("#B91C1C"), Color.White, () => DeleteComment(id));
                btnDelete.Left = card.Width - btnDelete.Width - 20;
                btnDelete.Top = 56;
                btnDelete.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                card.Controls.Add(btnDelete);
            }
            else if (!read)
            {
                var btnRead = Ui.IconButton(Icons.Check, "Отметить прочитанной", Theme.Primary,
                    Theme.PrimaryDark, Color.White, () => MarkRead(id));
                btnRead.Left = card.Width - btnRead.Width - 20;
                btnRead.Top = 56;
                btnRead.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                card.Controls.Add(btnRead);
            }

            return card;
        }

        private void MarkRead(int id)
        {
            Db.Execute("UPDATE habit_comments SET is_read = true WHERE comment_id = @id", Db.P("id", id));
            Reload();
        }

        private void MarkAllRead()
        {
            Db.Execute(
                "UPDATE habit_comments SET is_read = true WHERE habit_id IN (SELECT habit_id FROM habits WHERE user_id = @u)",
                Db.P("u", Session.UserId));
            Reload();
        }

        private void DeleteComment(int id)
        {
            if (!Ui.Confirm("Удалить эту рекомендацию?")) return;
            Db.Execute("DELETE FROM habit_comments WHERE comment_id = @id AND manager_id = @m",
                Db.P("id", id), Db.P("m", Session.UserId));
            Reload();
        }

        private void WriteComment()
        {
            using (var dialog = new RecommendationDialog(-1))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) Reload();
            }
        }
    }
}
