# Інтеграція із зовнішнім API (імпорт фільмів з TMDB)

Реалізовано пошук та імпорт фільмів із **TMDB API** через `IHttpClientFactory`:
- `GET /api/Tmdb/search?query=...` (`Admin`) — пошук фільмів за назвою (`tmdbId`, `title`, `year`, `description`, `posterUrl`).
- `POST /api/Tmdb/import/{tmdbId}` (`Admin`) — збереження фільму в БД разом із `TmdbId` (унікальний фільтрований індекс у SQL Server). Повторний імпорт повертає наявний запис (`alreadyImported: true`, `200 OK`) без створення дубліката.
- При помилці, таймауті або недоступності зовнішнього API повертається зрозуміле повідомлення (`502 Bad Gateway`), а причина логується в **Serilog**.

---

## Результати перевірок у Swagger

### 1. Пошук фільму за назвою — `200 OK`
`GET https://localhost:7184/api/Tmdb/search?query=Minecraft`
(знайдено *A Minecraft Movie*, `tmdbId: 950387`, `year: 2025`, опис і URL постера)

![Пошук у TMDB](photos/pht1.png)

### 2. Перший імпорт фільму — `201 Created`
`POST https://localhost:7184/api/Tmdb/import/950387`
(`alreadyImported: false`, створено запис у БД з `id: 13`, `tmdbId: 950387`)

![Перший імпорт](photos/pht2.png)

### 3. Повторний імпорт без дубліката — `200 OK`
`POST https://localhost:7184/api/Tmdb/import/950387`
(`alreadyImported: true`, `"Movie already imported."`, повернувся той самий `id: 13`)

![Повторний імпорт](photos/pht3.png)

---

## Як запустити

### Бекенд (`back`)
```powershell
cd back
dotnet user-secrets set "TMDB:ApiKey" "YOUR_TMDB_API_KEY" --project less10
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
