#nullable disable
using System;
using System.Windows.Forms;

namespace HabitTracker
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Сохранённые данные подключения (если программу уже запускали)
            Db.ConnectionString = ConnectionSettings.Load();

            bool ready = false;
            if (!string.IsNullOrEmpty(Db.ConnectionString))
            {
                try
                {
                    Db.EnsureStatuses();   // заодно проверяет подключение
                    ready = true;
                }
                catch (Exception)
                {
                    ready = false;
                }
            }

            // Если данных нет или подключиться не удалось — спрашиваем их в окне
            while (!ready)
            {
                using (var dialog = new ConnectionDialog())
                {
                    if (dialog.ShowDialog() != DialogResult.OK) return;
                    Db.ConnectionString = dialog.ConnectionString;
                }

                try
                {
                    Db.EnsureStatuses();
                    ready = true;
                }
                catch (Exception ex)
                {
                    Errors.Show(ex);
                }
            }

            Application.Run(new LoginForm());
        }
    }
}
