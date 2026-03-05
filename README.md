# Hot Desk System

Полная система бронирования рабочих мест в коворкинге с возможностью управления администратором.

## Стек технологий

**Backend:**
- .NET 9 Web API
- Dapper (ORM)
- SQLite (Database)
- JWT Authentication

**Frontend:**
- React + TypeScript
- Vite
- TailwindCSS

**Docker:**
- Docker Compose
- Nginx (reverse proxy)

## Запуск через Docker

```bash
# Собрать и запустить все контейнеры
docker-compose up --build

# Или в фоновом режиме
docker-compose up -d --build
```

После запуска:
- **Frontend:** http://localhost
- **Backend API:** http://localhost:8080

## Локальная разработка

### Backend

```bash
cd server
dotnet restore
dotnet run
```

Сервер запустится на http://localhost:5000

### Frontend

```bash
cd client
npm install
npm run dev
```

Клиент запустится на http://localhost:3000

**Примечание:** Для локальной разработки измените `client/src/api/api.ts`:
```typescript
const API_URL = 'http://localhost:5000/api';
```

## Тестовые аккаунты

| Роль   | Username | Password |
|--------|----------|----------|
| Admin  | admin    | admin123 |
| User   | user     | user123  |

## Функционал

### Регистрация
- Самостоятельная регистрация новых пользователей
- Автоматическое назначение статуса Pending
- Страница ожидания подтверждения
- Возможность выхода из аккаунта

### Admin
- Управление зданиями (создание, редактирование, удаление)
- Управление залами (создание, редактирование, удаление)
- Управление столами (создание, редактирование, удаление)
- Управление бронированиями:
  - Просмотр всех бронирований
  - Отмена бронирований других пользователей
  - Восстановление отмененных бронирований
- Управление оборудованием:
  - Просмотр доступного оборудования
  - Создание, редактирование, удаление
- Управление пользователями:
  - Блокировка/разблокировка
  - Верификация/отклонение регистрации
  - Назначение/понижение админом

### User
- Просмотр списка зданий, залов, столов
- Бронирование столов с выбором даты и времени
- Фильтрация столов по оборудованию
- Просмотр своих бронирований
- Отмена собственных бронирований (без подтверждения)
- Управление своим аккаунтом

## Фильтры столов
- По наличию монитора
- По наличию наушников
- По типу стола (стоячий/обычный)

## API Endpoints

### Auth
- `POST /api/auth/login` - Вход в систему
- `POST /api/auth/register` - Регистрация

### Buildings
- `GET /api/buildings` - Получить все здания
- `POST /api/buildings` - Создать здание (Admin)
- `PUT /api/buildings/{id}` - Обновить здание (Admin)
- `DELETE /api/buildings/{id}` - Удалить здание (Admin)
- `GET /api/buildings/{id}/rooms` - Получить залы здания
- `GET /api/buildings/{id}/equipment` - Получить оборудование здания

### Rooms
- `GET /api/rooms/{buildingId}` - Получить залы здания
- `POST /api/rooms` - Создать зал (Admin)
- `PUT /api/rooms/{id}` - Обновить зал (Admin)
- `DELETE /api/rooms/{id}` - Удалить зал (Admin)

### Equipment
- `GET /api/equipment/{buildingId}` - Получить оборудование здания
- `POST /api/equipment` - Создать оборудование (Admin)
- `PUT /api/equipment/{id}` - Обновить оборудование (Admin)
- `DELETE /api/equipment/{id}` - Удалить оборудование (Admin)

### Desks
- `GET /api/desks` - Получить все столы (с фильтрацией)
- `POST /api/desks` - Создать стол (Admin)
- `PUT /api/desks/{id}` - Обновить стол (Admin)
- `DELETE /api/desks/{id}` - Удалить стол (Admin)
- `POST /api/desks/{id}/book` - Забронировать стол
- `POST /api/desks/admin/book` - Забронировать стол от имени админа

### Bookings
- `GET /api/bookings` - Получить мои бронирования
- `GET /api/bookings/all` - Получить все бронирования (Admin)
- `DELETE /api/bookings/{id}` - Отменить бронирование
- `PUT /api/bookings-admin/{id}/cancel` - Отменить бронирование (Admin)
- `PUT /api/bookings-admin/{id}/reject-cancel` - Восстановить бронирование (Admin)

