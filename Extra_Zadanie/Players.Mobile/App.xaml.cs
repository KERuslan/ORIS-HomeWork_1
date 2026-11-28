namespace Players.Mobile
{
    public partial class App : Application
    {
        public App()
        {
            // Загружаем настройки и ресурсы из App.xaml
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            // При запуске приложения открываем страницу со списком игроков
            return new Window(new MainPage());
        }
    }
}
