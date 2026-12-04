#nullable disable
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace HabitTracker
{
    /// <summary>Прокручиваемый список карточек (вместо таблицы). Карточки растягиваются по ширине окна.</summary>
    public class CardList : FlowLayoutPanel
    {
        public CardList()
        {
            Dock = DockStyle.Fill;
            FlowDirection = FlowDirection.TopDown;
            WrapContents = false;
            AutoScroll = true;
            BackColor = Theme.Background;
            Padding = new Padding(12, 8, 12, 12);
        }

        /// <summary>Ширина, которую должна иметь карточка сейчас.</summary>
        public int CardWidth
        {
            get { return Math.Max(480, ClientSize.Width - Padding.Horizontal - 4); }
        }

        /// <summary>Заменить содержимое списка. Если карточек нет — показать подсказку.</summary>
        public void Fill(List<Control> cards, string emptyText)
        {
            SuspendLayout();

            var old = new List<Control>();
            foreach (Control control in Controls) old.Add(control);
            Controls.Clear();
            foreach (Control control in old) control.Dispose();

            if (cards.Count == 0)
            {
                Controls.Add(new Label
                {
                    Text = emptyText,
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = Theme.Muted,
                    AutoSize = false,
                    Width = CardWidth,
                    Height = 140,
                    TextAlign = ContentAlignment.MiddleCenter
                });
            }
            else
            {
                foreach (Control card in cards)
                {
                    card.Width = CardWidth;
                    card.Margin = new Padding(0, 0, 0, 10);
                    Controls.Add(card);
                }
            }

            ResumeLayout(true);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            foreach (Control control in Controls) control.Width = CardWidth;
        }
    }

    /// <summary>Полоса прогресса: заполненная часть зависит от значения Fraction (от 0 до 1).</summary>
    public class BarPanel : Panel
    {
        public double Fraction { get; set; }

        public BarPanel()
        {
            SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var back = new SolidBrush(Theme.Line))
            {
                e.Graphics.FillRectangle(back, 0, 0, Width, Height);
            }
            double value = Math.Max(0, Math.Min(1, Fraction));
            int filled = (int)(Width * value);
            if (filled > 0)
            {
                using (var fill = new SolidBrush(Theme.Primary))
                {
                    e.Graphics.FillRectangle(fill, 0, 0, filled, Height);
                }
            }
        }
    }
}
