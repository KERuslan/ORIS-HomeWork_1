// Тут создаём сервер и читаем его настройки
var builder = WebApplication.CreateBuilder(args);

// Добавляем поддержку контроллеров
// Без этого сервер не сможет использовать наш UsersController
builder.Services.AddControllers();

var app = builder.Build();

// Подключаем адреса, которые указаны в контроллерах
// Например, запрос /api/users попадёт в UsersController
app.MapControllers();

// Запускаем сервер. Пока он работает, приложение может получать игроков
app.Run();
