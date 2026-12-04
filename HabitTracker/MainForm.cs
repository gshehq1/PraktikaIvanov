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
    /// Администратор — управление системой, Менеджер — работа с подопечными, Пользователь — свои привычки.
    /// </summary>
    public class MainForm : Form
    {
        private readonly Panel content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        private readonly Panel titleBar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Theme.Background };
        private readonly Label lblTitle = new Label();
        private readonly Panel sidebar = new Panel { Dock = DockStyle.Left, Width = 250, BackColor = Theme.Sidebar };
        private readonly FlowLayoutPanel nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Theme.Sidebar,
            Padding = new Padding(0, 6, 0, 0)
        };
        private Label lblUser;

        private readonly List<NavItem> navItems = new List<NavItem>();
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

            // заголовок текущего раздела
            lblTitle.Font = new Font("Segoe UI Semibold", 18F);
            lblTitle.ForeColor = Theme.TextColor;
            lblTitle.AutoSize = true;
            lblTitle.Left = 24;
            lblTitle.Top = 16;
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
            // название приложения со значком
            var brand = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Theme.Sidebar };
            var logo = Ui.Icon(Icons.Check, 13F, Color.White);
            logo.BackColor = Theme.Primary;
            logo.SetBounds(20, 20, 40, 40);
            var logoPath = new System.Drawing.Drawing2D.GraphicsPath();
            logoPath.AddEllipse(0, 0, 40, 40);
            logo.Region = new Region(logoPath);
            var lblBrand = new Label
            {
                Text = "Трекер привычек",
                Font = new Font("Segoe UI Semibold", 13F),
                ForeColor = Color.White,
                AutoSize = true,
                Left = 70,
                Top = 27
            };
            brand.Controls.Add(logo);
            brand.Controls.Add(lblBrand);

            // пользователь и выход внизу
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 124, BackColor = Theme.Sidebar };
            var avatar = new AvatarPanel(Session.FullName, 40) { Left = 20, Top = 14 };
            avatar.BackColor = Theme.Sidebar;
            lblUser = new Label
            {
                Text = Session.FullName,
                Font = Theme.BoldFont,
                ForeColor = Color.White,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 70,
                Top = 14,
                Width = 164,
                Height = 20
            };
            var lblRole = new Label
            {
                Text = Session.Role,
                Font = new Font("Segoe UI", 9F),
                ForeColor = ColorTranslator.FromHtml("#94A3B8"),
                AutoSize = false,
                Left = 70,
                Top = 34,
                Width = 164,
                Height = 20
            };
            var btnLogout = new Button { Text = "Выйти", Left = 20, Top = 70, Width = 210, Height = 40 };
            Theme.Style(btnLogout, Theme.SidebarHover, ColorTranslator.FromHtml("#374151"), Color.White);
            btnLogout.Click += (s, e) =>
            {
                LoggedOut = true;
                Close();
            };
            bottom.Controls.Add(avatar);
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
            var profile = new ProfilePage();
            profile.ProfileChanged += () => lblUser.Text = Session.FullName;

            switch (Session.Role)
            {
                case RoleNames.Admin:
                    AddPage(Icons.Home, "Обзор", new OverviewPage());
                    AddPage(Icons.People, "Пользователи", new UsersPage());
                    AddPage(Icons.Check, "Привычки", new HabitsPage(false, true));
                    AddPage(Icons.Library, "Справочники", new DictionariesPage());
                    AddPage(Icons.Report, "Отчёт", new StatsPage(true));
                    break;

                case RoleNames.Manager:
                    AddPage(Icons.People, "Подопечные", new WardsPage());
                    AddPage(Icons.Check, "Привычки пользователей", new HabitsPage(false, false));
                    AddPage(Icons.Chat, "Мои рекомендации", new CommentsPage(CommentsMode.Manager));
                    AddPage(Icons.Report, "Отчёт", new StatsPage(true));
                    break;

                default:
                    AddPage(Icons.Check, "Мои привычки", new HabitsPage(true, true));
                    AddPage(Icons.Chat, "Рекомендации", new CommentsPage(CommentsMode.User));
                    AddPage(Icons.Calendar, "Статистика", new StatsPage(false));
                    break;
            }

            AddPage(Icons.Person, "Профиль", profile);
        }

        private void AddPage(string glyph, string title, Control page)
        {
            int index = pages.Count;

            var item = new NavItem(glyph, title);
            item.Click += (s, e) => SelectPage(index);
            nav.Controls.Add(item);

            page.Dock = DockStyle.Fill;
            page.Visible = false;
            content.Controls.Add(page);

            navItems.Add(item);
            titles.Add(title);
            pages.Add(page);
        }

        private void SelectPage(int index)
        {
            if (index < 0 || index >= pages.Count) return;

            for (int i = 0; i < pages.Count; i++)
            {
                pages[i].Visible = i == index;
                navItems[i].Active = i == index;
            }
            lblTitle.Text = titles[index];

            var page = pages[index] as IPage;
            if (page == null) return;
            try { page.Reload(); }
            catch (Exception ex) { Errors.Show(ex); }
        }
    }
}