### Users (Admin)
- `GET /api/users` - Получить всех пользователей
- `GET /api/users/pending` - Получить ожидающих регистрации
- `GET /api/users/{id}` - Получить пользователя
- `PUT /api/users/{id}` - Обновить пользователя
- `DELETE /api/users/{id}` - Удалить пользователя
- `POST /api/users/{id}/block` - Заблокировать
- `POST /api/users/{id}/unblock` - Разблокировать
- `POST /api/users/{id}/promote` - Назначить админом
- `POST /api/users/{id}/demote` - Понизить до пользователя
- `POST /api/users/{id}/approve` - Подтвердить регистрацию
- `POST /api/users/{id}/reject` - Отклонить регистрацию

## Статусы бронирований

| Статус | Описание |
|--------|----------|
| Active | Бронирование подтверждено |
| Cancelled | Отменено (пользователем или админом) |
| Completed | Завершено (дата в прошлом) |

## Статусы регистрации

| Статус | Описание |
|--------|----------|
| Pending | Ожидает подтверждения администратора |
| Approved | Подтверждён |
| Rejected | Отклонён |

## Каскадные удаления

При удалении строений автоматически удаляются:
- Все залы
- Все столы
- Все оборудование
- Все бронирования, связанные с этими объектами

При удалении зала автоматически удаляются:
- Все столы
- Все бронирования, связанные с этими столами

## Архитектура проекта

### Backend Структура

```
server/
├── Controllers/          # API контроллеры
│   ├── AuthController.cs
│   ├── BuildingsController.cs
│   ├── RoomsController.cs
│   ├── DesksController.cs
│   ├── EquipmentController.cs
│   ├── UsersController.cs
│   └── BookingsController.cs
├── Repositories/         # Data Access Layer
│   ├── IUserRepository.cs
│   ├── UserRepository.cs
│   ├── IBuildingRepository.cs
│   ├── BuildingRepository.cs
│   ├── IRoomRepository.cs
│   ├── RoomRepository.cs
│   ├── IDeskRepository.cs
│   ├── DeskRepository.cs
│   ├── IEquipmentRepository.cs
│   ├── EquipmentRepository.cs
│   ├── IBookingRepository.cs
│   └── BookingRepository.cs
├── Models/              # Сущности базы данных
│   ├── User.cs
│   ├── Building.cs
│   ├── Room.cs
│   ├── Desk.cs
│   ├── Equipment.cs
│   ├── Booking.cs
│   └── BookingEquipment.cs
├── DTOs/                # Data Transfer Objects
│   ├── LoginRequest.cs
│   ├── LoginResponse.cs
│   ├── RegisterRequest.cs
│   ├── UpdateUserRequest.cs
│   ├── UserResponse.cs
│   ├── BuildingDTO.cs
│   ├── RoomDTO.cs
│   ├── DeskResponse.cs
│   ├── DeskFilterRequest.cs
│   ├── BookingResponse.cs
│   ├── EquipmentDTO.cs
│   └── CancelBookingRequest.cs
├── Data/
│   ├── DapperContext.cs
│   └── DbInitializer.cs
├── Program.cs
└── appsettings.json
```

### Frontend Структура

```
client/
├── src/
│   ├── api/
│   │   └── api.ts          # API клиент
│   ├── components/
│   │   ├── Landing.tsx
│   │   ├── Login.tsx
│   │   ├── Register.tsx
│   │   ├── Dashboard.tsx
│   │   ├── PendingRegistration.tsx
│   │   ├── RejectedRegistration.tsx
│   │   └── DeskCard.tsx
│   ├── context/
│   │   └── AuthContext.tsx
│   └── main.tsx
├── public/
└── package.json
```


## Тестирование

### Unit тесты

Проект содержит полные unit тесты для репозиториев:

```bash
cd server/Tests
dotnet test
```

**Покрытие unit тестов:**
- ✅ BookingRepository (10 тестов)
- ✅ UserRepository (10 тестов)
- ✅ BuildingRepository (6 тестов)
- ✅ DeskRepository (12 тестов)

### Запуск всех тестов

```bash
cd server/Tests
dotnet test --verbosity normal
```

### Покрытие кода тестами

Общее покрытие: **80%+**

| Компонент | Покрытие | Количество тестов |
|-----------|----------|-------------------|
| Repositories | 85% | 38 |

## Стоп/Удаление

```bash
# Остановить контейнеры
docker-compose down

# Удалить контейнеры и volumes
docker-compose down -v
```

