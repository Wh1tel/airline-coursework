# Лабораторные работы по базам данных

**Авиакомпания · вариант 24 · ИТИ-31 · Азёма Н. И.**

[![Сборка и тесты](https://github.com/Wh1tel/airline-coursework/actions/workflows/ci.yml/badge.svg?branch=codex%2Flabsbd)](https://github.com/Wh1tel/airline-coursework/actions/workflows/ci.yml?query=branch%3Acodex%2Flabsbd)
[![Проверка SQL Server](https://github.com/Wh1tel/airline-coursework/actions/workflows/sqlserver.yml/badge.svg?branch=codex%2Flabsbd)](https://github.com/Wh1tel/airline-coursework/actions/workflows/sqlserver.yml)

| № | Этап | Исходники |
|---|---|---|
| 1 | Схема SQL Server, тестовые данные, представления и процедуры | [Скрипты](db/lab1) |
| 2 | Модели Database First и операции LINQ | [Консольное приложение](src/Airline.Lab02) |
| 3 | HTTP middleware, кэш таблиц, Cookie и Session | [ASP.NET Core без MVC](src/Airline.Lab03) |
| 4 | Миграция, инициализация из middleware, MVC и HTTP-кэш | [MVC](src/Airline.Web/Labs/Lab04Database.cs) |
| 5 | CRUD через Razor, Identity, роли, фильтры и тесты | [Контроллеры](src/Airline.Web/Controllers), [представления](src/Airline.Web/Views) |
| 6 | REST CRUD, Swagger, HTML-клиент и тесты контроллера | [API](src/Airline.Web/Controllers/FlightsApiController.cs), [HTML](src/Airline.Web/wwwroot/lab6) |

Отчёты Word и проверочные материалы находятся в папке [reports](reports). Исходная версия курсовой доступна в ветке [main](https://github.com/Wh1tel/airline-coursework/tree/main). Предметная модель, MVC-представления и правила обработки перелётов переиспользованы из этой версии.

## ЛР №1. MS SQL Server

1. На локальном SQL Server выполните `01-create-database.sql` с правом создания базы. Переключитесь на базу `AirlineLabs`.
2. В нужной пустой базе запустите в порядке нумерации `02-schema.sql`, `03-seed.sql`, `04-views-and-procedures.sql`, `05-verify.sql`. Последний скрипт выводит 10 строк из каждого представления и вызывает три процедуры в транзакции с откатом.
3. Для запуска на MonsterASP.NET создайте отдельную пустую учебную базу в панели хостинга. Подключитесь к ней в SSMS по выданным данным и выполните скрипты 02–05. Для готового сайта курсовой используется своя база.

Формат защищённой строки подключения:

```powershell
$env:ConnectionStrings__Airline = 'Server=<сервер>;Database=<учебная_БД>;User ID=<логин>;Password=<пароль>;Encrypt=True;TrustServerCertificate=False'
```

SQL Server 2022 в GitHub Actions разворачивается заново при каждом запуске. Результаты SQL и сгенерированные модели можно скачать из артефакта `sqlserver-labs`.

## ЛР №2. Database First

Установите .NET 10 SDK. SQL Server уже должен содержать данные из ЛР №1. Локальная конфигурация по умолчанию использует инстанс LocalDB. Для другого сервера задайте `ConnectionStrings__Airline`. Запуск из корня:

```powershell
dotnet run --project src/Airline.Lab02
```

Флаг `-- --read-only` оставляет только выборки. В обычном режиме INSERT, UPDATE и DELETE работают с проверочными строками в транзакции с откатом. Модели в `Generated` получены командой:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.14
dotnet ef dbcontext scaffold 'Name=ConnectionStrings:Airline' Microsoft.EntityFrameworkCore.SqlServer `
  --project src/Airline.Lab02 --output-dir Generated --namespace Airline.Lab02.Generated `
  --context AirlineSqlContext --no-onconfiguring --table Airports --table AircraftModels `
  --table Aircraft --table Employees --table Routes --table Flights --table Tickets `
  --table ModelApprovals --table CrewAssignments
```

Для консольного проекта, если EF CLI не разрешает именованное подключение, передайте строку из переменной `$env:ConnectionStrings__Airline` первым аргументом команды. `--no-onconfiguring` исключает её из сгенерированного кода.

## ЛР №3. HTTP без MVC

```powershell
dotnet run --project src/Airline.Lab03 --no-launch-profile --urls http://localhost:5193
```

На главной странице доступны таблицы. `/Routes` показывает первые 20 строк, кэш действует 288 секунд. `/info` показывает данные HTTP-клиента. Форма `/searchform1` сохраняет фильтры в cookie, `/searchform2` — в Session. Произвольный неизвестный адрес возвращает 404.

## ЛР №4. Модели, контроллеры и кэширование MVC

```powershell
dotnet run --project src/Airline.Web --no-launch-profile --urls http://localhost:5194 -- --Lab=4
```

Первый запрос создаёт и заполняет учебную базу. Откройте `/LabAirports`, `/LabAircraft`, `/LabRoutes`. В HTTP-ответе `Cache-Control: public,max-age=288`. Сравните `X-Generated-Utc` при двух обычных запросах одного URL. При переключении страницы используется отдельная запись кэша. В инструментах разработчика откройте Network и оставьте флажок Disable cache снятым.

Для проверки миграции на SQL Server используйте отдельную пустую БД `AirlineLabsMvc` и передайте `--Database:Provider=SqlServer` после `--Lab=4`. Переменная подключения должна указывать на эту базу. В режиме SQLite схема создаётся через `EnsureCreatedAsync`.

## ЛР №5. MVC с аутентификацией и авторизацией

На первом запуске задайте email и пароль администратора. Закройте терминал или удалите переменную пароля после создания учётной записи.

```powershell
$env:Lab05__AdminEmail = 'admin@airline.test'
$secret = Read-Host 'Пароль администратора (10+ символов, верхний и нижний регистр, цифра и знак)' -MaskInput
$env:Lab05__AdminPassword = $secret
Remove-Variable secret
dotnet run --project src/Airline.Web --no-launch-profile --urls http://localhost:5195 -- --Lab=5
```

Администратор управляет пользователями и работает со справочниками. Оператор работает с данными авиакомпании и не получает доступ к управлению пользователями. Начните со справочников «Аэропорты», «Самолёты» и «Рейсы». Фильтры списков сохраняются в Session с разделением по учётным записям. Чтобы сбросить их, уберите значения и отправьте форму.

## ЛР №6. Web API

```powershell
dotnet run --project src/Airline.Web --no-launch-profile --urls http://localhost:5196 -- --Lab=6
```

На `/` доступна HTML-страница с поиском и CRUD перелётов. На `/swagger` доступны операции REST. HTML-клиент показывает коды аэропортов, номер рейса и бортовой номер. Сценарий проверки: добавьте перелёт на свободную дату, измените статус на «Посадка» и удалите запись.

## Общая проверка

```powershell
dotnet build Airline.slnx -c Release
dotnet test Airline.slnx -c Release --no-build
```

Веб-лабораторные по умолчанию создают отдельные базы SQLite. Чтобы использовать SQL Server в ЛР №3, 5 или 6, подготовьте схему из ЛР №1, задайте `Database__Provider=SqlServer` и `ConnectionStrings__Airline`. Для изменяющих операций ЛР №5 и №6 используйте отдельные учебные базы. Учётные записи ЛР №5 хранятся в отдельном файле SQLite. Все демонстрационные записи вымышлены.
