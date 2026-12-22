# Пропозиції фільмів для кіноклубу

Реалізовано сценарій пропозицій фільмів у проєкті кінотеатру: учасник пропонує фільм, а менеджер або адміністратор приймає чи відхиляє пропозицію.

## API (`MovieSuggestionsController`)
- `POST /api/MovieSuggestions` (`User`) — подати пропозицію (назва від 2 до 100 символів після `Trim()`, статус автоматично `Pending`).
- `GET /api/MovieSuggestions/my` (`User`) — переглянути лише свої пропозиції.
- `GET /api/MovieSuggestions` (`Manager`, `Admin`) — переглянути всі пропозиції.
- `PUT /api/MovieSuggestions/{id}/status` (`Manager`, `Admin`) — змінити статус на `Approved` або `Rejected`. Рішення можна прийняти один раз (повторна спроба повертає `409 Conflict`).

## Фронтенд
Додано вкладку **Club Suggestions**:
- для `User` — форма подачі пропозиції та список власних пропозицій зі статусами;
- для `Manager` і `Admin` — список усіх пропозицій та кнопки `Approve` / `Reject`.

---

## Результати перевірок у Swagger

### 1. Запит без токена — `401 Unauthorized`
`https://localhost:7184/api/MovieSuggestions`

![401 Unauthorized](photos/pht1.png)

### 2. Звичайний користувач намагається змінити статус — `403 Forbidden`
`PUT https://localhost:7184/api/MovieSuggestions/2/status`

![403 Forbidden](photos/pht2.png)

### 3. Менеджер успішно приймає пропозицію — `200 OK`
`PUT https://localhost:7184/api/MovieSuggestions/3/status` (`"title": "Hello world"`, `"status": "Approved"`, `"createdByUserName": "clubuser1"`, `"reviewedByUserName": "Manager"`)

![200 OK](photos/pht3.png)

### 4. Невалідна / порожня назва — `400 Bad Request`
`POST https://localhost:7184/api/MovieSuggestions` (`"Title must be between 2 and 100 characters after trimming."`)

![400 Bad Request](photos/pht4.png)

---
## Як запустити

### Бекенд (`back`)
```powershell
cd back
dotnet ef database update --project Dll --startup-project less10
dotnet run --project less10
```
Swagger: `https://localhost:7184/swagger`

### Фронтенд (`front`)
```powershell
cd front
npm install
npm run dev
```