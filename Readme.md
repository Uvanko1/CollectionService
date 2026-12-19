# CollectionService

Сервис пользовательских коллекций и взаимодействия пользователей с объектами каталога (статусы и оценки).

## Содержание

- [Назначение](#назначение)
- [Авторизация](#авторизация)
- [Публичные эндпоинты](#публичные-эндпоинты)
- [Внутренние эндпоинты](#внутренние-эндпоинты)
- [Взаимодействие с другими сервисами](#взаимодействие-с-другими-сервисами)
- [Особенности реализации](#особенности-реализации)
- [Обработка ошибок](#обработка-ошибок)

## Назначение

Основные функции:

- создание коллекций;
- получение коллекций пользователя;
- просмотр содержимого коллекции;
- добавление и удаление объектов;
- изменение и удаление коллекций;
- установка и удаление пользовательских статусов;
- установка и удаление оценок;
- формирование сводных рейтингов объектов.

## Авторизация

### Пользовательская

Для операций изменения данных требуется Bearer access token:

```
Authorization: Bearer <user_access_token>
```

Токен проверяется через UserService (introspection). В ответе должен быть активный пользователь с `UserId`.

### Проверка доступа к коллекциям

При получении списка коллекций и просмотре отдельной коллекции UserService проверяет права доступа. В проверку передаются:

- `accessToken`;
- `ownerId`;
- `section`;
- `visibility`.

Доступность коллекции зависит не только от авторизации пользователя, но и от настроек видимости, дружбы и блокировок.

### Внутренняя

Для внутренних запросов используется `ServiceToken`:

```
Authorization: Bearer <service_token>
```

## Публичные эндпоинты

### 1. Создать коллекцию

```
POST /collections
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

Тело запроса — `CreateCollectionDto`:

```json
{
  "name": "Избранное",
  "description": "Мои любимые объекты",
  "visibility": "private"
}
```

| Поле          | Тип         | Обязательное | Ограничения            |
| ------------- | ----------- | ------------ | ---------------------- |
| `name`        | string      | Да           | От 1 до 100 символов   |
| `description` | string/null | Нет          | До 1000 символов       |
| `visibility`  | enum        | Нет          | По умолчанию `Private` |

`visibility` принимает значения enum `VisibleType`. Точное строковое представление зависит от настройки сериализации enum в приложении. Перед сохранением `name` и `description` проходят `Trim()`.

**Ответ:** `201 Created`

Контроллер возвращает модель `Collection` напрямую: ID, название, описание, владельца, дату создания и видимость (точный состав зависит от модели).

**Возможные ошибки:**

| HTTP | Причина                                   |
| ---- | ----------------------------------------- |
| 400  | Ошибка валидации                          |
| 401  | Пользовательский токен не прошёл проверку |

### 2. Получить список коллекций пользователя

```
GET /users/{id}/collections
Authorization: Bearer <user_access_token>
```

`id` — GUID владельца коллекций. Токен передаётся в UserService для проверки прав доступа.

**Ответ:** `200 OK` — массив `CollectionPreviewDto`:

```json
[
  { "id": 12, "name": "Избранное" },
  { "id": 13, "name": "Посмотреть позже" }
]
```

Возвращаются только те коллекции, доступ к которым разрешён UserService. Проверка выполняется группами по 100 коллекций.

### 3. Получить коллекцию по ID

```
GET /collections/{id}
Authorization: Bearer <user_access_token>
```

`id` — ID коллекции. Токен может отсутствовать, но окончательное решение о доступе принимает UserService.

**Ответ:** `200 OK` — `CollectionDto`:

```json
{
  "id": 12,
  "name": "Избранное",
  "items": [
    {
      "id": 42,
      "title": "Интерстеллар",
      "categoryId": 1,
      "imageUrl": "https://storage.example/image",
      "capabilities": {
        "supportsStatus": true,
        "allowedStatuses": ["planned", "watching", "completed"]
      },
      "ratingSummary": {
        "average": 8.5,
        "count": 120
      }
    }
  ]
}
```

Поля:

- `id` — ID коллекции;
- `name` — название;
- `items` — объекты каталога в коллекции (`id`, `title`, `categoryId`, `imageUrl`, `capabilities`, `ratingSummary`).

Если коллекция пуста, `items` — пустой массив.

Объекты разрешаются через CatalogService, а рейтинги берутся из базы CollectionService.

### 4. Добавить объект в коллекцию

```
POST /collections/{id}/items
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

`id` — ID коллекции. Тело запроса — `CreateCollectionItemDto`:

```json
{
  "objectId": 42
}
```

**Ответ:** `201 Created` — `CollectionItemDto`:

```json
{
  "id": 75,
  "objectId": 42,
  "object": {
    "id": 42,
    "title": "Интерстеллар",
    "categoryId": 1,
    "imageUrl": "https://storage.example/image",
    "capabilities": {
      "supportsStatus": true,
      "allowedStatuses": ["planned", "watching", "completed"]
    },
    "ratingSummary": {
      "average": null,
      "count": 0
    }
  },
  "objectStatus": "available"
}
```

Перед добавлением проверяется:

1. Существование коллекции.
2. Принадлежность коллекции текущему пользователю.
3. Отсутствие такого объекта в коллекции.
4. Существование объекта в CatalogService.

**Возможные бизнес-ошибки:** коллекция не найдена; пользователь не является владельцем; объект уже добавлен; объект не найден в каталоге. HTTP-коды определяются глобальным обработчиком исключений (см. [Обработка ошибок](#обработка-ошибок)).

### 5. Изменить коллекцию

```
PUT /collections/{id}?name=Новое%20название&description=Новое%20описание&visibility=public
Authorization: Bearer <user_access_token>
```

Параметры передаются через query string:

| Параметр      | Тип         | Обязательный | Описание        |
| ------------- | ----------- | ------------ | --------------- |
| `name`        | string      | Нет          | Новое название  |
| `description` | string      | Нет          | Новое описание  |
| `visibility`  | VisibleType | Нет          | Новая видимость |

Контроллер формирует `UpdateCollectionDto`:

```json
{
  "name": "Новое название",
  "description": "Новое описание",
  "visibility": "public"
}
```

Каждое поле необязательно: если поле не передано, существующее значение сохраняется. Изменять коллекцию может только её владелец.

**Ответ:** `200 OK`

```json
{
  "id": 12,
  "name": "Новое название",
  "items": []
}
```

> После обновления сервис возвращает коллекцию с пустым `items` — элементы заново не загружаются.

### 6. Удалить коллекцию

```
DELETE /collections/{id}
Authorization: Bearer <user_access_token>
```

Удалять коллекцию может только её владелец.

**Ответ:** `204 No Content`

После удаления сервис проверяет объекты, которые находились в коллекции. Если объект больше не встречается ни в одной коллекции пользователя, его пользовательский статус удаляется.

### 7. Удалить объект из коллекции

```
DELETE /collections/{id}/items/{item_id}
Authorization: Bearer <user_access_token>
```

- `id` — ID коллекции;
- `item_id` — ID элемента коллекции (**не** ID объекта каталога).

Удалять элемент может только владелец коллекции.

**Ответ:** `204 No Content`

Если объект больше не присутствует в других коллекциях пользователя, его статус удаляется.

### 8. Получить взаимодействие пользователя с объектом

```
GET /users/me/objects/{object_id}
Authorization: Bearer <user_access_token>
```

`object_id` — ID объекта каталога. Авторизация обязательна.

**Ответ:** `200 OK` — `UserObjectInteractionDto`:

```json
{
  "objectId": 42,
  "status": "completed",
  "rating": 9
}
```

Если статус или оценка не заданы, соответствующее поле равно `null`.

### 9. Установить статус объекта

```
PUT /users/me/objects/{object_id}/status
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

Тело запроса — `UpdateObjectStatusDto`:

```json
{
  "status": "completed"
}
```

Перед сохранением проверяется:

1. Объект находится хотя бы в одной коллекции пользователя.
2. Объект существует в CatalogService.
3. Категория поддерживает статусы.
4. Переданный статус присутствует в `allowedStatuses` (сравнение без учёта регистра).

**Ответ:** `200 OK` — актуальный `UserObjectInteractionDto`:

```json
{
  "objectId": 42,
  "status": "completed",
  "rating": 9
}
```

### 10. Удалить статус объекта

```
DELETE /users/me/objects/{object_id}/status
Authorization: Bearer <user_access_token>
```

Объект должен находиться хотя бы в одной коллекции пользователя.

**Ответ:** `204 No Content`

Удаляется только статус; оценка остаётся без изменений.

### 11. Установить оценку объекта

```
PUT /users/me/objects/{object_id}/rating
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

Тело запроса — `UpdateObjectRatingDto`:

```json
{
  "rating": 9
}
```

Оценка должна быть в диапазоне от 0 до 10 включительно. Существование объекта проверяется через CatalogService.

**Ответ:** `200 OK` — актуальный `UserObjectInteractionDto`:

```json
{
  "objectId": 42,
  "status": "completed",
  "rating": 9
}
```

### 12. Удалить оценку объекта

```
DELETE /users/me/objects/{object_id}/rating
Authorization: Bearer <user_access_token>
```

**Ответ:** `204 No Content`

В текущей реализации метод отдельно не проверяет наличие объекта в коллекциях пользователя.

## Внутренние эндпоинты

### 1. Получить сводки рейтингов объектов

```
POST /internal/objects/rating-summaries
Authorization: Bearer <ServiceToken>
Content-Type: application/json
```

Используется CatalogService для получения агрегированных оценок.

Тело запроса — `GetRatingSummariesRequestDto`:

```json
{
  "objectIds": [42, 43, 44]
}
```

**Ответ:** `200 OK`

```json
{
  "items": [
    {
      "objectId": 42,
      "ratingSummary": { "average": 8.5, "count": 120 }
    },
    {
      "objectId": 43,
      "ratingSummary": { "average": null, "count": 0 }
    },
    {
      "objectId": 44,
      "ratingSummary": { "average": 7.2, "count": 5 }
    }
  ]
}
```

Поля:

- `items` — список сводок;
- `objectId` — ID объекта;
- `ratingSummary.average` — средняя оценка;
- `ratingSummary.count` — количество оценок.

Дубликаты в `objectIds` удаляются; для каждого уникального ID возвращается результат. Если оценок нет, `average = null`, `count = 0`.

Если внутренний Bearer-токен отсутствует или некорректен, возвращается `401 Unauthorized`.
