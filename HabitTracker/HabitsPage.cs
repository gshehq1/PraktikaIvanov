#nullable disable
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Npgsql;

namespace HabitTracker
{
    /// <summary>
    /// Привычки в виде карточек: отметка выполнения одним нажатием, поиск, фильтры, сортировка.
    /// ownOnly — показывать только привычки текущего пользователя.
    /// canEdit — разрешены добавление, изменение и удаление.
    /// </summary>
    public class HabitsPage : UserControl, IPage
    {
        private class CardRefs
        {
            public int HabitId;
            public Button Check;
            public Panel[] Dots;
        }

        private const int MaxCards = 50;

        private readonly bool ownOnly;
        private readonly bool canEdit;

        private readonly CardList list = new CardList();
        private readonly TextBox txtSearch = new TextBox { Width = 200, PlaceholderText = "Название или описание" };
        private readonly ComboBox cbCategory = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox cbFrequency = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox cbSort = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Label lblFound = new Label
        {
            AutoSize = true,
            Font = Theme.BoldFont,
            ForeColor = Theme.Primary,
            Margin = new Padding(14, 8, 0, 0)
        };

        private Label lblCount;
        private Label lblToday;
        private Label lblWeek;
        private bool loading;
        private DataTable lastData;
        private HashSet<int> unreadHabits = new HashSet<int>();

        public HabitsPage(bool ownOnly, bool canEdit)
        {
            this.ownOnly = ownOnly;
            this.canEdit = canEdit;
            Dock = DockStyle.Fill;

            // сначала список (Fill), потом панели сверху и снизу
            Controls.Add(list);

            var top = Ui.Bar(DockStyle.Top);
            top.Controls.Add(Ui.Lbl("Поиск:"));
            top.Controls.Add(txtSearch);
            top.Controls.Add(Ui.Lbl("Категория:"));
            top.Controls.Add(cbCategory);
            top.Controls.Add(Ui.Lbl("Периодичность:"));
            top.Controls.Add(cbFrequency);
            top.Controls.Add(Ui.Lbl("Сортировка:"));
            top.Controls.Add(cbSort);
            top.Controls.Add(Ui.Btn("Сбросить", ResetFilters, 100));
            top.Controls.Add(lblFound);
            Controls.Add(top);

            if (ownOnly)
            {
                var cards = new FlowLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    BackColor = Theme.Background,
                    Padding = new Padding(8, 8, 8, 0)
                };
                cards.Controls.Add(Theme.Card("Всего привычек", Icons.Library, out lblCount));
                cards.Controls.Add(Theme.Card("Сегодня выполнено", Icons.Check, out lblToday));
                cards.Controls.Add(Theme.Card("Выполнение за 7 дней", Icons.Calendar, out lblWeek));
                Controls.Add(cards);
            }

            var bottom = Ui.Bar(DockStyle.Bottom);
            if (canEdit) bottom.Controls.Add(Ui.Btn("Добавить привычку", AddHabit, 190));
            bottom.Controls.Add(Ui.Btn("Отчёт в Excel", Export));
            Controls.Add(bottom);

            cbSort.Items.Add("Название (А–Я)");
            cbSort.Items.Add("Название (Я–А)");
            cbSort.Items.Add("Дата начала (сначала новые)");
            cbSort.Items.Add("Дата начала (сначала старые)");
            cbSort.Items.Add("Категория, затем название");
            if (!ownOnly) cbSort.Items.Add("Владелец, затем название");
            cbSort.SelectedIndex = 0;

            txtSearch.TextChanged += (s, e) => SafeReload();
            cbCategory.SelectedIndexChanged += (s, e) => SafeReload();
            cbFrequency.SelectedIndexChanged += (s, e) => SafeReload();
            cbSort.SelectedIndexChanged += (s, e) => SafeReload();
        }

        private void SafeReload()
        {
            if (loading) return;
            try { Reload(); }
            catch (Exception ex) { Errors.Show(ex); }
        }

        private void FillFilters()
        {
            loading = true;
            try
            {
                int category = Ui.ComboValue(cbCategory);
                int frequency = Ui.ComboValue(cbFrequency);
                Ui.FillCombo(cbCategory, Db.Lookup("categories", "category_id", "category_name"), "Все категории");
                Ui.FillCombo(cbFrequency, Db.Lookup("frequencies", "frequency_id", "frequency_name"), "Любая периодичность");
                if (category > 0) cbCategory.SelectedValue = category;
                if (frequency > 0) cbFrequency.SelectedValue = frequency;
            }
            finally
            {
                loading = false;
            }
        }

