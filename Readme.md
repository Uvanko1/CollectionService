# CollectionService

Сервис пользовательских коллекций и взаимодействия пользователей с объектами каталога (статусы и оценки).

## Содержание

- [Назначение](#назначение)
- [Авторизация](#авторизация)
- [Формат ошибок](#формат-ошибок)
- [Публичные эндпоинты](#публичные-эндпоинты)
- [Внутренние эндпоинты](#внутренние-эндпоинты)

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

Для операций изменения данных и работы с `/users/me/...` требуется Bearer access token:

```
Authorization: Bearer <user_access_token>
```

Токен проверяется через `UserService` (introspection, ответ `UserServiceDto` с полями `active` и `user_id`). Если заголовок отсутствует, имеет неверный формат (схема отлична от `Bearer` или пустой параметр), токен неактивен либо в ответе отсутствует `user_id`, возвращается `401 Unauthorized` с кодом `UNAUTHORIZED`.

### Проверка доступа к коллекциям

При получении списка коллекций (`GET /users/{id}/collections`) и просмотре отдельной коллекции (`GET /collections/{id}`) Bearer-токен необязателен: если заголовок отсутствует или некорректен, в проверку доступа передаётся `access_token: null`.

Права доступа проверяет `UserService` (`IUserAccessClient.CheckUserAccessAsync`). В запрос `UserAccessCheckRequestDto` передаются:

- `access_token`;
- `checks` — массив объектов с полями `owner_id`, `section` (`profile` или `collection`) и `visibility` (для `collection` — значение `VisibleType` в нижнем регистре, для `profile` — пустая строка).

Ответ `UserAccessCheckResponseDto` содержит массив `items` с полями `owner_id`, `section`, `exists`, `allowed`, `is_friend`, `is_blocked`.

### Внутренняя

Для внутренних запросов используется `ServiceToken` из `InternalServiceOptions`:

```
Authorization: Bearer <service_token>
```

Проверка выполняется точным сравнением (`StringComparison.Ordinal`) после проверки схемы `Bearer` (без учёта регистра). При пустом, отсутствующем или неверном служебном токене возвращается `401 Unauthorized` с кодом `UNAUTHORIZED`.

## Формат ошибок

Ошибки контроллеров, автоматической валидации `[ApiController]` (через `InvalidModelStateResponseFactory`) и бизнес-логики (`ErrorResponseFactory` / `ApiException` / `ExceptionHandlingMiddleware`) возвращаются в едином формате `ErrorResponseDto`:

```json
{
  "error": {
    "code": "INVALID_LIMIT",
    "message": "Параметр limit должен быть от 1 до 100",
    "fields": {
      "limit": "Параметр limit должен быть от 1 до 100"
    }
  },
  "request_id": "0HN5..."
}
```

- `error.code` — машинно-читаемый код ошибки;
- `error.message` — текстовое описание ошибки;
- `error.fields` — словарь ошибок по конкретным полям (для ошибок, не привязанных к конкретному полю, равен `null`);
- `request_id` — идентификатор запроса (`HttpContext.TraceIdentifier`).

Пример ответа при ошибке валидации модели (`400 VALIDATION_ERROR`):

```json
{
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Ошибка валидации входных данных",
    "fields": {
      "Name": "Название должно содержать от 1 до 100 символов"
    }
  },
  "request_id": "0HN5..."
}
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

`visibility` принимает значения enum `VisibleType` (проверяется через `Enum.IsDefined`). Точное строковое представление зависит от настройки сериализации enum в приложении. Перед сохранением `name` и `description` проходят `Trim()`, выставляются `CreatedAt = DateTime.UtcNow` и `OwnerId`.

**Ответ:** `201 Created` (`Location` указывает на `GET /users/{ownerId}/collections`)

Контроллер возвращает модель `Collection` напрямую (ID, название, описание, владелец, дата создания, видимость — точный состав зависит от модели).

**Возможные ошибки:**

| HTTP | Код                | `error.fields` | Причина                                           |
| ---- | ------------------ | -------------- | ------------------------------------------------- |
| 400  | `VALIDATION_ERROR` | поля с ошибкой | Ошибка валидации `CreateCollectionDto` или JSON   |
| 401  | `UNAUTHORIZED`     | —              | Пользовательский токен не прошёл проверку         |

### 2. Получить список коллекций пользователя

```
GET /users/{id}/collections?limit={limit}&cursor={cursor}
Authorization: Bearer <user_access_token>
```

`id` — GUID владельца коллекций. Заголовок `Authorization` необязателен; при наличии корректного `Bearer`-токена он передаётся в `UserService`.

| Параметр | Тип | Обязательный | Описание                                                 |
| -------- | --- | ------------ | -------------------------------------------------------- |
| `limit`  | int | Нет          | Количество элементов, от `1` до `100`, по умолчанию `20` |
| `cursor` | int | Нет          | ID последней полученной коллекции (по умолчанию `null`)  |

Сначала сервис проверяет существование пользователя через `UserService` (`section: "profile"`). Затем выборка коллекций идёт группами по `100` записей; каждая группа проверяется через `UserService` (`section: "collection"`), в ответ попадают только коллекции с `allowed: true`.

**Ответ:** `200 OK` (`GetUserCollectionsResponseDto`)

```json
{
  "items": [
    {
      "id": 12,
      "name": "Избранное",
      "visibility": "private",
      "createdAt": "2026-12-19T10:00:00Z",
      "itemsCount": 5
    },
    {
      "id": 13,
      "name": "Посмотреть позже",
      "visibility": "public",
      "createdAt": "2026-12-20T12:30:00Z",
      "itemsCount": 12
    }
  ],
  "nextCursor": 13
}
```

Поля ответа:

- `items` — список доступных коллекций (`CollectionPreviewDto`: `id`, `name`, `visibility`, `createdAt`, `itemsCount`);
- `nextCursor` — ID последней коллекции в текущей странице либо `null`, если следующей страницы нет.

**Возможные ошибки:**

| HTTP | Код                | `error.fields` | Причина                                                      |
| ---- | ------------------ | -------------- | ------------------------------------------------------------ |
| 400  | `VALIDATION_ERROR` | поля с ошибкой | Некорректный формат `id` (не GUID), `limit` или `cursor`     |
| 400  | `INVALID_LIMIT`    | `limit`        | Параметр `limit` должен быть от 1 до 100                     |
| 404  | `USER_NOT_FOUND`   | —              | Пользователь не найден                                       |

### 3. Получить коллекцию по ID

```
GET /collections/{id}?limit={limit}&cursor={cursor}&q={q}
Authorization: Bearer <user_access_token>
```

`id` — ID коллекции (`int`). Токен может отсутствовать; окончательное решение о доступе принимает `UserService`.

| Параметр | Тип    | Обязательный | Описание                                                  |
| -------- | ------ | ------------ | --------------------------------------------------------- |
| `limit`  | int    | Нет          | Количество элементов, от `1` до `100`, по умолчанию `20`  |
| `cursor` | int    | Нет          | ID последнего элемента коллекции (по умолчанию `null`)    |
| `q`      | string | Нет          | Поиск по названию объекта (без учёта регистра, подстрока) |

Элементы коллекции читаются группами по `100` записей. Для каждой группы объекты разрешаются через `CatalogService`, а сводки рейтингов (`ratingSummary`) и взаимодействия (`status`, `rating` **владельца коллекции**) загружаются из базы `CollectionService`. Объекты, отсутствующие в ответе `CatalogService`, пропускаются.

**Ответ:** `200 OK` (`CollectionDto`)

```json
{
  "id": 12,
  "name": "Избранное",
  "description": "Мои любимые объекты",
  "visibility": "private",
  "ownerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "items": {
    "items": [
      {
        "id": 75,
        "object": {
          "id": 42,
          "title": "Интерстеллар",
          "categoryId": 1,
          "imageUrl": "[https://storage.example/image](https://storage.example/image)",
          "capabilities": {
            "supportsStatus": true,
            "allowedStatuses": ["planned", "watching", "completed"]
          },
          "ratingSummary": {
            "average": 8.5,
            "count": 120
          }
        },
        "status": "completed",
        "rating": 9
      }
    ],
    "nextCursor": 75
  }
}
```

Поля `CollectionDto`:

- `id` — ID коллекции;
- `name` — название;
- `description` — описание (`string | null`);
- `visibility` — видимость (`VisibleType`);
- `ownerId` — GUID владельца коллекции;
- `items` — пагинированный список элементов (`CollectionItemsResponseDto`):
  - `items` — массив `CollectionItemDto` (`id` элемента коллекции, `object` из `ResolvedCatalogObjectDto`, `status` и `rating` владельца коллекции);
  - `nextCursor` — ID последнего возвращённого элемента коллекции либо `null`, если элементов больше нет.

Если коллекция пуста или ничего не найдено по `q`, возвращается `items: { "items": [], "nextCursor": null }`. Если оценок у объекта нет, в `ratingSummary` возвращается `{ "average": null, "count": 0 }`.

**Возможные ошибки:**

| HTTP | Код                    | `error.fields` | Причина                                              |
| ---- | ---------------------- | -------------- | ---------------------------------------------------- |
| 400  | `VALIDATION_ERROR`     | поля с ошибкой | Некорректный формат `id`, `limit` или `cursor`       |
| 400  | `INVALID_LIMIT`        | `limit`        | Параметр `limit` должен быть от 1 до 100             |
| 403  | `FORBIDDEN`            | —              | Доступ к коллекции запрещён                          |
| 404  | `COLLECTION_NOT_FOUND` | —              | Коллекция не найдена                                 |

### 4. Добавить объект в коллекцию

```
POST /collections/{id}/items
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

`id` — ID коллекции (`int`). Авторизация обязательна. Тело запроса — `CreateCollectionItemDto`:

```json
{
  "objectId": 42
}
```

Проверки выполняются в следующем порядке:

1. Существование коллекции.
2. Принадлежность коллекции текущему пользователю.
3. Отсутствие такого объекта в коллекции.
4. Существование объекта в `CatalogService`.

**Ответ:** `201 Created` (`CollectionItemDto`, `Location` указывает на `GET /collections/{id}`)

```json
{
  "id": 75,
  "object": {
    "id": 42,
    "title": "Интерстеллар",
    "categoryId": 1,
    "imageUrl": "[https://storage.example/image](https://storage.example/image)",
    "capabilities": {
      "supportsStatus": true,
      "allowedStatuses": ["planned", "watching", "completed"]
    },
    "ratingSummary": {
      "average": null,
      "count": 0
    }
  },
  "status": null,
  "rating": null
}
```

**Возможные ошибки:**

| HTTP | Код                    | `error.fields` | Причина                                           |
| ---- | ---------------------- | -------------- | ------------------------------------------------- |
| 400  | `VALIDATION_ERROR`     | поля с ошибкой | Некорректный формат `id`, JSON или типа `objectId`|
| 401  | `UNAUTHORIZED`         | —              | Пользовательский токен не прошёл проверку         |
| 403  | `FORBIDDEN`            | —              | Операция доступна только владельцу                |
| 404  | `COLLECTION_NOT_FOUND` | —              | Коллекция не найдена                              |
| 404  | `OBJECT_NOT_FOUND`     | —              | Объект не найден в каталоге                       |
| 409  | `ALREADY_ADDED`        | —              | Объект уже добавлен в эту коллекцию               |

### 5. Изменить коллекцию

```
PATCH /collections/{id}
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

`id` — ID коллекции (`int`). Авторизация обязательна. Тело запроса — `UpdateCollectionDto`:

```json
{
  "name": "Новое название",
  "description": "Новое описание",
  "visibility": "public"
}
```

| Поле          | Тип         | Обязательное | Описание        |
| ------------- | ----------- | ------------ | --------------- |
| `name`        | string      | Нет          | Новое название  |
| `description` | string      | Нет          | Новое описание  |
| `visibility`  | VisibleType | Нет          | Новая видимость |

Каждое поле необязательно: если передан `null` или поле отсутствует, сохраняется текущее значение. `name` и `description` перед сохранением проходят `Trim()`. Изменять коллекцию может только её владелец.

**Ответ:** `200 OK` (`CollectionDto`)

```json
{
  "id": 12,
  "name": "Новое название",
  "description": "Новое описание",
  "visibility": "public",
  "ownerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "items": {
    "items": [],
    "nextCursor": null
  }
}
```

> После обновления сервис возвращает `items: { "items": [], "nextCursor": null }` — элементы заново не загружаются.

**Возможные ошибки:**

| HTTP | Код                    | `error.fields` | Причина                                                     |
| ---- | ---------------------- | -------------- | ----------------------------------------------------------- |
| 400  | `VALIDATION_ERROR`     | поля с ошибкой | Некорректный формат `id`, JSON или значения `visibility`    |
| 401  | `UNAUTHORIZED`         | —              | Пользовательский токен не прошёл проверку                   |
| 403  | `FORBIDDEN`            | —              | Операция доступна только владельцу                          |
| 404  | `COLLECTION_NOT_FOUND` | —              | Коллекция не найдена                                        |

### 6. Удалить коллекцию

```
DELETE /collections/{id}
Authorization: Bearer <user_access_token>
```

`id` — ID коллекции (`int`). Удалять коллекцию может только её владелец.

**Ответ:** `204 No Content`

После удаления сервис проверяет все уникальные объекты, которые находились в коллекции: если объект больше не встречается ни в одной коллекции владельца, его пользовательский статус удаляется (оценка сохраняется).

**Возможные ошибки:**

| HTTP | Код                    | `error.fields` | Причина                                   |
| ---- | ---------------------- | -------------- | ----------------------------------------- |
| 400  | `VALIDATION_ERROR`     | `id`           | Некорректный формат `id`                  |
| 401  | `UNAUTHORIZED`         | —              | Пользовательский токен не прошёл проверку |
| 403  | `FORBIDDEN`            | —              | Операция доступна только владельцу        |
| 404  | `COLLECTION_NOT_FOUND` | —              | Коллекция не найдена                      |

### 7. Удалить объект из коллекции

```
DELETE /collections/{id}/items/{item_id}
Authorization: Bearer <user_access_token>
```

- `id` — ID коллекции (`int`);
- `item_id` — ID элемента коллекции (`int`, **не** ID объекта каталога).

Удалять элемент может только владелец коллекции.

**Ответ:** `204 No Content`

Если объект больше не присутствует ни в одной другой коллекции владельца, его статус удаляется (оценка сохраняется).

**Возможные ошибки:**

| HTTP | Код                         | `error.fields` | Причина                                      |
| ---- | --------------------------- | -------------- | -------------------------------------------- |
| 400  | `VALIDATION_ERROR`          | `id`, `item_id`| Некорректный формат `id` или `item_id`       |
| 401  | `UNAUTHORIZED`              | —              | Пользовательский токен не прошёл проверку    |
| 403  | `FORBIDDEN`                 | —              | Операция доступна только владельцу           |
| 404  | `COLLECTION_NOT_FOUND`      | —              | Коллекция не найдена                         |
| 404  | `COLLECTION_ITEM_NOT_FOUND` | —              | Элемент не найден в указанной коллекции      |

### 8. Получить взаимодействие пользователя с объектом

```
GET /users/me/objects/{object_id}
Authorization: Bearer <user_access_token>
```

`object_id` — ID объекта каталога (`int`). Авторизация обязательна.

**Ответ:** `200 OK` (`UserObjectInteractionDto`)

```json
{
  "objectId": 42,
  "status": "completed",
  "rating": 9
}
```

Если статус или оценка не заданы, соответствующее поле равно `null`. Существование объекта в каталоге не проверяется.

**Возможные ошибки:**

| HTTP | Код                | `error.fields` | Причина                                   |
| ---- | ------------------ | -------------- | ----------------------------------------- |
| 400  | `VALIDATION_ERROR` | `object_id`    | Некорректный формат `object_id`           |
| 401  | `UNAUTHORIZED`     | —              | Пользовательский токен не прошёл проверку |

### 9. Установить статус объекта

```
PUT /users/me/objects/{object_id}/status
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

`object_id` — ID объекта каталога (`int`). Тело запроса — `UpdateObjectStatusDto`:

```json
{
  "status": "completed"
}
```

Перед сохранением проверяется:

1. Объект находится хотя бы в одной коллекции пользователя.
2. Объект существует в `CatalogService`.
3. Категория объекта поддерживает статусы (`capabilities.supportsStatus == true`).
4. Переданный статус присутствует в `capabilities.allowedStatuses` (сравнение без учёта регистра).

**Ответ:** `200 OK` — актуальный `UserObjectInteractionDto`:

```json
{
  "objectId": 42,
  "status": "completed",
  "rating": 9
}
```

**Возможные ошибки:**

| HTTP | Код                        | `error.fields` | Причина                                               |
| ---- | -------------------------- | -------------- | ----------------------------------------------------- |
| 400  | `VALIDATION_ERROR`         | поля с ошибкой | Некорректный формат `object_id`, JSON или `status`    |
| 400  | `STATUS_NOT_SUPPORTED`     | —              | Для категории этого объекта статусы не поддерживаются |
| 400  | `INVALID_OBJECT_STATUS`    | `status`       | Переданный статус недопустим для этого объекта        |
| 401  | `UNAUTHORIZED`             | —              | Пользовательский токен не прошёл проверку             |
| 404  | `OBJECT_NOT_FOUND`         | —              | Объект не найден в каталоге                           |
| 409  | `OBJECT_NOT_IN_COLLECTION` | —              | Объект отсутствует в коллекциях пользователя          |

### 10. Удалить статус объекта

```
DELETE /users/me/objects/{object_id}/status
Authorization: Bearer <user_access_token>
```

`object_id` — ID объекта каталога (`int`). Объект должен находиться хотя бы в одной коллекции пользователя.

**Ответ:** `204 No Content`

Удаляется только статус; оценка остаётся без изменений.

**Возможные ошибки:**

| HTTP | Код                        | `error.fields` | Причина                                      |
| ---- | -------------------------- | -------------- | -------------------------------------------- |
| 400  | `VALIDATION_ERROR`         | `object_id`    | Некорректный формат `object_id`              |
| 401  | `UNAUTHORIZED`             | —              | Пользовательский токен не прошёл проверку    |
| 409  | `OBJECT_NOT_IN_COLLECTION` | —              | Объект отсутствует в коллекциях пользователя |

### 11. Установить оценку объекта

```
PUT /users/me/objects/{object_id}/rating
Authorization: Bearer <user_access_token>
Content-Type: application/json
```

`object_id` — ID объекта каталога (`int`). Тело запроса — `UpdateObjectRatingDto`:

```json
{
  "rating": 9
}
```

Оценка должна быть в диапазоне от `0` до `10` включительно. Существование объекта проверяется через `CatalogService`. Наличие объекта в коллекциях пользователя не требуется.

**Ответ:** `200 OK` — актуальный `UserObjectInteractionDto`:

```json
{
  "objectId": 42,
  "status": "completed",
  "rating": 9
}
```

**Возможные ошибки:**

| HTTP | Код                | `error.fields` | Причина                                            |
| ---- | ------------------ | -------------- | -------------------------------------------------- |
| 400  | `VALIDATION_ERROR` | поля с ошибкой | Некорректный формат `object_id`, JSON или `rating` |
| 400  | `INVALID_RATING`   | `rating`       | Оценка должна быть от 0 до 10                      |
| 401  | `UNAUTHORIZED`     | —              | Пользовательский токен не прошёл проверку          |
| 404  | `OBJECT_NOT_FOUND` | —              | Объект не найден в каталоге                        |

### 12. Удалить оценку объекта

```
DELETE /users/me/objects/{object_id}/rating
Authorization: Bearer <user_access_token>
```

`object_id` — ID объекта каталога (`int`). Наличие объекта в коллекциях пользователя не проверяется.

**Ответ:** `204 No Content`

**Возможные ошибки:**

| HTTP | Код                | `error.fields` | Причина                                   |
| ---- | ------------------ | -------------- | ----------------------------------------- |
| 400  | `VALIDATION_ERROR` | `object_id`    | Некорректный формат `object_id`           |
| 401  | `UNAUTHORIZED`     | —              | Пользовательский токен не прошёл проверку |

## Внутренние эндпоинты

### 1. Получить сводки рейтингов объектов

```
POST /internal/objects/rating-summaries
Authorization: Bearer <ServiceToken>
Content-Type: application/json
```

Используется `CatalogService` для получения агрегированных оценок.

Тело запроса — `GetRatingSummariesRequestDto`:

```json
{
  "objectIds": [42, 43, 44]
}
```

**Ответ:** `200 OK` (`GetRatingSummariesResponseDto`)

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

- `items` — список сводок (`RatingSummaryItemDto`);
- `objectId` — ID объекта;
- `ratingSummary.average` — средняя оценка (либо `null`, если оценок нет);
- `ratingSummary.count` — количество оценок.

Дубликаты в `objectIds` удаляются; для каждого уникального ID возвращается запись.

**Возможные ошибки:**

| HTTP | Код                | `error.fields` | Причина                                              |
| ---- | ------------------ | -------------- | ---------------------------------------------------- |
| 400  | `VALIDATION_ERROR` | поля с ошибкой | Некорректный JSON или неверный тип полей `objectIds` |
| 401  | `UNAUTHORIZED`     | —              | Недействительный служебный токен                     |


### Входящие внутренние вызовы

- **CatalogService**: `POST /internal/objects/rating-summaries`.
