# 🚢 Battleship Game Server

ASP.NET Core 8 · SQL Server · Onion Architecture · SignalR · JWT · Generic Repository

---

## 📁 Project Structure

```
BattleshipGame/
├── BattleshipGame.sln
└── src/
    ├── BattleshipGame.Domain/           ← Entities, Enums, Repository Interfaces
    │   ├── Common/BaseEntity.cs
    │   ├── Entities/User.cs
    │   ├── Entities/Game.cs             ← Game, GamePlayer, Ship, Cell, GameTurn
    │   ├── Entities/FriendRequest.cs    ← FriendRequest, ChatMessage, Leaderboard, AuditLog
    │   ├── Enums/GameEnums.cs
    │   └── Interfaces/IRepositories.cs  ← IGenericRepository<T>, IUnitOfWork, all repos
    │
    ├── BattleshipGame.Application/      ← DTOs, Service Interfaces, Business Logic
    │   ├── DTOs/Auth/AuthDtos.cs
    │   ├── DTOs/Game/GameDtos.cs
    │   ├── DTOs/Admin/AdminDtos.cs
    │   ├── Interfaces/IServices.cs
    │   └── Services/
    │       ├── AuthService.cs
    │       ├── GameService.cs
    │       ├── AdminService.cs
    │       └── LeaderboardService.cs
    │
    ├── BattleshipGame.Infrastructure/   ← EF Core, Repositories, JWT, BCrypt, Email
    │   ├── Data/AppDbContext.cs
    │   └── Repositories/
    │       ├── GenericRepository.cs
    │       ├── Repositories.cs          ← All specific repositories
    │       └── UnitOfWork.cs
    │   └── Services/
    │       ├── JwtService.cs
    │       └── InfraServices.cs         ← PasswordService, EmailService, CacheService
    │
    └── BattleshipGame.API/              ← Controllers, SignalR Hub, Middleware, DI
        ├── Controllers/
        │   ├── AuthController.cs
        │   ├── GameController.cs
        │   ├── AdminController.cs
        │   └── LeaderboardController.cs
        ├── Hubs/GameHub.cs
        ├── Middleware/GlobalExceptionMiddleware.cs
        ├── Extensions/ServiceExtensions.cs
        ├── Program.cs
        └── appsettings.json
```

---

## 📦 NuGet Packages

### BattleshipGame.Infrastructure
| Package | Version | Purpose |
|---------|---------|---------|
| `Microsoft.EntityFrameworkCore` | 8.0.0 | ORM core |
| `Microsoft.EntityFrameworkCore.SqlServer` | 8.0.0 | SQL Server provider |
| `Microsoft.EntityFrameworkCore.Tools` | 8.0.0 | Migrations CLI |
| `Microsoft.EntityFrameworkCore.Design` | 8.0.0 | Design-time tools |
| `BCrypt.Net-Next` | 4.0.3 | Password hashing |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 8.0.0 | JWT middleware |
| `System.IdentityModel.Tokens.Jwt` | 7.3.1 | JWT generation/validation |

### BattleshipGame.API
| Package | Version | Purpose |
|---------|---------|---------|
| `Swashbuckle.AspNetCore` | 6.6.2 | Swagger/OpenAPI |
| `Microsoft.AspNetCore.SignalR` | 1.1.0 | Real-time WebSocket hub |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | 8.0.0 | Health checks |

---

## 🚀 Quick Start

### 1. Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server (local, Docker, or Azure)

### 2. Start SQL Server (Docker)
```bash
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=YourStrong@Password123" \
  -p 1433:1433 --name sqlserver -d mcr.microsoft.com/mssql/server:2022-latest
```

### 3. Configure connection string
Edit `src/BattleshipGame.API/appsettings.json`:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=BattleshipGameDb;User Id=sa;Password=YourStrong@Password123;TrustServerCertificate=True;"
  }
}
```

### 4. Apply Migrations
```bash
cd src/BattleshipGame.API
dotnet ef database update --project ../BattleshipGame.Infrastructure
```

Or let the app auto-migrate on startup (enabled by default in Program.cs).

### 5. Run
```bash
cd src/BattleshipGame.API
dotnet run
```

API runs at: `https://localhost:7001`  
Swagger UI: `https://localhost:7001` (root)

---

## 🔑 Default Admin Credentials
```
Email:    admin@battleship.com
Password: Admin@123456
Role:     SuperAdmin
```

---

## 🌐 API Endpoints

