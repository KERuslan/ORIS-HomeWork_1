using Catan.Controllers;
using Catan.Core;
using Catan.Data;
using Catan.Models;
using Npgsql;
using System.Text.Json;

namespace Catan;

internal class Program
{
    public static async Task<int> Main()
    {
        TextWriter originalError = Console.Error;
        StreamWriter? log = null;
        try
        {
            string logDirectory = Environment.GetEnvironmentVariable("CATAN_LOG_DIR")
                ?? Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(logDirectory);
            string logPath = Path.Combine(logDirectory, "server.log");
            log = new StreamWriter(logPath, append: true);
            log.AutoFlush = true;
            Console.SetError(TextWriter.Synchronized(log));
            Console.WriteLine("Журнал сервера: " + logPath);

            await RunServer();
            return 0;
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Сервер остановлен.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            Console.WriteLine("Ошибка запуска сервера: " + error.Message);
            return 1;
        }
        finally
        {
            Console.SetError(originalError);
            if (log != null)
                await log.DisposeAsync();
        }
    }

    private static async Task RunServer()
    {
        ServerSettings settings = await ReadSettings();
        string connection = Environment.GetEnvironmentVariable("CATAN_DB") ?? settings.ConnectionString;
        string address = Environment.GetEnvironmentVariable("CATAN_URL")
            ?? $"http://{settings.Host}:{settings.Port}/";

        await using NpgsqlDataSource db = NpgsqlDataSource.Create(connection);
        await InitializeDatabase(db);
        await CreateAdmin(db);

        Router router = new Router();
        string views = Path.Combine(AppContext.BaseDirectory, "Views");
        SiteController site = new SiteController(db, views);
        site.Register(router);

        using CancellationTokenSource shutdown = new CancellationTokenSource();
        Console.CancelKeyPress += (sender, args) =>
        {
            args.Cancel = true;
            shutdown.Cancel();
        };
        string staticFiles = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        HttpServer server = new HttpServer(router, staticFiles);
        Console.WriteLine("Сайт: " + address);
        Console.WriteLine("Для остановки нажмите Ctrl+C.");
        await server.Run(address, shutdown.Token);
    }

    private static async Task<ServerSettings> ReadSettings()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "settings.json");
        string json = await File.ReadAllTextAsync(path);
        ServerSettings? settings = JsonSerializer.Deserialize<ServerSettings>(json);
        if (settings == null || settings.Port < 1 || settings.Port > 65535)
            throw new InvalidOperationException("Проверьте settings.json.");
        return settings;
    }

    private static async Task InitializeDatabase(NpgsqlDataSource db)
    {
        string directory = Path.Combine(AppContext.BaseDirectory, "sql");
        string[] files = Directory.GetFiles(directory, "*.sql");
        Array.Sort(files);
        foreach (string file in files)
        {
            string sql = await File.ReadAllTextAsync(file);
            await using NpgsqlCommand command = db.CreateCommand(sql);
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task CreateAdmin(NpgsqlDataSource db)
    {
        Repository<User> users = new Repository<User>(db);
        if ((await users.All()).Count > 0)
            return;
        string? password = Environment.GetEnvironmentVariable("CATAN_ADMIN_PASSWORD");
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new InvalidOperationException("Задайте CATAN_ADMIN_PASSWORD: минимум 12 символов.");

        User admin = new User
        {
            Login = "admin",
            PasswordHash = Sessions.Hash(password),
            Role = "admin"
        };
        await users.Save(admin);
    }
}
