---

## Підсумкова таблиця методів контролера (`GamesController`)

| HTTP-метод | Адреса | Можливі коди відповіді | Умови повернення |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Games` | `200` | Завжди повертає поточний список усіх ігор (навіть якщо список порожній). |
| `GET` | `/api/Games/{id}` | `200`, `404` | `200` — гру з указаним цілочисельним `id` знайдено;<br>`404` — гру з таким `id` не знайдено. |
| `GET` | `/api/Games/{title}` | `200`, `404` | `200` — гру з указаною назвою знайдено (пошук без урахування регістру);<br>`404` — гру з такою назвою не знайдено. |
| `GET` | `/api/Games/priority/{priority}` | `200`, `404` | `200` — знайдено першу гру з указаним пріоритетом;<br>`404` — ігор із таким пріоритетом у списку немає. |
| `GET` | `/api/Games/count` | `200`, `404` | `200` — у списку є хоча б одна гра (повертає загальну кількість);<br>`404` — список ігор порожній. |
| `GET` | `/api/Games/{id}/title` | `200`, `404` | `200` — гру з `id >= 1` знайдено (повертає її назву);<br>`404` — список порожній або гру з таким `id` не знайдено. |
| `GET` | `/api/Games/{id}/isCompleted` | `200`, `404` | `200` — гру з `id >= 1` знайдено (повертає `true`/`false` статусу проходження);<br>`404` — список порожній або гру з таким `id` не знайдено. |
| `GET` | `/api/Games/top` | `200`, `404` | `200` — список не порожній (повертає гру з найвищим пріоритетом — найменшим значенням `Priority`, а при рівності — з меншим `Id`);<br>`404` — список порожній (`"List is empty"`). |
| `POST` | `/api/Games` | `201` | Успішно створено нову гру, додано до списку та повернуто оновлений список ігор. |
| `POST` | `/api/Games/{id}/complete` | `204`, `404`, `409` | `204` — гру успішно позначено пройденою (`IsComplited = true`, тіло відповіді відсутнє);<br>`404` — гру з таким `id` не знайдено;<br>`409` — гра вже була позначена пройденою раніше. |
| `PUT` | `/api/Games/{id}` | `200`, `404`, `409` | `200` — назву гри успішно оновлено (збіг із власною старою назвою цієї ж гри дозволений);<br>`404` — гру з таким `id` не знайдено;<br>`409` — інша гра у списку вже має таку назву. |
| `DELETE` | `/api/Games/{id}` | `200`, `404`, `409` | `200` — гру успішно видалено (`"Success"`);<br>`404` — гру з таким `id` не знайдено;<br>`409` — видалення заборонено, оскільки гра має `Priority == 5` і ще не пройдена (`IsComplited == false`). |
| `DELETE` | `/api/Games/completed` | `200` | Видаляє всі пройдені ігри (`IsComplited == true`) та повертає рядок із кількістю видалених записів. |

---

## Скріншоти перевірок у Swagger

### 1. `GET /api/Games`
* **200 OK**
  ![GET /api/Games - 200](screenshots/01_get_all_200.png)

### 2. `GET /api/Games/{id}`
* **200 OK**
  ![GET /api/Games/{id} - 200](screenshots/02_get_by_id_200.png)
* **404 Not Found**
  ![GET /api/Games/{id} - 404](screenshots/03_get_by_id_404.png)

### 3. `GET /api/Games/{title}`
* **200 OK**
  ![GET /api/Games/{title} - 200](screenshots/04_get_by_title_200.png)
* **404 Not Found**
  ![GET /api/Games/{title} - 404](screenshots/05_get_by_title_404.png)

### 4. `GET /api/Games/priority/{priority}`
* **200 OK**
  ![GET /api/Games/priority/{priority} - 200](screenshots/06_get_by_priority_200.png)
* **404 Not Found**
  ![GET /api/Games/priority/{priority} - 404](screenshots/07_get_by_priority_404.png)

### 5. `GET /api/Games/count`
* **200 OK**
  ![GET /api/Games/count - 200](screenshots/08_get_count_200.png)
* **404 Not Found**
  ![GET /api/Games/count - 404](screenshots/25_get_count_404.png)

### 6. `GET /api/Games/{id}/title`
* **200 OK**
  ![GET /api/Games/{id}/title - 200](screenshots/09_get_id_title_200.png)
* **404 Not Found**
  ![GET /api/Games/{id}/title - 404](screenshots/10_get_id_title_404.png)

### 7. `GET /api/Games/{id}/isCompleted`
* **200 OK**
  ![GET /api/Games/{id}/isCompleted - 200](screenshots/11_get_id_iscompleted_200.png)
* **404 Not Found**
  ![GET /api/Games/{id}/isCompleted - 404](screenshots/12_get_id_iscompleted_404.png)

### 8. `GET /api/Games/top`
* **200 OK**
  ![GET /api/Games/top - 200](screenshots/13_get_top_200.png)
* **404 Not Found**
  ![GET /api/Games/top - 404](screenshots/26_get_top_404.png)

### 9. `POST /api/Games`
* **201 Created**
  ![POST /api/Games - 201](screenshots/14_post_create_201.png)

### 10. `POST /api/Games/{id}/complete`
* **204 No Content**
  ![POST /api/Games/{id}/complete - 204](screenshots/18_post_complete_204.png)
* **404 Not Found**
  ![POST /api/Games/{id}/complete - 404](screenshots/19_post_complete_404.png)
* **409 Conflict**
  ![POST /api/Games/{id}/complete - 409](screenshots/20_post_complete_409.png)

### 11. `PUT /api/Games/{id}`
* **200 OK**
  ![PUT /api/Games/{id} - 200](screenshots/15_put_update_200.png)
* **404 Not Found**
  ![PUT /api/Games/{id} - 404](screenshots/16_put_update_404.png)
* **409 Conflict**
  ![PUT /api/Games/{id} - 409](screenshots/17_put_update_409.png)

### 12. `DELETE /api/Games/{id}`
* **200 OK**
  ![DELETE /api/Games/{id} - 200](screenshots/23_delete_by_id_200.png)
* **404 Not Found**
  ![DELETE /api/Games/{id} - 404](screenshots/22_delete_by_id_404.png)
* **409 Conflict**
  ![DELETE /api/Games/{id} - 409](screenshots/21_delete_by_id_409.png)

### 13. `DELETE /api/Games/completed`
* **200 OK**
  ![DELETE /api/Games/completed - 200](screenshots/24_delete_completed_200.png)