        private void ResetFilters()
        {
            loading = true;
            try
            {
                txtSearch.Clear();
                if (cbCategory.Items.Count > 0) cbCategory.SelectedIndex = 0;
                if (cbFrequency.Items.Count > 0) cbFrequency.SelectedIndex = 0;
                cbSort.SelectedIndex = 0;
            }
            finally
            {
                loading = false;
            }
            Reload();
        }

        public void Reload()
        {
            FillFilters();
            LoadCards();

            var where = new List<string>();
            var ps = new List<NpgsqlParameter>();

            if (ownOnly)
            {
                where.Add("h.user_id = @uid");
                ps.Add(Db.P("uid", Session.UserId));
            }

            string search = txtSearch.Text.Trim();
            if (search.Length > 0)
            {
                where.Add("(CAST(h.name AS text) ILIKE @s OR COALESCE(CAST(h.description AS text), '') ILIKE @s)");
                ps.Add(Db.P("s", "%" + Db.EscapeLike(search) + "%"));
            }

            int category = Ui.ComboValue(cbCategory);
            if (category > 0)
            {
                where.Add("h.category_id = @c");
                ps.Add(Db.P("c", category));
            }

            int frequency = Ui.ComboValue(cbFrequency);
            if (frequency > 0)
            {
                where.Add("h.frequency_id = @f");
                ps.Add(Db.P("f", frequency));
            }

            // порядок сортировки выбирается только из заранее заданных вариантов
            string order;
            switch (cbSort.SelectedIndex)
            {
                case 1: order = "h.name DESC"; break;
                case 2: order = "h.start_date DESC, h.name"; break;
                case 3: order = "h.start_date ASC, h.name"; break;
                case 4: order = "c.category_name, h.name"; break;
                case 5: order = "u.full_name, h.name"; break;
                default: order = "h.name ASC"; break;
            }

            string sql =
                "SELECT h.habit_id AS \"Код\", CAST(u.full_name AS text) AS \"Владелец\", CAST(h.name AS text) AS \"Название\", " +
                "c.category_name AS \"Категория\", f.frequency_name AS \"Периодичность\", " +
                "h.start_date AS \"Дата начала\", COALESCE(CAST(h.description AS text), '') AS \"Описание\" " +
                "FROM habits h " +
                "JOIN users u ON u.user_id = h.user_id " +
                "JOIN categories c ON c.category_id = h.category_id " +
                "JOIN frequencies f ON f.frequency_id = h.frequency_id " +
                (where.Count > 0 ? "WHERE " + string.Join(" AND ", where) + " " : "") +
                "ORDER BY " + order;

            DataTable data = Db.Query(sql, ps.ToArray());
            lastData = data;

            int shown = Math.Min(data.Rows.Count, MaxCards);

            // отметки выполнения за последние 7 дней для показанных привычек
            var ids = new List<int>();
            for (int i = 0; i < shown; i++) ids.Add(Convert.ToInt32(data.Rows[i]["Код"]));

            var done = new Dictionary<int, HashSet<DateTime>>();
            if (ids.Count > 0)
            {
                DataTable logs = Db.Query(
                    "SELECT habit_id, log_date FROM habit_logs " +
                    "WHERE is_done AND habit_id = ANY(@ids) AND log_date > CURRENT_DATE - 7",
                    Db.P("ids", ids.ToArray()));
                foreach (DataRow row in logs.Rows)
                {
                    int id = Convert.ToInt32(row["habit_id"]);
                    if (!done.ContainsKey(id)) done[id] = new HashSet<DateTime>();
                    done[id].Add(((DateTime)row["log_date"]).Date);
                }
            }

            unreadHabits = new HashSet<int>();
            if (ownOnly && ids.Count > 0)
            {
                DataTable unread = Db.Query(
                    "SELECT DISTINCT habit_id FROM habit_comments WHERE NOT is_read AND habit_id = ANY(@ids)",
                    Db.P("ids", ids.ToArray()));
                foreach (DataRow row in unread.Rows) unreadHabits.Add(Convert.ToInt32(row["habit_id"]));
            }

            var cards = new List<Control>();
            for (int i = 0; i < shown; i++) cards.Add(BuildCard(data.Rows[i], done));

            bool filtered = search.Length > 0 || category > 0 || frequency > 0;
            string empty;
            if (filtered)
                empty = "Ничего не найдено.\nИзмените условия поиска или нажмите «Сбросить».";
            else if (ownOnly)
                empty = "У вас пока нет привычек.\nНажмите «Добавить привычку», чтобы создать первую.";
            else
                empty = "Привычек пока нет.";
            list.Fill(cards, empty);

            lblFound.Text = "Найдено: " + data.Rows.Count
                            + (data.Rows.Count > MaxCards ? " (показаны первые " + MaxCards + ")" : "");
        }

