#nullable disable
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Пункт боковой панели: значок и название. Подсвечивается при наведении и когда выбран.</summary>
    public class NavItem : Panel
    {
        private readonly Label icon;
        private readonly Label text;
        private bool active;
        private bool hover;

        public NavItem(string glyph, string title)
        {
            Width = 250;
            Height = 48;
            Margin = new Padding(0, 1, 0, 1);
            Cursor = Cursors.Hand;

            icon = Ui.Icon(glyph, 13F, Theme.SidebarText);
            icon.Left = 18;
            icon.Top = 8;

            text = new Label
            {
                Text = title,
                Font = Theme.BaseFont,
                ForeColor = Theme.SidebarText,
                AutoSize = false,
                AutoEllipsis = true,
                Left = 62,
                Top = 0,
                Width = 176,
                Height = 48,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = Color.Transparent
            };

            Controls.Add(icon);
            Controls.Add(text);

            foreach (Control control in new Control[] { this, icon, text })
            {
                control.MouseEnter += (s, e) => { hover = true; Apply(); };
                control.MouseLeave += (s, e) =>
                {
                    hover = ClientRectangle.Contains(PointToClient(Cursor.Position));
                    Apply();
                };
                control.Cursor = Cursors.Hand;
            }
            icon.Click += (s, e) => OnClick(e);
            text.Click += (s, e) => OnClick(e);

            Apply();
        }

        public bool Active
        {
            get { return active; }
            set { active = value; Apply(); }
        }

        private void Apply()
        {
            BackColor = active ? Theme.Primary : (hover ? Theme.SidebarHover : Theme.Sidebar);
            icon.ForeColor = active ? Color.White : Theme.SidebarText;
            text.ForeColor = active ? Color.White : Theme.SidebarText;
            text.Font = active ? Theme.BoldFont : Theme.BaseFont;
        }
    }

    /// <summary>Круглый «аватар» с инициалами пользователя.</summary>
    public class AvatarPanel : Panel
    {
        private readonly string initials;
        private readonly Color color;

        public AvatarPanel(string fullName, int size)
        {
            Width = size;
            Height = size;
            color = Theme.Primary;
            initials = MakeInitials(fullName);
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        private static string MakeInitials(string name)
        {
            string[] parts = (name ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpper();
            return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpper();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Theme.Surface);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var brush = new SolidBrush(color))
            {
                e.Graphics.FillEllipse(brush, 0, 0, Width - 1, Height - 1);
            }
            using (var font = new Font("Segoe UI Semibold", Width / 3.2F))
            {
                TextRenderer.DrawText(e.Graphics, initials, font, new Rectangle(0, 0, Width, Height), Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
