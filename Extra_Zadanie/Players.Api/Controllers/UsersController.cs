using Microsoft.AspNetCore.Mvc;
using Players.Api.Models;

namespace Players.Api.Controllers
{
    // Этот класс будет обрабатывать запросы к API
    [ApiController]
    // Тут задаём адрес контроллера: http://localhost:5091/api/users
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        // Это наш фиксированный список. Базу данных тут не используем
        // static значит, что список общий для всех экземпляров контроллера
        // readonly не даёт заменить саму переменную другим списком
        // При этом readonly не запрещает менять элементы, просто мы тут их не меняем
        private static readonly List<PlayerDto> players = new List<PlayerDto>
        {
            new PlayerDto { Name = "Александр", Score = 2450 },
            new PlayerDto { Name = "Мария", Score = 2180 },
            new PlayerDto { Name = "Даниил", Score = 1970 },
            new PlayerDto { Name = "Анна", Score = 1860 },
            new PlayerDto { Name = "Михаил", Score = 1720 },
            new PlayerDto { Name = "София", Score = 1580 },
            new PlayerDto { Name = "Артём", Score = 1430 },
            new PlayerDto { Name = "Полина", Score = 1290 }
        };

        // GET используем, когда хотим получить данные с сервера
        [HttpGet]
        public List<PlayerDto> Get()
        {
            // Возвращаем список. ASP.NET Core сам преобразует его в JSON
            // Приложение получит массив объектов с полями name и score
            return players;
        }
    }
}
