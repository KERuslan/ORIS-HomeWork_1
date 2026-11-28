Тут два проекта:
Players.Api — сервер. Он возвращает фиксированный список игроков.
Players.Mobile — Android приложение. Оно получает список и показывает плитки.

Для запуска нужны .NET 10 SDK, workload maui-android, JDK 21,
Android SDK API 36 и стандартный Android Emulator.

Как запустить сервер:
1. В терминале из папки с PlayersDemo.slnx выполните:
   dotnet run --project Players.Api --launch-profile http
2. На компьютере откройте http://localhost:5091/api/users.
   Должен появиться список с именами и очками.
3. Терминал с сервером оставьте работать.

Как запустить приложение:
1. Запустите созданный эмулятор через Device Manager в Android Studio.
2. В Rider выберите Players.Mobile, режим Debug и свой эмулятор.
3. Нажмите Run. Список загрузится автоматически.

Адрес в приложении: http://10.0.2.2:5091/api/users.
10.0.2.2 — адрес компьютера для стандартного Android Emulator.
Порт 5091 должен совпадать в launchSettings.json и PlayersService.cs.
Для эмулятора команда adb reverse не нужна.

Если не установлен workload, выполните:
dotnet workload install maui-android

Где смотреть код:
Players.Api/Controllers/UsersController.cs — список и GET запрос.
Players.Api/Models/PlayerDto.cs — имя и очки игрока.
Players.Mobile/Services/PlayersService.cs — запрос к серверу.
Players.Mobile/MainPage.xaml — внешний вид и плитки.
Players.Mobile/MainPage.xaml.cs — загрузка и кнопка обновления.

Если меняете данные игроков, перезапустите сервер и обновите список в приложении.
HTTP разрешён только в Debug. Для публикации нужен HTTPS сервер.
Инструкция Word пока не обновлялась и относится к предыдущему варианту кода.
