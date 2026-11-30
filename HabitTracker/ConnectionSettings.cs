#nullable disable
using System;
using System.IO;
using Npgsql;

namespace HabitTracker
{
    /// <summary>
    /// Хранение параметров подключения к базе данных на этом компьютере.
    /// Файл лежит в папке %AppData%\HabitTracker, поэтому в репозиторий GitHub пароль не попадает.
    /// Чтобы ввести данные заново, удалите файл connection.txt.
    /// </summary>
    public static class ConnectionSettings
    {
        private static string FilePath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HabitTracker");
                return Path.Combine(folder, "connection.txt");
            }
        }

        /// <summary>Прочитать сохранённую строку подключения (null, если её ещё нет).</summary>
        public static string Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                string text = File.ReadAllText(FilePath).Trim();
                return text.Length == 0 ? null : text;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void Save(string connectionString)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, connectionString);
            }
            catch (Exception)
            {
                // если сохранить не удалось, программа просто спросит данные при следующем запуске
            }
        }

        /// <summary>Собрать строку подключения (специальные символы в пароле экранируются сами).</summary>
        public static string Build(string host, int port, string database, string user, string password)
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = host,
                Port = port,
                Database = database,
                Username = user,
                Password = password
            };
            return builder.ConnectionString;
        }
    }
}
