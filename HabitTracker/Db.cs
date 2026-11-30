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

        /// <summary>Служебный статус «Получена» нужен для связанного процесса с заявками.</summary>
        public static void EnsureStatuses()
        {
            Execute("INSERT INTO request_statuses (status_name) SELECT @s " +
                    "WHERE NOT EXISTS (SELECT 1 FROM request_statuses WHERE status_name = @s)",
                    P("s", Statuses.Received));
        }
    }
}
