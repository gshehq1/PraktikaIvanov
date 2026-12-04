#nullable disable
using System;
using System.Data;
using Npgsql;

namespace HabitTracker
{
    /// <summary>
    /// Работа с базой данных PostgreSQL.
    /// ВСЕ запросы приложения выполняются через параметры (@name) — это защита от SQL-инъекций.
    /// </summary>
    public static class Db
    {
        /// <summary>
        /// Строка подключения. Данные вводятся в окне при первом запуске программы
        /// и сохраняются на компьютере (см. ConnectionSettings.cs).
        /// </summary>
        public static string ConnectionString { get; set; }

        public static NpgsqlConnection GetConnection()
        {
            return new NpgsqlConnection(ConnectionString);
        }

        /// <summary>Создать параметр запроса (null превращается в NULL базы данных).</summary>
        public static NpgsqlParameter P(string name, object value)
        {
            return new NpgsqlParameter(name, value ?? DBNull.Value);
        }

        /// <summary>SELECT: вернуть таблицу результатов.</summary>
        public static DataTable Query(string sql, params NpgsqlParameter[] ps)
        {
            using (var conn = GetConnection())
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                var table = new DataTable();
                using (var adapter = new NpgsqlDataAdapter(cmd))
                {
                    adapter.Fill(table);
                }
                return table;
            }
        }

        /// <summary>INSERT / UPDATE / DELETE: вернуть число затронутых строк.</summary>
        public static int Execute(string sql, params NpgsqlParameter[] ps)
        {
            using (var conn = GetConnection())
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>Вернуть одно значение (первая ячейка результата).</summary>
        public static object Scalar(string sql, params NpgsqlParameter[] ps)
        {
            using (var conn = GetConnection())
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                if (ps != null && ps.Length > 0) cmd.Parameters.AddRange(ps);
                conn.Open();
                return cmd.ExecuteScalar();
            }
        }

        /// <summary>
        /// Справочник для выпадающего списка: столбцы id и name.
        /// Имена таблицы и столбцов задаются только в коде программы (не вводятся пользователем).
        /// </summary>
        public static DataTable Lookup(string table, string idColumn, string nameColumn)
        {
            return Query("SELECT " + idColumn + " AS id, CAST(" + nameColumn + " AS text) AS name FROM "
                         + table + " ORDER BY " + nameColumn);
        }

        /// <summary>Экранирование символов % и _ для поиска через ILIKE.</summary>
        public static string EscapeLike(string text)
        {
            return text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
        }

        /// <summary>
        /// Проверка подключения и создание таблиц кураторства, если их ещё нет:
        /// столбец users.curator_id и таблица habit_comments (рекомендации менеджера).
        /// Тестовые данные кураторства добавляются один раз.
        /// </summary>
        public static void EnsureSchema()
        {
            Execute("ALTER TABLE users ADD COLUMN IF NOT EXISTS curator_id integer " +
                    "REFERENCES users(user_id) ON DELETE SET NULL");
            Execute("CREATE TABLE IF NOT EXISTS habit_comments (" +
                    "comment_id serial PRIMARY KEY, " +
                    "habit_id integer NOT NULL REFERENCES habits(habit_id) ON DELETE CASCADE, " +
                    "manager_id integer NOT NULL REFERENCES users(user_id), " +
                    "comment_text varchar(500) NOT NULL CHECK (length(trim(comment_text)) > 0), " +
                    "created_at timestamp NOT NULL DEFAULT now(), " +
                    "is_read boolean NOT NULL DEFAULT false)");

            long comments = Convert.ToInt64(Scalar("SELECT COUNT(*) FROM habit_comments"));
            long curated = Convert.ToInt64(Scalar("SELECT COUNT(*) FROM users WHERE curator_id IS NOT NULL"));
            if (comments == 0 && curated == 0)
            {
                // каждому пользователю назначается один из менеджеров
                Execute("WITH m AS (SELECT array_agg(x.user_id ORDER BY x.user_id) AS ids " +
                        "FROM users x JOIN roles rx ON rx.role_id = x.role_id WHERE rx.role_name = 'Менеджер') " +
                        "UPDATE users u SET curator_id = m.ids[(u.user_id % array_length(m.ids, 1)) + 1] " +
                        "FROM m, roles r " +
                        "WHERE r.role_id = u.role_id AND r.role_name = 'Пользователь' AND m.ids IS NOT NULL");

                // по рекомендации на каждую привычку
                Execute("INSERT INTO habit_comments (habit_id, manager_id, comment_text, created_at, is_read) " +
                        "SELECT h.habit_id, u.curator_id, " +
                        "(ARRAY['Отличный темп, так держать!','Попробуйте отмечать привычку в одно и то же время.'," +
                        "'Добавьте напоминание на телефон.','Начните с малого и постепенно увеличивайте нагрузку.'," +
                        "'Хорошая серия, не пропускайте дни.','Выделите на привычку удобное время в расписании.'])[h.habit_id % 6 + 1], " +
                        "now() - (h.habit_id % 20) * interval '1 day', (h.habit_id % 3 = 0) " +
                        "FROM habits h JOIN users u ON u.user_id = h.user_id WHERE u.curator_id IS NOT NULL");
            }
        }
    }
}
