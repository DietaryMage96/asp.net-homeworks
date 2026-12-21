## Скриншоти перевірки (БД + Swagger)

| Перевірка | Скриншот |
|---|---|
| Структура БД: таблиці Identity (`AspNet*`) разом із `Movies` та `MovieComments` | ![DB Structure](screenshots/pht1.png) |
| Вміст `AspNetUsers`: паролі збережені у `PasswordHash` (хеш) | ![AspNetUsers](screenshots/pht2.png) |
| `POST /api/User/register` — успішна реєстрація (`201`), публічний DTO | ![Register 201](screenshots/pht3.png) |
| `POST /api/User/register` — повторний логін (`409 Conflict`) | ![Register 409](screenshots/pht4.png) |
| `POST /api/User/register` — некоректний `DisplayName` (`400`) | ![Register 400 Name](screenshots/pht5.png) |
| `POST /api/User/register` — розбіжність паролів (`400`) | ![Register 400 Pass](screenshots/pht6.png) |
| `GET /api/User/{id}` — наявний профіль без `email` (`200`) | ![Profile 200](screenshots/pht7.png) |
| `GET /api/User/{id}` — неіснуючий профіль (`404`) | ![Profile 404](screenshots/pht8.png) |
| `PUT /api/User/change-password` — неправильний поточний пароль (`400`) | ![ChangePass 400 Current](screenshots/pht9.png) |
| `PUT /api/User/change-password` — різні нові паролі (`400`) | ![ChangePass 400 Match](screenshots/pht10.png) |
| `PUT /api/User/change-password` — успішна зміна (`200`) | ![ChangePass 200](screenshots/pht11.png) |
| `POST /api/User/login` — вхід із новим паролем (`200`) | ![Login 200](screenshots/pht12.png) |
| `POST /api/User/login` — відмова зі старим паролем (`401`) | ![Login 401](screenshots/pht13.png) |

