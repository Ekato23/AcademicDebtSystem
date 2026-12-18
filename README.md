# AcademicDebtSystem

## Запуск Swagger в Visual Studio

1. Установите .NET 10 SDK и версию Visual Studio с поддержкой .NET 10.
2. Откройте `AcademicDebtAPI.slnx` и назначьте **AcademicDebtAPI** запускаемым проектом.
3. Выберите профиль **http** или **https** и запустите проект. Оба профиля открывают `/swagger`.
   HTTP: `http://localhost:5208/swagger`; HTTPS: `https://localhost:7179/swagger`.

Из терминала:

```sh
dotnet run --project AcademicDebtAPI --launch-profile http
```

Swagger доступен только в `Development`. Для его страницы и документа
`/swagger/v1/swagger.json` не нужны запущенная MySQL и внешние API.
Контроллеры работы с задолженностями и пересдачами требуют базу `retakeflow`
с соответствующими таблицами. Миграции и создание схемы автоматически не запускаются.

## Локальные настройки

Адрес Admissions API взят из `lick50001/Up_Kazakov_Tsoi`, ветка `master`.
Dev Tunnel должен быть запущен владельцем сервиса; при смене адреса обновите `AdmissionAPI:Url`.
Адрес API сотрудников из исходного проекта: `https://localhost:7150/`.
`localhost` означает компьютер, на котором работает AcademicDebtAPI.

Задайте реальные значения через **Manage User Secrets** проекта AcademicDebtAPI
или командами ниже. Не сохраняйте пароли и ключи в репозитории.

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=retakeflow;User=root;Password=YOUR_PASSWORD;" --project AcademicDebtAPI
dotnet user-secrets set "AdmissionAPI:Email" "YOUR_SERVICE_EMAIL" --project AcademicDebtAPI
dotnet user-secrets set "AdmissionAPI:Password" "YOUR_SERVICE_PASSWORD" --project AcademicDebtAPI
dotnet user-secrets set "ExternalApis:TeachersUrl" "https://localhost:7150/" --project AcademicDebtAPI
dotnet user-secrets set "ScheduleAPI:Url" "https://YOUR_SCHEDULE_API/" --project AcademicDebtAPI
dotnet user-secrets set "Jwt:Issuer" "YOUR_TOKEN_ISSUER" --project AcademicDebtAPI
dotnet user-secrets set "Jwt:Audience" "YOUR_TOKEN_AUDIENCE" --project AcademicDebtAPI
dotnet user-secrets set "Jwt:SigningKey" "YOUR_TOKEN_SIGNING_KEY" --project AcademicDebtAPI
```

Параметры `Jwt` должны совпадать с сервисом, выдающим пользовательские JWT
с симметричной подписью. Не придумывайте новый ключ: получите параметры у владельца
сервиса авторизации. При другой схеме подписи потребуется соответствующая настройка JwtBearer.
В Swagger нажмите **Authorize** и вставьте пользовательский JWT **без** префикса `Bearer`.
Роли читаются из `role`, идентификаторы из `student_id` / `teacher_id`.
Сервисный токен Admissions используется только для исходящих запросов и не заменяет JWT пользователя.
Существующий `/api/auth/login` проксирует вход в Admissions API; наличие нужных ролей
в его ответе необходимо проверить на реальном сервисе.

Для HTTPS localhost используйте доверенный сертификат разработки:

```sh
dotnet dev-certs https --trust
```

## Подключения из Up_Kazakov_Tsoi

- `AdmissionsTokenProvider`: `POST api/Auth/token`, кеширование токена до истечения,
  блокировка одновременных обновлений. Учётные данные берутся из User Secrets / конфигурации.
- `AdmissionsService`: `GET api/Students`, `GET api/Students/{id}/group`, Bearer-токен
  и заголовок `X-Tunnel-Skip-AntiPhishing-Page`. `IsStudent` преобразуется в локальный
  `Status`, `FullName` — в части ФИО (если отдельных полей нет, используется порядок Фамилия Имя Отчество).
- `GET /api/groups` возвращает группы, встречающиеся у студентов; пустых групп этот
  источник не предоставляет. При отсутствии GroupName запрашивается группа студента.
  `GET /api/students/{id}/group` также возвращает специальность, курс и год поступления.
- `TeachersService`: `GET api/Employees?employmentStatus=active` и `GET api/Employees/{id}`.
  Из списка выбираются должности с «преподаватель»; локальный Teacher.Id равен EmployeeId.
  Данные сотрудников преобразуются в существующий контракт Teacher.
- Проверки студентов и преподавателей в задолженностях, консультациях и записях на
  консультации используют те же сервисы.

API расписания в исходном репозитории не найден. Для проверки дисциплин и закреплений
преподавателей укажите `ScheduleAPI:Url` с маршрутами `api/Subjects` и `api/TeachingAssignments`.
Контроллеры Subjects и TeachingAssignments по-прежнему читают локальные таблицы.
Проверка HTTPS-сертификатов включена; отключение проверки из исходного проекта не перенесено.

Недоступность внешнего API возвращается как 503, неверный JSON — как 502.
Авторизация и доступ к реальным внешним сервисам требуют указанных локальных настроек.

## Проверка

```sh
dotnet build AcademicDebtAPI/AcademicDebtAPI.csproj
dotnet test AcademicDebtAPI.Tests/AcademicDebtAPI.Tests.csproj
```

Интеграционные тесты проверяют Swagger UI / JSON, описание Bearer-авторизации,
401/403, преобразование студентов и преподавателей, кеширование сервисного токена,
а также ответы при сбоях внешнего API. HTTP-ответы внешних сервисов подставляются тестами;
живые сервисы и база данных не требуются.
