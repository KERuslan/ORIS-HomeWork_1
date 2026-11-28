using System.Net.Http.Json;
using Players.Mobile.Models;

namespace Players.Mobile.Services
{
    // Тут находится код, который получает игроков с сервера
    // Вынесли его в отдельный класс, чтобы не смешивать запрос и оформление экрана
    public class PlayersService
    {
        // 10.0.2.2 — адрес нашего компьютера для стандартного Android Emulator
        // localhost внутри эмулятора указывает на сам эмулятор
        // 5091 — порт сервера. Он должен совпадать с launchSettings.json
        public const string BaseUrl = "http://10.0.2.2:5091/";

        // HttpClient отправляет запросы по HTTP
        // Один клиент используем повторно, а не создаём при каждом нажатии кнопки
        private static readonly HttpClient client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        // async позволяет ждать ответ сервера, не блокируя экран приложения
        // Task<List<PlayerDto>> значит, что после ожидания получим список игроков
        public async Task<List<PlayerDto>> GetPlayersAsync()
        {
            string address = BaseUrl + "api/users";

            // Отправляем GET запрос и сразу преобразуем JSON в объекты PlayerDto
            // await ждёт завершения запроса. Ошибку обработаем на странице
            List<PlayerDto>? players =
                await client.GetFromJsonAsync<List<PlayerDto>>(address);

            // Если сервер вернул null, отдаём пустой список, чтобы экран не упал
            if (players == null)
            {
                return new List<PlayerDto>();
            }

            return players;
        }
    }
}
