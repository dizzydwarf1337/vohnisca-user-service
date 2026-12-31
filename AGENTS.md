# Agents — vohnisca-user-service

## Identity
Профили, друзья и заявки, чёрный список, личные сообщения, уведомления, настройки приватности, сетевой статус,
статистика сыгранного и расписание сессий. БД — EF Core + PostgreSQL. Вход — JSON-RPC от gateway и хаб `/hubs/user` (SignalR, через gateway);
с другими сервисами — события RabbitMQ; у campaign-service ещё спрашиваем кампании пользователя его токеном.

## Stack
- C# **.NET 10** (не 9 — не переноси API вслепую из gateway/mail).
- Четыре слоя: **Domain / Application / Persistence / API**.
- JSON-RPC сервер — **EdjCase.JsonRpc.Router**; **EF Core + PostgreSQL**; MassTransit consumer; JWT (JwtBearer); Serilog.

## Read order
1. В мета-репо: `.claude/rules/dotnet-preflight.md`.
2. Этот файл.
3. `Persistence/Database/VohniscaDbContext.cs` — перед правками схемы/сущностей.

## Verification
- Сборка: `dotnet build vohnisca-user-service/vohnisca-user-service.sln`
- Тесты: `dotnet test vohnisca-user-service/vohnisca-user-service.sln` (точечно `--filter <TestName>`). `Tests` — без
  внешних сервисов; `Tests.Integration` поднимает PostgreSQL сам (Testcontainers) или берёт готовый из
  `VOHNISCA_TEST_POSTGRES` и делает в нём свою временную базу. CI — `.github/workflows/ci.yml`.

## Эталон
- Команда: `vohnisca-user-service/Application/Commands/User/Users/UpdateUserData/`.
- Контроллер: `vohnisca-user-service/api/Controllers/User/UserController.cs`.
- DbContext: `vohnisca-user-service/Persistence/Database/VohniscaDbContext.cs`.

## Локальные конвенции
- **Миграции EF Core:** `dotnet ef migrations add <Name> --project Persistence --startup-project api`,
  применение `dotnet ef database update --project Persistence --startup-project api`. При старте
  контейнера миграции прогоняются автоматически (`db.Database.Migrate()`).
- Request-иерархия `PublicRequest`/`UserRequest`/`AdminRequest` от `AuthorizedRequest`; behaviors:
  Validation → UserAuthorization/AdminAuthorization → Exception.
- Методы: профиль (`GetMe`, `GetUser`, `GetUserStats`, `SearchUsers`, `GetPeople`, `UpdateUserData`,
  `DeleteProfilePicture`), оценка человека (`RateUser`), настройки
  (`GetSettings`, `UpdateSettings`), чёрный список (`BlockUser`, `UnblockUser`, `GetBlockedUsers`), заявки (`Send/Accept/Reject/
  Cancel/DeleteFriendRequest`, `ReceivedFriendRequests`, `SentFriendRequests`), друзья (`GetFriends`, `DeleteFriend`), уведомления
  (`GetNotifications`, `MarkNotificationAsRead`, `MarkAllNotificationsAsRead`; по видам новостей кампании - `GetNotificationSettings`,
  `SetNotificationSettings`, без входа - `UnsubscribeFromMail`), сообщения (`GetChats`, `OpenChat`, `GetMessages`,
  `SendMessage`, `ReadChat`, `DeleteMessage`).
- **Расписание** (`Domain/Models/Schedule`, `Application/Core/Schedule`, методы — `ScheduleController`):
  - `Party` — копия состава кампании. Её приносит `campaign-member-changed` (новая версия заменяет старую целиком); название,
    старые и удалённые кампании `CampaignBook` раз в 5 минут сверяет с campaign-service (`RpcServices__CampaignService`; пусто или
    сервис молчит — живём на событиях). Мастер может всё, со-мастер — по своим правам
    `schedule.plan`, `schedule.cancel`, `schedule.polls`, `schedule.remind` (`ScheduleRights`, раздаёт создатель кампании); отвечают
    и предлагают время все.
  - Повторяющаяся сессия (`SessionSeries`) пишет свои даты обычными `PlannedSession` на 90 дней вперёд, по местному времени мастера.
    Флаг `Following` — «эта и следующие». При переносе ответы сбрасываются, при правке места и текста — нет.
  - Люди узнают обо всём через `Herald`: `Say` кладёт уведомление и письмо (`schedule-letter`, читает mail-service) в то, что
    сохраняется, `Save`/`Tell` дёргает хаб. Новый вид — `NotificationKind` в конец списка и фраза на фронте.
  - **Задачи** — таблица `Jobs`: `Agenda.Plan` пересобирает их после каждого изменения сессии, серии или голосования, `JobRunner`
    (раз в 20 с) берёт просроченные через `FOR UPDATE SKIP LOCKED` и сохраняет результат одной транзакцией с отметкой о выполнении,
    поэтому экземпляров может быть несколько. Ошибка — повтор через 1, 2, 4… минуты, до 8 раз. Новая задача — `JobKind` и `IJobHandler`.
  - Время в обработчиках — из `TimeProvider`, не `DateTime.UtcNow`: тесты двигают часы.
