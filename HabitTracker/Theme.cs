#nullable disable
using System;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Значки (шрифт Segoe MDL2 Assets, есть в Windows 10 и 11).</summary>
    public static class Icons
    {
        public const string Home = "\uE80F";
        public const string People = "\uE716";
        public const string Person = "\uE77B";
        public const string Check = "\uE73E";
        public const string Edit = "\uE70F";
        public const string Delete = "\uE74D";
        public const string Add = "\uE710";
        public const string Chat = "\uE8BD";
        public const string Report = "\uE8A5";
        public const string Library = "\uE8F1";
        public const string Exit = "\uE7E8";
        public const string Calendar = "\uE787";
        public const string Mail = "\uE715";
        public const string Lock = "\uE72E";
    }

    /// <summary>Единое оформление приложения: цвета, шрифты, стили кнопок, таблиц и карточек.</summary>
    public static class Theme
    {
        // ===== цвета (чтобы сменить стиль, достаточно поменять эти значения) =====
        public static readonly Color Primary = ColorTranslator.FromHtml("#0F766E");       // основной (бирюзовый)
        public static readonly Color PrimaryDark = ColorTranslator.FromHtml("#115E59");   // при наведении
        public static readonly Color PrimaryLight = ColorTranslator.FromHtml("#CCFBF1");  // выделение строк
        public static readonly Color Accent = ColorTranslator.FromHtml("#F59E0B");        // отчёты (янтарный)
        public static readonly Color Danger = ColorTranslator.FromHtml("#DC2626");        // удаление, отказ
        public static readonly Color Neutral = ColorTranslator.FromHtml("#64748B");       // второстепенные кнопки
        public static readonly Color Background = ColorTranslator.FromHtml("#F1F5F9");    // фон окон
        public static readonly Color Surface = Color.White;                               // карточки, таблицы
        public static readonly Color TextColor = ColorTranslator.FromHtml("#0F172A");
        public static readonly Color Muted = ColorTranslator.FromHtml("#64748B");
        public static readonly Color Line = ColorTranslator.FromHtml("#E2E8F0");

        public static readonly Color Sidebar = ColorTranslator.FromHtml("#111827");        // боковая панель
        public static readonly Color SidebarHover = ColorTranslator.FromHtml("#1F2937");
        public static readonly Color SidebarText = ColorTranslator.FromHtml("#CBD5E1");

        // ===== шрифты =====
        public static readonly Font BaseFont = new Font("Segoe UI", 10F);
        public static readonly Font BoldFont = new Font("Segoe UI Semibold", 10F);

        /// <summary>Карточка со счётчиком (подпись и крупное число).</summary>
        public static Panel Card(string caption, string glyph, out Label valueLabel)
        {
            var card = new Panel { Width = 250, Height = 92, BackColor = Surface, Margin = new Padding(8) };
            var iconBack = Ui.Icon(glyph, 14F, Primary);
            iconBack.BackColor = PrimaryLight;
            iconBack.SetBounds(188, 24, 44, 44);
            var path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddEllipse(0, 0, 44, 44);
            iconBack.Region = new Region(path);
            card.Controls.Add(iconBack);
            var captionLabel = new Label { Text = caption, ForeColor = Muted, Font = BaseFont, AutoSize = true, Left = 16, Top = 12 };
            valueLabel = new Label
            {
                Text = "–",
                ForeColor = Primary,
                Font = new Font("Segoe UI Semibold", 22F),
                AutoSize = true,
                Left = 14,
                Top = 36
            };
            card.Controls.Add(captionLabel);
            card.Controls.Add(valueLabel);
            return card;
        }

        /// <summary>Общие настройки окна.</summary>
        public static void ApplyForm(Form form)
        {
            form.Font = BaseFont;
            form.BackColor = Background;
            form.ForeColor = TextColor;
        }

        /// <summary>Цвет кнопки выбирается по её названию.</summary>
        public static void StyleButton(Button button)
        {
            string text = button.Text ?? "";
            Color normal = Primary;
            Color hover = PrimaryDark;
            Color fore = Color.White;

            if (text.StartsWith("Удалить") || text.StartsWith("Отклонить"))
            {
                normal = Danger;
                hover = ColorTranslator.FromHtml("#B91C1C");
            }
            else if (text.StartsWith("Отмена") || text.StartsWith("Выйти") || text.StartsWith("Обновить") || text.StartsWith("Сбросить") || text.StartsWith("Закрыть"))
            {
                normal = Neutral;
                hover = ColorTranslator.FromHtml("#475569");
            }
            else if (text.StartsWith("Отчёт"))
            {
                normal = Accent;
                hover = ColorTranslator.FromHtml("#D97706");
                fore = TextColor;
            }

            Style(button, normal, hover, fore);
        }

        public static void Style(Button button, Color normal, Color hover, Color fore)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;
            button.BackColor = normal;
            button.ForeColor = fore;
            button.FlatAppearance.MouseOverBackColor = hover;
            button.FlatAppearance.MouseDownBackColor = hover;
            button.Font = BoldFont;
            button.Cursor = Cursors.Hand;
        }

        /// <summary>Кнопка с рамкой на белом фоне (второстепенное действие).</summary>
        public static void StyleOutline(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.UseVisualStyleBackColor = false;
            button.BackColor = Surface;
            button.ForeColor = Primary;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Primary;
            button.FlatAppearance.MouseOverBackColor = PrimaryLight;
            button.FlatAppearance.MouseDownBackColor = PrimaryLight;
            button.Font = BoldFont;
            button.Cursor = Cursors.Hand;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = Surface;
            grid.GridColor = Line;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 38;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Primary;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Primary;
            grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

            grid.DefaultCellStyle.Font = BaseFont;
            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = TextColor;
            grid.DefaultCellStyle.SelectionBackColor = PrimaryLight;
            grid.DefaultCellStyle.SelectionForeColor = TextColor;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);

            grid.AlternatingRowsDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FAFC");
            grid.RowTemplate.Height = 30;
        }
    }
}