        // ---------- карточка привычки ----------

        private Panel BuildCard(DataRow row, Dictionary<int, HashSet<DateTime>> done)
        {
            int id = Convert.ToInt32(row["Код"]);
            string name = row["Название"].ToString();
            string category = row["Категория"].ToString();
            string frequency = row["Периодичность"].ToString();
            string owner = row["Владелец"].ToString();
            string description = row["Описание"].ToString();
            DateTime start = (DateTime)row["Дата начала"];

            HashSet<DateTime> doneDates;
            if (!done.TryGetValue(id, out doneDates)) doneDates = new HashSet<DateTime>();

            var card = new Panel { Height = 112, BackColor = Theme.Surface };
            card.Width = list.CardWidth;
            var refs = new CardRefs { HabitId = id, Dots = new Panel[7] };

            int textLeft = 22;
            const int rightZone = 200;

            // круглая кнопка «выполнено сегодня» (только у владельца)
            if (ownOnly)
            {
                var check = new Button
                {
                    Left = 18,
                    Top = 30,
                    Width = 50,
                    Height = 50,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Symbol", 16F),
                    Cursor = Cursors.Hand,
                    TabStop = false,
                    UseVisualStyleBackColor = false
                };
                check.FlatAppearance.BorderSize = 0;
                var path = new System.Drawing.Drawing2D.GraphicsPath();
                path.AddEllipse(0, 0, check.Width, check.Height);
                check.Region = new Region(path);
                PaintCheck(check, doneDates.Contains(DateTime.Today));
                check.Click += (s, e) =>
                {
                    try { ToggleToday(refs); }
                    catch (Exception ex) { Errors.Show(ex); }
                };
                refs.Check = check;
                card.Controls.Add(check);
                textLeft = 86;
            }

            // название
            var lblName = new Label
            {
                Text = name,
                Font = new Font("Segoe UI Semibold", 12.5F),
                ForeColor = Theme.TextColor,
                AutoSize = false,
                AutoEllipsis = true,
                Left = textLeft,
                Top = 12,
                Width = card.Width - textLeft - rightZone,
                Height = 28
            };
            lblName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Controls.Add(lblName);

            // «чипы»: категория, периодичность, дата начала
            int x = textLeft;
            Label[] chips =
            {
                Ui.Chip(category, Theme.PrimaryLight, Theme.Primary),
                Ui.Chip(frequency, ColorTranslator.FromHtml("#E0E7FF"), ColorTranslator.FromHtml("#4338CA")),
                Ui.Chip("с " + start.ToString("dd.MM.yyyy"), Theme.Line, Theme.Muted)
            };
            foreach (Label chip in chips)
            {
                chip.Left = x;
                chip.Top = 46;
                card.Controls.Add(chip);
                x += chip.Width + 8;
            }
            if (unreadHabits.Contains(id))
            {
                var note = Ui.Chip("Есть рекомендация", ColorTranslator.FromHtml("#FEF3C7"), ColorTranslator.FromHtml("#B45309"));
                note.Left = x;
                note.Top = 46;
                card.Controls.Add(note);
            }

            // описание (у менеджера и администратора ещё и владелец)
            string line = string.IsNullOrWhiteSpace(description) ? "без описания" : description;
            if (!ownOnly) line = "Владелец: " + owner + "  •  " + line;
            var lblDescription = new Label
            {
                Text = line,
                Font = Theme.BaseFont,
                ForeColor = Theme.Muted,
                AutoSize = false,
                AutoEllipsis = true,
                Left = textLeft,
                Top = 78,
                Width = card.Width - textLeft - rightZone,
                Height = 24
            };
            lblDescription.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            card.Controls.Add(lblDescription);

            // точки: последние 7 дней (справа сегодняшний день)
            int dotsLeft = card.Width - 16 - 122;
            for (int i = 0; i < 7; i++)
            {
                DateTime day = DateTime.Today.AddDays(-(6 - i));
                var dot = new Panel
                {
                    Left = dotsLeft + i * 18,
                    Top = 16,
                    Width = 14,
                    Height = 14,
                    BackColor = doneDates.Contains(day) ? Theme.Primary : Theme.Line
                };
                dot.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                refs.Dots[i] = dot;
                card.Controls.Add(dot);
            }
            var lblDots = new Label
            {
                Text = "последние 7 дней",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Theme.Muted,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Left = dotsLeft - 20,
                Top = 34,
                Width = 142,
                Height = 18
            };
            lblDots.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            card.Controls.Add(lblDots);

            // кнопки изменения и удаления
            if (canEdit)
            {
                var btnDelete = Ui.IconButton(Icons.Delete, "Удалить привычку", Theme.Danger,
                    ColorTranslator.FromHtml("#B91C1C"), Color.White, () => DeleteHabit(id, name));
                btnDelete.Left = card.Width - 16 - btnDelete.Width;
                btnDelete.Top = 68;
                btnDelete.Anchor = AnchorStyles.Top | AnchorStyles.Right;

                var btnEdit = Ui.IconButton(Icons.Edit, "Изменить привычку", Theme.Primary,
                    Theme.PrimaryDark, Color.White, () => EditHabit(id));
                btnEdit.Left = btnDelete.Left - 6 - btnEdit.Width;
                btnEdit.Top = 68;
                btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;

                card.Controls.Add(btnDelete);
                card.Controls.Add(btnEdit);
            }

            return card;
        }

