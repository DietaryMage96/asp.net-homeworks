# Особистий кабінет користувача та панель адміністратора

Продовження проєкту кінотеатру на ASP.NET Core Web API (Identity + JWT + AutoMapper + FluentValidation).

## Особистий профіль (`ProfileController`)
- `GET /api/Profile/GetUser` — дані поточного користувача (з JWT `sub`) разом із його ролями.
- `PUT /api/Profile/UpdateProfile` — редагування профілю (`displayName`, `city`, `favoriteGenre`, `phoneNumber`).
- `PUT /api/Profile/ChangePassword` — зміна пароля з перевіркою поточного пароля та підтвердженням нового.

## Панель адміністратора (`AdminController`, лише роль `Admin`)
- `GET /api/Admin/users` — список усіх користувачів без службових полів Identity і хешів паролів.
- `GET /api/Admin/users/search?query=...` — пошук за логіном, email або `DisplayName`.
- `GET /api/Admin/users/{id}` — інформація про користувача за ID.
- `POST /api/Admin/users/{id}/roles` — призначити роль.
- `DELETE /api/Admin/users/{id}/roles/{roleName}` — видалити роль.
- `PUT /api/Admin/users/{id}/lock?days=7` — заблокувати акаунт.
- `PUT /api/Admin/users/{id}/unlock` — розблокувати акаунт.

## Фронтенд
- На сторінці **My Profile** додано відображення ролей та форму **Edit Profile** (поруч із **Change Password**).
- Для ролі `Admin` додано вкладку **Admin Panel**: список і пошук користувачів, картка користувача, призначення/видалення ролей, блокування та розблокування.

## Результати перевірок у Swagger
- `GET /api/Profile/GetUser` (`User`) — `200 OK`, повертає профіль із `roles`.
- `PUT /api/Profile/UpdateProfile` (`User`) — `200 OK`.
- `PUT /api/Profile/ChangePassword` (не збігається підтвердження) — `400 Bad Request`.
- `PUT /api/Profile/ChangePassword` (валідні дані) — `200 OK`.
- `GET /api/Admin/users` (`User`) — `403 Forbidden`.
- `GET /api/Admin/users`, `GET /api/Admin/users/search`, `GET /api/Admin/users/{id}` (`Admin`) — `200 OK`.
- `POST /api/Admin/users/{id}/roles` та `DELETE /api/Admin/users/{id}/roles/Manager` (`Admin`) — `200 OK`.
- `PUT /api/Admin/users/{id}/lock?days=7` (`Admin`) — `200 OK` (логін користувача повертає `401 Unauthorized`).
- `PUT /api/Admin/users/{id}/unlock` (`Admin`) — `200 OK` (логін знову повертає `200 OK`).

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
