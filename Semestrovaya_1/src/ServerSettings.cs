namespace Catan;

public class ServerSettings
{
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 8080;
    public string ConnectionString { get; set; } = "Host=127.0.0.1;Port=55435;Database=catan;Username=catan";
}
