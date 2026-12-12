# Catan

## Локальный запуск

Требования: Windows, .NET SDK 9, PostgreSQL 18.
По умолчанию PostgreSQL установлен в `C:\Program Files\PostgreSQL\18\bin`.

1. Откройте `Start.cmd` в папке проекта.
2. Перейдите на http://127.0.0.1:8080/.
3. Для остановки сайта нажмите `Ctrl+C` в окне запуска.

Адрес панели администратора: http://127.0.0.1:8080/admin.
Логин: `admin`. Начальный пароль: `Catan-Captain-2026!`.
Пароль задаётся при первом запуске пустой базы; для другого пароля установите `CATAN_ADMIN_PASSWORD` до первого запуска.

Остановка локальной базы из PowerShell в папке проекта:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Stop-LocalDatabase.ps1
```

Другой путь PostgreSQL или порты:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Start-Local.ps1 -PostgresBin 'D:\PostgreSQL\18\bin' -DatabasePort 55435 -WebPort 5081
```

## Запуск через Rider

1. Откройте `Catan.sln`.
2. Запустите `Start-Database.cmd` для запуска локальной базы.
3. Выберите конфигурацию `Catan Local`.
4. Нажмите Run для запуска сайта, Stop для остановки.

Локальная база остаётся запущенной после остановки сайта.

## Запуск через Docker

Требование: запущенный Docker Desktop в режиме Linux containers.
Команды выполняются в папке проекта.

При первом запуске создайте `.env`, если файл ещё не существует:

```powershell
Copy-Item .env.example .env
```

Укажите в `.env` значения `POSTGRES_PASSWORD` и `CATAN_ADMIN_PASSWORD` вместо заглушек. Пароль администратора должен содержать минимум 12 символов.

Сборка и запуск сайта вместе с PostgreSQL:

```powershell
docker compose up --build -d
```

Сайт: http://127.0.0.1:8080/.
Логин администратора: `admin`, начальный пароль — `CATAN_ADMIN_PASSWORD` из `.env`.

Остановка и повторный запуск:

```powershell
docker compose stop
docker compose start
```

Просмотр журналов:

```powershell
docker compose logs --tail 50 web
```

Rider и Docker используют порт сайта 8080. Перед запуском из Rider остановите Docker-сайт:

```powershell
docker compose stop web
```

Перед запуском сайта в Docker остановите сайт кнопкой Stop в Rider.

## Подключение к PostgreSQL

| Параметр | Локальный запуск | Docker |
| --- | --- | --- |
| Сервер | 127.0.0.1 | 127.0.0.1 |
| Порт | 55435 | 55434 |
| База | catan | catan |
| Пользователь | catan | catan |
| Пароль | не требуется | POSTGRES_PASSWORD из .env |

В Rider откройте Database и добавьте источник PostgreSQL с указанными параметрами. При необходимости загрузите JDBC-драйвер и нажмите Test Connection.

Локальная база хранится в `.local/postgres`, база Docker — в томе `catan-data`. Это отдельные базы. Таблицы создаются при запуске сайта. Остановка серверов сохраняет данные.

## Настройки и тесты

Настройки сервера находятся в `src/settings.json`. Переменные `CATAN_URL` и `CATAN_DB` имеют приоритет над файлом; они используются скриптами запуска, Rider и Docker.

Запуск тестов MSTest:

```powershell
dotnet test Catan.sln
```

Для проверки CRUD укажите `CATAN_TEST_DB` — строку подключения к отдельной базе с выполненными SQL-скриптами. Без этой переменной тест CRUD пропускается.