        private static void PaintCheck(Button button, bool done)
        {
            button.Text = "✓";
            button.BackColor = done ? Theme.Primary : Theme.Line;
            button.ForeColor = done ? Color.White : Theme.Muted;
            button.FlatAppearance.MouseOverBackColor = done ? Theme.PrimaryDark : ColorTranslator.FromHtml("#CBD5E1");
            button.FlatAppearance.MouseDownBackColor = button.FlatAppearance.MouseOverBackColor;
        }

        /// <summary>Нажатие на круглую кнопку: отметить привычку выполненной сегодня или снять отметку.</summary>
        private void ToggleToday(CardRefs refs)
        {
            int updated = Db.Execute(
                "UPDATE habit_logs SET is_done = NOT is_done WHERE habit_id = @h AND log_date = CURRENT_DATE",
                Db.P("h", refs.HabitId));
            if (updated == 0)
            {
                Db.Execute(
                    "INSERT INTO habit_logs (habit_id, log_date, is_done) VALUES (@h, CURRENT_DATE, true)",
                    Db.P("h", refs.HabitId));
            }

            bool done = Convert.ToBoolean(Db.Scalar(
                "SELECT is_done FROM habit_logs WHERE habit_id = @h AND log_date = CURRENT_DATE",
                Db.P("h", refs.HabitId)));

            PaintCheck(refs.Check, done);
            refs.Dots[6].BackColor = done ? Theme.Primary : Theme.Line;
            LoadCards();
        }

        /// <summary>Карточки со счётчиками для обычного пользователя.</summary>
        private void LoadCards()
        {
            if (!ownOnly || lblCount == null) return;

            int total = Convert.ToInt32(Db.Scalar(
                "SELECT COUNT(*) FROM habits WHERE user_id = @u", Db.P("u", Session.UserId)));
            int today = Convert.ToInt32(Db.Scalar(
                "SELECT COUNT(*) FROM habit_logs l JOIN habits h ON h.habit_id = l.habit_id " +
                "WHERE h.user_id = @u AND l.log_date = CURRENT_DATE AND l.is_done", Db.P("u", Session.UserId)));
            object week = Db.Scalar(
                "SELECT ROUND(100.0 * COUNT(*) FILTER (WHERE l.is_done) / NULLIF(COUNT(*), 0)) " +
                "FROM habit_logs l JOIN habits h ON h.habit_id = l.habit_id " +
                "WHERE h.user_id = @u AND l.log_date > CURRENT_DATE - 7", Db.P("u", Session.UserId));

            lblCount.Text = total.ToString();
            lblToday.Text = today + " из " + total;
            lblWeek.Text = (week == null || week == DBNull.Value) ? "0%" : Convert.ToInt32(week) + "%";
        }

        private void AddHabit()
        {
            using (var dialog = new HabitDialog(-1, ownOnly ? Session.UserId : -1))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) Reload();
            }
        }

        private void EditHabit(int id)
        {
            using (var dialog = new HabitDialog(id, ownOnly ? Session.UserId : -1))
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) Reload();
            }
        }

        private void DeleteHabit(int id, string name)
        {
            if (!Ui.Confirm("Удалить привычку «" + name + "» вместе с отметками выполнения?")) return;

            Db.Execute("DELETE FROM habit_logs WHERE habit_id = @id", Db.P("id", id));
            Db.Execute("DELETE FROM habits WHERE habit_id = @id", Db.P("id", id));
            Reload();
        }

        private void Export()
        {
            Reports.ExportToExcel(lastData, "Привычки");
        }
    }
}
