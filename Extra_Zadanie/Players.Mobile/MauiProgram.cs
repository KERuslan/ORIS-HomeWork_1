namespace Players.Mobile
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            // Создаём приложение MAUI
            var builder = MauiApp.CreateBuilder();

            // Указываем App как главный класс приложения
            builder.UseMauiApp<App>();

            // Собираем настройки и возвращаем готовое приложение
            return builder.Build();
        }
    }
}
