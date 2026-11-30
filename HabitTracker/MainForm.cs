#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>
    /// Главное окно с боковой панелью навигации.
    /// Набор разделов зависит от роли:
    /// Администратор — всё, Менеджер — заявки и просмотр, Пользователь — свои привычки.
    /// </summary>
    public class MainForm : Form
    {
        private readonly Panel content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        private readonly Panel titleBar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.Surface };
        private readonly Label lblTitle = new Label();
        private readonly Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = Theme.Sidebar };
        private readonly FlowLayoutPanel nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Sidebar,
            Padding = new Padding(0, 8, 0, 0)
        };

        private readonly List<Button> navButtons = new List<Button>();
        private readonly List<string> titles = new List<string>();
        private readonly List<Control> pages = new List<Control>();

        public bool LoggedOut { get; private set; }

        public MainForm()
        {
            Theme.ApplyForm(this);
            Text = "Трекер привычек";
            Width = 1240;
            Height = 740;
            MinimumSize = new Size(1000, 560);
            StartPosition = FormStartPosition.CenterScreen;

            // заголовок текущего раздела над содержимым
            lblTitle.Font = new Font("Segoe UI Semibold", 18F);
            lblTitle.ForeColor = Theme.TextColor;
            lblTitle.AutoSize = true;
            lblTitle.Left = 24;
            lblTitle.Top = 14;
            titleBar.Controls.Add(lblTitle);

            BuildSidebar();
            BuildPages();

            content.Controls.Add(titleBar);   // добавляется после страниц, чтобы оказаться сверху
            Controls.Add(content);
            Controls.Add(sidebar);

            Shown += (s, e) => SelectPage(0);
        }

        private void BuildSidebar()
        {
            // название приложения
            var brand = new Panel { Dock = DockStyle.Top, Height = 84, BackColor = Theme.Sidebar };
            var lblBrand = new Label
            {
                Text = "Трекер привычек",
                Font = new Font("Segoe UI Semibold", 15F),
                ForeColor = Color.White,
                AutoSize = true,
                Left = 20,
                Top = 26
            };
            var accent = new Panel { Left = 22, Top = 62, Width = 40, Height = 4, BackColor = Theme.Primary };
            brand.Controls.Add(lblBrand);
            brand.Controls.Add(accent);

            // имя пользователя, роль и кнопка выхода внизу
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 122, BackColor = Theme.Sidebar };
            var lblUser = new Label
            {
                Text = Session.FullName,
                Font = Theme.BoldFont,
                ForeColor = Color.White,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 20,
                Top = 14,
                Width = 210,
                Height = 22
            };
            var lblRole = new Label
            {
                Text = Session.Role,
                Font = Theme.BaseFont,
                ForeColor = ColorTranslator.FromHtml("#94A3B8"),
                AutoSize = false,
                Left = 20,
                Top = 38,
                Width = 210,
                Height = 22
            };
            var btnLogout = new Button { Text = "Выйти", Left = 20, Top = 70, Width = 210, Height = 38 };
            Theme.Style(btnLogout, Theme.SidebarHover, ColorTranslator.FromHtml("#374151"), Color.White);
            btnLogout.Click += (s, e) =>
            {
                LoggedOut = true;
                Close();
            };
            bottom.Controls.Add(lblUser);
            bottom.Controls.Add(lblRole);
            bottom.Controls.Add(btnLogout);

            // сначала область навигации (Fill), затем верх и низ
            sidebar.Controls.Add(nav);
            sidebar.Controls.Add(brand);
            sidebar.Controls.Add(bottom);
        }

        private void BuildPages()
        {
            switch (Session.Role)
            {
                case RoleNames.Admin:
                    AddPage("Пользователи", new UsersPage());
                    AddPage("Привычки", new HabitsPage(false, true));
                    AddPage("Заявки", new RequestsPage(RequestMode.Admin));
                    AddPage("Справочники", new DictionariesPage());
                    AddPage("Отчёт", new StatsPage(true));
                    break;

                case RoleNames.Manager:
                    AddPage("Заявки на привычки", new RequestsPage(RequestMode.Manager));
                    AddPage("Привычки пользователей", new HabitsPage(false, false));
                    AddPage("Отчёт", new StatsPage(true));
                    break;

                default:
                    AddPage("Мои привычки", new HabitsPage(true, true));
                    AddPage("Статистика", new StatsPage(false));
                    AddPage("Мои заявки", new RequestsPage(RequestMode.User));
                    break;
            }
        }

        private void AddPage(string title, Control page)
        {
            int index = pages.Count;

            var button = new Button
            {
                Text = title,
                Width = 250,
                Height = 48,
                Margin = new Padding(0, 1, 0, 1),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(22, 0, 0, 0),
                Font = Theme.BaseFont,
                ForeColor = Theme.SidebarText,
                BackColor = Theme.Sidebar,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            button.FlatAppearance.MouseDownBackColor = Theme.SidebarHover;
            button.Click += (s, e) => SelectPage(index);
            nav.Controls.Add(button);

            page.Dock = DockStyle.Fill;
            page.Visible = false;
            content.Controls.Add(page);

            navButtons.Add(button);
            titles.Add(title);
            pages.Add(page);
        }

        private void SelectPage(int index)
        {
            if (index < 0 || index >= pages.Count) return;

            for (int i = 0; i < pages.Count; i++)
            {
                bool active = i == index;
                pages[i].Visible = active;
                navButtons[i].BackColor = active ? Theme.Primary : Theme.Sidebar;
                navButtons[i].ForeColor = active ? Color.White : Theme.SidebarText;
                navButtons[i].Font = active ? Theme.BoldFont : Theme.BaseFont;
                navButtons[i].FlatAppearance.MouseOverBackColor = active ? Theme.Primary : Theme.SidebarHover;
            }
            lblTitle.Text = titles[index];

            var page = pages[index] as IPage;
            if (page == null) return;
            try { page.Reload(); }
            catch (Exception ex) { Errors.Show(ex); }
        }
    }
}
