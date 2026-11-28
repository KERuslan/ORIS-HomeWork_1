using System.Net.Http;
using System.Text.Json;
using Players.Mobile.Models;
using Players.Mobile.Services;

namespace Players.Mobile
{
    public partial class MainPage : ContentPage
    {
        // Через этот объект будем получать список с сервера
        private PlayersService playersService = new PlayersService();

        // Пока идёт один запрос, второй запускать не будем
        private bool isLoading = false;

        public MainPage()
        {
            // Создаём элементы экрана из MainPage.xaml
            // После этого можно обращаться к кнопке, списку и надписи по имени
            InitializeComponent();
        }

        // Этот метод вызывается, когда страница появляется на экране
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadPlayersAsync();
        }

        // Сюда попадаем, когда нажимаем кнопку обновления
        // async void используем для события; сама загрузка возвращает Task
        private async void OnReloadClicked(object? sender, EventArgs e)
        {
            await LoadPlayersAsync();
        }

        private async Task LoadPlayersAsync()
        {
            if (isLoading)
            {
                return;
            }

            isLoading = true;
            ReloadButton.IsEnabled = false;
            Loader.IsVisible = true;
            Loader.IsRunning = true;
            StatusLabel.Text = "Загрузка игроков...";

            // В try выполняем запрос. Если он не получится, сработает catch
            try
            {
                List<PlayerDto> players = await playersService.GetPlayersAsync();

                // Отдаём список элементу CollectionView
                // Он сам создаст плитку для каждого игрока по шаблону из XAML
                // Каждый раз заменяем весь список, поэтому записи не дублируются
                PlayersView.ItemsSource = players;
                StatusLabel.Text = "Игроков: " + players.Count;
            }
            catch (HttpRequestException)
            {
                // Например, сервер выключен или в адресе указан другой порт
                StatusLabel.Text = "Нет связи с сервером. Проверьте API и адрес.";
            }
            catch (TaskCanceledException)
            {
                // В нашем запросе нет ручной отмены, поэтому это может быть тайм-аут
                StatusLabel.Text = "Не дождались ответа за 15 секунд.";
            }
            catch (JsonException)
            {
                // Связь есть, но ответ не удалось прочитать как список игроков
                StatusLabel.Text = "Сервер вернул данные в другом формате.";
            }
            finally
            {
                // Этот блок выполнится и после успеха, и после ошибки
                // Убираем загрузку и снова разрешаем нажать кнопку
                Loader.IsRunning = false;
                Loader.IsVisible = false;
                ReloadButton.IsEnabled = true;
                isLoading = false;
            }
        }
    }
}
