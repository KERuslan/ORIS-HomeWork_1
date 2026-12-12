using System.Reflection;
using Catan.Models;
using Npgsql;

namespace Catan.Data;

public interface IRepository<T> where T : Entity, new()
{
    Task<List<T>> All();
    Task<T?> Find(int id);
    Task<int> Save(T item);
    Task<bool> Delete(int id);
}

public class Repository<T> : IRepository<T> where T : Entity, new()
{
    private readonly NpgsqlDataSource db;
    public static readonly string Table = GetTableName();
    private static readonly List<PropertyInfo> properties = GetProperties();

    public Repository(NpgsqlDataSource source)
    {
        db = source;
    }

    private static string GetTableName()
    {
        TableAttribute? attribute = typeof(T).GetCustomAttribute<TableAttribute>();
        if (attribute == null)
            throw new InvalidOperationException("У модели не указана таблица.");
        return attribute.Name;
    }

    private static List<PropertyInfo> GetProperties()
    {
        List<PropertyInfo> result = new List<PropertyInfo>();
        foreach (PropertyInfo property in typeof(T).GetProperties())
        {
            if (property.Name != "Id")
                result.Add(property);
        }
        return result;
    }

    public static string Column(string name)
    {
        return "\"" + name.ToLowerInvariant() + "\"";
    }

    // copy a database row into a model
    private static T Read(NpgsqlDataReader reader)
    {
        T item = new T();
        item.Id = Convert.ToInt32(reader["id"]);
        foreach (PropertyInfo property in properties)
        {
            object value = reader[property.Name.ToLowerInvariant()];
            property.SetValue(item, Convert.ChangeType(value, property.PropertyType));
        }
        return item;
    }

    public async Task<List<T>> All()
    {
        await using NpgsqlCommand command = db.CreateCommand($"SELECT * FROM {Table} ORDER BY id DESC");
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();
        List<T> items = new List<T>();
        while (await reader.ReadAsync())
            items.Add(Read(reader));
        return items;
    }

    public async Task<T?> Find(int id)
    {
        await using NpgsqlCommand command = db.CreateCommand($"SELECT * FROM {Table} WHERE id=@id");
        command.Parameters.AddWithValue("id", id);
        await using NpgsqlDataReader reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
            return Read(reader);
        return null;
    }

    public async Task<int> Save(T item)
    {
        List<string> columns = new List<string>();
        List<string> parameters = new List<string>();
        List<string> assignments = new List<string>();
        foreach (PropertyInfo property in properties)
        {
            columns.Add(Column(property.Name));
            parameters.Add("@" + property.Name);
            assignments.Add(Column(property.Name) + "=@" + property.Name);
        }

        string sql;
        if (item.Id == 0)
        {
            sql = $"INSERT INTO {Table} ({string.Join(",", columns)}) " +
                  $"VALUES ({string.Join(",", parameters)}) RETURNING id";
        }
        else
        {
            sql = $"UPDATE {Table} SET {string.Join(",", assignments)} WHERE id=@id RETURNING id";
        }

        await using NpgsqlCommand command = db.CreateCommand(sql);
        foreach (PropertyInfo property in properties)
            command.Parameters.AddWithValue(property.Name, property.GetValue(item)!);
        if (item.Id != 0)
            command.Parameters.AddWithValue("id", item.Id);
        object? result = await command.ExecuteScalarAsync();
        if (result == null)
            throw new KeyNotFoundException("Запись не найдена.");
        item.Id = Convert.ToInt32(result);
        return item.Id;
    }

    public async Task<bool> Delete(int id)
    {
        await using NpgsqlCommand command = db.CreateCommand($"DELETE FROM {Table} WHERE id=@id");
        command.Parameters.AddWithValue("id", id);
        int deleted = await command.ExecuteNonQueryAsync();
        return deleted > 0;
    }
}
