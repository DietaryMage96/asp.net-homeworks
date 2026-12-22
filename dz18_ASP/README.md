# Кіноафіша: асинхронні сеанси (ASP.NET Core + React)

Продовження проєкту кінотеатру: додано розклад сеансів (`MovieSession`), асинхронний API з фільтрами та окремий React-фронтенд.

## Структура проєкту

```text
dz18_ASP/
├── backend/    # ASP.NET Core Web API (Domain, Dll, Bll, less10)
├── frontend/   # React-інтерфейс
└── video/      # Відео демонстрації роботи
```

## Що реалізовано

- **БД і модель:** `MovieSession` (`Id`, `MovieId`, `StartsAt`, `HallName`, `Price`, `AvailableSeats`), зв’язок `1:N` із `Movie` через Fluent API, міграція `AddMovieSessions`.
- **Асинхронність:** увесь ланцюжок Controller → Service → Repository працює через `async/await` і `Task<T>` (без `.Result`, `.Wait()`, `async void`). `SaveChangesAsync()` винесено окремо в репозиторій і викликається із сервісу.
- **Контракти та валідація:** окремі DTO для створення, редагування й відповіді (з `MovieTitle`). Перевіряється існування фільму (`404`), непорожній зал, `Price >= 0`, `AvailableSeats >= 0` та майбутній час (`400`). Видалення фільму з наявними сеансами блокується (`409 Conflict`).
- **Часова зона:** `Europe/Kyiv` (`DateTime.Now`, формат дат `YYYY-MM-DDTHH:mm:ss` без `Z`), зазначена в інтерфейсі.
- **Фронтенд (React):** вкладка **Schedule (Sessions)** із сортуванням від найближчого, фільтрами за датою, макс. ціною й фільмом, блоком сеансів на сторінці фільму та CRUD-керуванням (вибір фільму зі списку API).

## Основні ендпоінти

- `GET /api/MovieSession` — майбутні сеанси (`date`, `maxPrice`, `movieId`, `includePast`)
- `GET /api/MovieSession/{id}` — окремий сеанс (`404`, якщо немає)
- `POST /api/MovieSession` — створити сеанс *(`Admin` / `Manager`)*
- `PUT /api/MovieSession/{id}` — редагувати сеанс *(`Admin` / `Manager`)*
- `DELETE /api/MovieSession/{id}` — видалити сеанс *(`Admin` / `Manager`)*
- `GET /api/Movie/{id}/sessions` — майбутні сеанси фільму
- `DELETE /api/Movie/{id}` — видалити фільм *(`Admin`; `409`, якщо є сеанси)*

*(Авторизація через JWT залишилася з попередньої частини проєкту; вхід — `POST /api/User/login`.)*

## Запуск

### Backend
```bash
cd backend
```
1. Додайте локальні секрети `ConnectionStrings:def` (SQL Server) і `JWT:key` (від 32 символів) через `dotnet user-secrets` у проєкті `less10`.
2. Застосуйте міграції (`Dll`):
   ```bash
   dotnet ef database update --project Dll --startup-project less10
   ```
   *(або `Update-Database` у Package Manager Console з Default project = `Dll`).*
3. Запустіть API:
   ```bash
   dotnet run --project less10 --launch-profile https
   ```
   Swagger: `https://localhost:7184/swagger`.

### Frontend
```bash
cd frontend
npm install
npm run dev
```
Запити йдуть на `https://localhost:7184/api`.