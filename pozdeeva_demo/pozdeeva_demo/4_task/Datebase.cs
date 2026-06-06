using System;
using Npgsql;

namespace pozdeeva_demo;

// Класс для работы с базой данных PostgreSQL.
// Содержит методы для авторизации, регистрации, блокировки и управления пользователями.
public class Database
{
    // Строка подключения к PostgreSQL. При необходимости поменяйте пароль, порт или имя БД.
    public static string connectionString = "Host=localhost;Port=5432;Username=postgres;Password=;Database=modules;";

    // Подготавливает таблицу users к работе с блокировкой.
    // Если столбцов ещё нет, они добавляются автоматически и старые данные не удаляются.
    private void EnsureUserColumns()
    {
        using var connection = new NpgsqlConnection(connectionString);
        connection.Open();

        string sql = @"
            ALTER TABLE users ADD COLUMN IF NOT EXISTS failed_attempts INTEGER NOT NULL DEFAULT 0;
            ALTER TABLE users ADD COLUMN IF NOT EXISTS is_blocked BOOLEAN NOT NULL DEFAULT FALSE;";

        using var command = new NpgsqlCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    // Проверяет, существует ли пользователь с указанным логином.
    // Возвращает true, если пользователь существует, иначе false.
    public bool UserExists(string login)
    {
        try
        {
            EnsureUserColumns();

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql = "SELECT COUNT(*) FROM users WHERE login = @login";
            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login);

            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }

    // Проверяет логин и пароль. Возвращает роль пользователя: "admin", "user", "blocked" или "" при ошибке.
    public string Login(string login, string password)
    {
        try
        {
            EnsureUserColumns();

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql = @"
                SELECT role, is_blocked
                FROM users
                WHERE login = @login AND password = @password";

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login);
            command.Parameters.AddWithValue("@password", password);

            using var reader = command.ExecuteReader();
            if (!reader.Read())
                return "";

            bool isBlocked = reader.GetBoolean(1);
            if (isBlocked)
                return "blocked";

            return reader.GetString(0);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return "";
        }
    }

    // Создаёт нового пользователя с ролью user.
    // Возвращает true, если регистрация успешна, иначе false.
    public bool RegisterUser(string login, string password)
    {
        try
        {
            EnsureUserColumns();

            if (UserExists(login))
                return false;

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string register = @"
                INSERT INTO users(login, password, role, failed_attempts, is_blocked)
                VALUES (@login, @password, @role, 0, false)";

            using var command = new NpgsqlCommand(register, connection);
            command.Parameters.AddWithValue("@login", login);
            command.Parameters.AddWithValue("@password", password);
            command.Parameters.AddWithValue("@role", "user");

            return command.ExecuteNonQuery() > 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }

    // Обновляет логин, пароль или оба значения у существующего пользователя.
    // newLogin - новый логин (если не пустой), password - новый пароль (если не пустой), oldLogin - текущий логин.
    // Возвращает true, если обновление выполнено, иначе false.
    public bool UpdateUser(string newLogin, string password, string oldLogin)
    {
        try
        {
            EnsureUserColumns();

            bool hasNewLogin = !string.IsNullOrWhiteSpace(newLogin);
            bool hasNewPassword = !string.IsNullOrWhiteSpace(password);

            if (!UserExists(oldLogin) || (!hasNewLogin && !hasNewPassword))
                return false;

            if (hasNewLogin && newLogin != oldLogin && UserExists(newLogin))
                return false;

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql;
            if (hasNewLogin && hasNewPassword)
                sql = "UPDATE users SET login = @newlogin, password = @password WHERE login = @oldLogin";
            else if (hasNewLogin)
                sql = "UPDATE users SET login = @newlogin WHERE login = @oldLogin";
            else
                sql = "UPDATE users SET password = @password WHERE login = @oldLogin";

            using var command = new NpgsqlCommand(sql, connection);
            // Добавляем параметры только если они присутствуют в SQL-запросе
            if (hasNewLogin)
                command.Parameters.AddWithValue("@newlogin", newLogin);
            if (hasNewPassword)
                command.Parameters.AddWithValue("@password", password);
            command.Parameters.AddWithValue("@oldLogin", oldLogin);

            return command.ExecuteNonQuery() > 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }

    // Увеличивает счётчик ошибок входа. При 3 ошибках пользователь блокируется.
    // Возвращает новое значение failed_attempts.
    public int AddFailedAttempt(string login)
    {
        try
        {
            EnsureUserColumns();

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql = @"
                UPDATE users
                SET failed_attempts = failed_attempts + 1,
                    is_blocked = CASE WHEN failed_attempts + 1 >= 3 THEN true ELSE is_blocked END
                WHERE login = @login
                RETURNING failed_attempts";

            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login);

            object? result = command.ExecuteScalar();
            return result == null ? 0 : Convert.ToInt32(result);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return 0;
        }
    }

    // Проверяет, заблокирована ли учётная запись.
    // Возвращает true, если заблокирован, иначе false.
    public bool IsUserBlocked(string login)
    {
        try
        {
            EnsureUserColumns();

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql = "SELECT is_blocked FROM users WHERE login = @login";
            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login);

            object? result = command.ExecuteScalar();
            return result != null && Convert.ToBoolean(result);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }

    // Сбрасывает счётчик ошибок после успешного входа.
    // Возвращает true, если сброс выполнен, иначе false.
    public bool ResetFailedAttempts(string login)
    {
        try
        {
            EnsureUserColumns();

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql = "UPDATE users SET failed_attempts = 0 WHERE login = @login";
            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login);

            return command.ExecuteNonQuery() > 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }

    // Снимает блокировку пользователя и обнуляет счётчик ошибок.
    // Возвращает true, если разблокировка выполнена, иначе false.
    public bool UnblockUser(string login)
    {
        try
        {
            EnsureUserColumns();

            using var connection = new NpgsqlConnection(connectionString);
            connection.Open();

            string sql = "UPDATE users SET failed_attempts = 0, is_blocked = false WHERE login = @login";
            using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("@login", login);

            return command.ExecuteNonQuery() > 0;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }
}