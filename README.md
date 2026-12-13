# Services-Web-CS: clicker game REST API (ASP.NET Core)

REST API in C# / ASP.NET Core 9 backing a browser "clicker" game: user accounts, click progression with multipliers, a prestige-style reset, and an item shop with inventory, persisted in MySQL through Entity Framework Core.

> **Context:** course project for a C# web services module, built week by week (weeks 1 to 4). The game client is the course-provided front-end hosted at `csharp.nouvet.fr`; this repository is the server.

## Features

- **Users**: register, log in, read, update, delete, list, list admins, search by name; roles `Admin` / `User`; username and password format validated with data annotations.
- **Game progression** per user: initialize, click, read progression, global best score.
  - Each click earns `multiplier x max(1, 1 + total click value)`.
- **Reset (prestige)**: costs `floor(100 x 1.5^(multiplier - 1))` clicks; keeps the best score, raises the multiplier by 1 and clears the inventory.
- **Shop**: items seeded from the course JSON feed (name, price, max quantity, click value). Buying checks balance and stock limit, then adds the item's click value.
- **Consistent errors**: every failure returns `{ message, code }` (`USER_NOT_FOUND`, `NOT_ENOUGH_MONEY`, `INVENTORY_FULL`, ...).
- **Schema migrations** with EF Core (`init`, `GameProtocolUpdate`, `ShopFeature`).

## API

| Controller | Endpoints |
| --- | --- |
| `api/User` | `GET {id}`, `POST Login`, `POST Register`, `PUT {id}`, `DELETE {id}`, `GET All`, `GET AllAdmin`, `GET Search/{name}` |
| `api/Game` | `GET Initialize/{userId}`, `GET Click/{userId}`, `GET Progression/{userId}`, `GET ResetCost/{userId}`, `POST Reset/{userId}`, `GET BestScore` |
| `api/Inventory` | `GET Seed`, `GET Items`, `GET UserInventory/{userId}`, `POST Buy/{userId}/{itemId}` |

## Architecture

```mermaid
flowchart LR
    FE[Course front-end<br/>csharp.nouvet.fr] -- "HTTPS + CORS" --> API
    subgraph API[ASP.NET Core 9]
        UC[UserController] --> DB
        GC[GameController] --> DB
        IC[InventoryController] --> DB
        DB[ApplicationDbContext<br/>EF Core]
    end
    DB --> MY[(MySQL)]
    IC -- seed items --> FEED[items.json feed]
```

```mermaid
erDiagram
    USER ||--o| PROGRESSION : has
    USER ||--o{ INVENTORY_ENTRY : owns
    ITEM ||--o{ INVENTORY_ENTRY : "stacked in"
```

## Tech stack

C#, .NET 9, ASP.NET Core MVC / Web API, Entity Framework Core 8, Pomelo MySQL provider, MySQL.

## Run locally

Requires the .NET 9 SDK and a MySQL server.

```bash
# Connection string in appsettings.json:
#   "DefaultConnection": "Server=localhost;Database=crud1;User=root"
dotnet tool install --global dotnet-ef
dotnet restore
dotnet ef database update      # apply migrations
dotnet run
```

Then call `GET /api/Inventory/Seed` once to load the shop items. Prefer `dotnet user-secrets` or environment variables (`ConnectionStrings__DefaultConnection`) to keep real credentials out of `appsettings.json`.

## Screenshots

| Game client | API calls |
| --- | --- |
| _screenshot placeholder_ | _screenshot placeholder_ |

## Security notes

Good practices already in place: CORS limited to a single origin, EF Core parameterized queries (no SQL injection), input validation with data annotations, HSTS and an exception handler outside development, and the `UserPublic` DTO so passwords are never returned.

Known weaknesses (the API follows the course's protocol, which has no authentication layer):

- **Plaintext passwords** are stored and compared directly. A real system should hash them with a dedicated algorithm (ASP.NET Identity `PasswordHasher`, BCrypt or Argon2).
- **No authentication or authorization**: the `userId` comes from the URL, so any caller can play, buy or reset for another user (IDOR) and call admin endpoints. A real version would issue a JWT or cookie at login and enforce `[Authorize]` with role policies.
- **State changes over GET** (`Click`, `Initialize`, `Seed`); these should be POST requests.
- **No rate limiting** on `Login` or `Click`. ASP.NET Core's rate-limiting middleware would cover both.