### Auth
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/api/auth/register` | ❌ | Register |
| POST | `/api/auth/login` | ❌ | Login → JWT |
| POST | `/api/auth/refresh-token` | ❌ | Refresh JWT |
| POST | `/api/auth/logout` | ✅ | Logout |
| POST | `/api/auth/forgot-password` | ❌ | Send reset email |
| POST | `/api/auth/reset-password` | ❌ | Reset with token |
| POST | `/api/auth/verify-email` | ❌ | Verify email |
| POST | `/api/auth/resend-verification` | ❌ | Resend verify email |
| POST | `/api/auth/change-password` | ✅ | Change password |
| GET  | `/api/auth/me` | ✅ | Get profile |
| PUT  | `/api/auth/me` | ✅ | Update profile |

### Game
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| POST | `/api/game` | ✅ | Create game room |
| POST | `/api/game/join` | ✅ | Join by room code |
| GET  | `/api/game/{id}` | ✅ | Get game state |
| GET  | `/api/game/waiting` | ✅ | List open games |
| GET  | `/api/game/my-games` | ✅ | My game history |
| DELETE | `/api/game/{id}/leave` | ✅ | Leave room |
| POST | `/api/game/{id}/place-ships` | ✅ | Place all 5 ships |
| POST | `/api/game/{id}/ready` | ✅ | Mark as ready |
| POST | `/api/game/{id}/fire` | ✅ | Fire at row,col |
| GET  | `/api/game/{id}/my-board` | ✅ | Your board state |
| GET  | `/api/game/{id}/enemy-board` | ✅ | Enemy board (hits/misses) |
| GET  | `/api/game/{id}/turns` | ✅ | All turns |
| GET  | `/api/game/{id}/stats` | ✅ | Post-game stats |
| POST | `/api/game/{id}/abandon` | ✅ | Abandon game |

### Admin (Role: Admin / SuperAdmin)
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET  | `/api/admin/dashboard` | 🔒 | Dashboard stats |
| GET  | `/api/admin/users` | 🔒 | Paginated users |
| GET  | `/api/admin/users/{id}` | 🔒 | User details |
| POST | `/api/admin/users` | 🔒 | Create user |
| PUT  | `/api/admin/users/{id}/role` | 🔒 SuperAdmin | Change role |
| POST | `/api/admin/users/{id}/ban` | 🔒 | Ban user |
| POST | `/api/admin/users/{id}/unban` | 🔒 | Unban user |
| DELETE | `/api/admin/users/{id}` | 🔒 SuperAdmin | Delete user |
| GET  | `/api/admin/games` | 🔒 | Paginated games |
| GET  | `/api/admin/games/{id}` | 🔒 | Game details |
| POST | `/api/admin/games/{id}/force-end` | 🔒 | Force end game |
| DELETE | `/api/admin/games/{id}` | 🔒 SuperAdmin | Delete game |

### Leaderboard
| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| GET | `/api/leaderboard` | ❌ | Global leaderboard |
| GET | `/api/leaderboard/my-rank` | ✅ | Your rank |
| GET | `/api/leaderboard/user/{id}` | ❌ | User's rank |

### Other
| Endpoint | Description |
|----------|-------------|
| `GET /health` | Health check |
| `WS /hubs/game?access_token=...` | SignalR hub |

---

## 🎮 SignalR Hub Events

### Client → Server
| Method | Args | Description |
|--------|------|-------------|
| `JoinGameRoom` | gameId | Join SignalR group |
| `LeaveGameRoom` | gameId | Leave group |
| `NotifyShipsPlaced` | gameId | Tell opponent ships placed |
| `NotifyReady` | gameId | Tell opponent you're ready |
| `BroadcastShotResult` | gameId, FireResultDto | Broadcast shot |
| `SendChatMessage` | gameId, message | In-game chat |
| `Ping` | — | Keep-alive |

### Server → Client
| Event | Payload | Trigger |
|-------|---------|---------|
| `PlayerJoined` | userId, username | On JoinGameRoom |
| `PlayerLeft` | userId, username | On LeaveGameRoom |
| `PlayerDisconnected` | userId | On disconnect |
| `OpponentShipsPlaced` | userId | When opponent places |
| `OpponentReady` | userId | When opponent is ready |
| `ShotFired` | shooterId, result | Any shot fired |
| `GameOver` | winnerUserId | Game ends |
| `ChatMessage` | full message object | Chat received |
| `TurnTimeout` | timedOutUserId | Turn expired |
| `Pong` | timestamp | Ping response |

---

## 🔧 Adding Migrations

```bash
cd src/BattleshipGame.API

# Add migration
dotnet ef migrations add InitialCreate --project ../BattleshipGame.Infrastructure --startup-project .

# Update database
dotnet ef database update --project ../BattleshipGame.Infrastructure --startup-project .

# Remove last migration
dotnet ef migrations remove --project ../BattleshipGame.Infrastructure --startup-project .
```

---

## 🛡️ Security Notes

1. **Change JWT secret** in appsettings.json before production
2. **Enable HTTPS** in production
3. **Configure real SMTP** in `EmailService.cs` (currently logs only)
4. **Rate limiting**: Add `AspNetCoreRateLimit` NuGet for production
5. **Logging**: Add Serilog for structured logging in production

---

## 📬 Email Integration (Production)

In `EmailService.cs`, replace the logger stubs with real SMTP:

```bash
dotnet add package MailKit
dotnet add package MimeKit
```

Or with SendGrid:
```bash
dotnet add package SendGrid
```