- **Уведомления** — одна таблица и один список. Свои пишут обработчики (`Notices`, `Herald`): вид - `NotificationKind`, подстановки - `Args`.
  **Новости кампаний** приходят событием `notification.requested` (`NotificationRequestedConsumer`): `Kind = Campaign`, фраза - по `Code`,
  подстановки - `EventArgs` (JSON отправителя как есть). Новый код - в `Domain/Models/Notifications/NotificationKinds.cs`.
  - Приём, склейка, настройки по видам и письма - только через `INotificationInbox` (`Persistence/Notifications/NotificationInbox.cs`):
    одним запросом или под замком `Locked` на строке пользователя. Повтор отсекает таблица `NotificationEvents`.
  - Склеенная новость - та же строка с `Count` > 1, хаб шлёт её с тем же `Id`. `OnSite = false` - вид выключен на сайте, строка ждёт
    только письма: любое чтение для человека (`GetNotifications`, `GetMe`, отметки о прочтении) обязано отбирать `OnSite`.
  - Новости кампаний и `NotificationEvents` хранятся 90 дней, остальные уведомления - бессрочно.
  - **Письма** о них собирает `NotificationWorker` и отдаёт почтовому сервису по JSON-RPC (`RpcServices:MailService`), язык -
    `UserSettings.Locale`. Включает `NOTIFICATION_MAIL_ENABLED=true`, без неё они не копятся и не уходят. Письмо помечается отправленным
    до отправки: сбой теряет его, но не повторяет. Письма расписания идут отдельно (`schedule-letter`).
- **В журналы не попадают почта и id людей из запросов:** значения параметров EF выключены, `EnableSensitiveDataLogging` не возвращать.
- Данные — `IUserData` (EF без репозиториев). Кто кого видит и кому кто: `Application/Core/Users/Relations.cs`; в сети ли и
  за каким столом: `Presence.cs` там же. Скрытое настройками решается здесь, а не на фронте: спрятанного в ответе нет.
- **Оценки людей** (`UserVotes`, `Application/Core/Users/Ratings.cs`): мастера оценивают те, кто играл в его сессии, игрока - мастера,
  которые её вели; это решает `PlayedSessions` (`MayRate`). Голос один на роль (+1/-1), 0 его снимает. `ratings` в `GetUser` и `GetMe`:
  у закрытого профиля роль - `null`, если смотрящий не может её оценить. Оценить может тот, кто видит профиль: кого заблокировали - нет,
  кто заблокировал - да. `GetPeople` (до 200 id) - имена и картинки для списков gateway, удалённых в ответе нет.
- **Хаб** (`api/Realtime`): `Notified`, `MessageReceived`, `MessageDeleted`, `ChatRead`, `FriendsChanged`, `ScheduleChanged`. Подключения хранятся в
  памяти процесса: второй экземпляр сервиса потребует общего backplane.
- **События**: слушаем `user-created`, `user-email-changed`, `user-deleted` (auth), `session-played`, `table-live` (session),
  `campaign-member-changed`, `notification.requested` (campaign). Шлём `friend-added`, `friend-removed`, `user-profile-data-changed`
  (мастерская, character), `schedule-letter` (почта): у записи события обязательны и `EntityName`, и `MessageUrn`, те же, что у
  получателя, - чужое имя типа MassTransit пропускает молча (`EventContractTests`).
  При старте с пустой историей спрашиваем её у session service (`session-results-requested`). Публикация идёт через outbox
  MassTransit: в обработчике публиковать **до** `SaveChangesAsync`, иначе событие не уйдёт.
- Удалённый пользователь остаётся строкой `deleted-…` без личных данных: его сообщения у собеседников не пропадают.
- **Отказ как данные**: рядом с английским текстом ответ несёт `ErrorCode`, `Args` и `FieldErrors` (`RpcResponse`). Отказы
  собраны в `Domain/Common/Refusal.cs`; `Message`, `DomainError` и `Invalid` - копии файлов мастерской, правятся там же.
  Новый код вносится в `Tests/errors-user.json`, его сверяет `RefusalTests`; `Error.New(text)` доходит до человека как
  `common.unexpected`.
- Картинки профиля — через `IBlobStorage` (blob-хранилище), не в БД.
- Строка подключения к PostgreSQL — из env docker-compose (`ConnectionStrings__DefaultConnection`), не хардкодь.

## Коммит-граница
Репозиторий `dizzydwarf1337/vohnisca-user-service`, дефолтная ветка `main`. Коммиты — сюда.
Ветка текущей работы: `core/implement-user-service-workspace`.
