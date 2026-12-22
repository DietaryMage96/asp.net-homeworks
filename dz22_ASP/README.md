# Логування пошуку сеансу в ASP.NET Core

У методі `MovieSessionRepository.GetByIdAsync(int id)` додано `ILogger<MovieSessionRepository>` і вимірювання часу запиту до бази через `Stopwatch`:
- для **знайденого** сеансу використовується рівень **`Debug`**;
- для **відсутнього** сеансу використовується рівень **`Information`**;
- у шаблон повідомлення окремими параметрами передаються `Operation`, `SessionId`, `Result`, `ElapsedMs` (без паролів, токенів і рядка підключення).

У `appsettings.Development.json` налаштовано категорію `Dll.Repository.MovieSessionRepository` (і в `Logging:LogLevel`, і в `Serilog:MinimumLevel:Override`, оскільки проєкт використовує Serilog).

---

## Перевірка через API

Виконано два запити:
- `GET /api/MovieSession/1` — наявний ID сеансу (`200 OK`);
- `GET /api/MovieSession/999` — відсутній ID сеансу (`404 Not Found`).

### 1. Рівень `Debug` (видно обидва записи)
![Рівень Debug](photo/pht1.png)

### 2. Рівень `Information` (`[DBG]` зник, `[INF]` залишився)
![Рівень Information](photo/pht2.png)

- **Який запис зник:** `[22:58:21 DBG] Operation GetByIdAsync for SessionId 1: Found in 2.21 ms` (рівень `Debug` відфільтровано на рівні `Information`).
- **Який запис залишився:** `[23:00:37 INF] Operation GetByIdAsync for SessionId 999: NotFound in 1.49 ms` (рівень `Information` продовжує відображатися).

---

## Відповідь службі підтримки

Ми перевірили пошук сеансу через `MovieSessionRepository.GetByIdAsync`:
- Для відсутнього сеансу з **ID `999`** репозиторій повернув **`null` (`NotFound`)** — запису з таким ID у базі даних немає, тому сторінка не змогла його показати. Пошук тривав **11.62 ms** (при першій перевірці) та **1.49 ms** (при повторній перевірці).
  - Рядок журналу (рівень `Debug`):
    `[22:59:09 INF] Operation GetByIdAsync for SessionId 999: NotFound in 11.62 ms`
  - Рядок журналу (рівень `Information`):
    `[23:00:37 INF] Operation GetByIdAsync for SessionId 999: NotFound in 1.49 ms`
- Для контрольної перевірки наявного сеансу з **ID `1`** репозиторій успішно знайшов і повернув запис (`Found`) за **2.21 ms**.
  - Рядок журналу:
    `[22:58:21 DBG] Operation GetByIdAsync for SessionId 1: Found in 2.21 ms`

---

## Як запустити

### Бекенд (`back`)
```powershell
cd back
dotnet ef database update --project Dll --startup-project less10
dotnet run --project less10
```
Swagger: `https://localhost:7184/swagger`
