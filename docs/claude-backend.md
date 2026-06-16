## Backend (`SmartPrice.Api/`)

### C# Style Rules

These three rules apply to **every** `.cs` file in the backend — apply them automatically:

**1. Blank line between every property in a class:**
```csharp
public class Foo
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

**2. Single-line methods use expression body (`=>`):**
```csharp
// one-liner on same line
public async Task RemoveAsync(string key) => await _db.KeyDeleteAsync(key);

// or broken to next line when the expression is long
public async Task SubscribeToItem(int itemId) =>
    await Groups.AddToGroupAsync(Context.ConnectionId, $"item-{itemId}");
```

**3. One type per file — every `class`, `record`, `interface` gets its own `.cs` file.**
No co-located types (e.g. `ParseResult` must not live in `IStoreParser.cs`).

---

### Controller Conventions

**Base controller** — all controllers inherit `ApiControllerBase`:

```csharp
[ApiController]
[Authorize]          // JWT required by default; override with [AllowAnonymous] where needed
[Route("api/[controller]")]
public abstract class ApiControllerBase : ControllerBase { }
```

**Route pattern** — `api/{resource}/{action}` (never nest beyond two segments without a strong reason):

```
GET    api/items              — collection
GET    api/items/{id}         — single
POST   api/items              — create
PUT    api/items/{id}         — full update
PATCH  api/items/{id}         — partial update
DELETE api/items/{id}         — remove
GET    api/items/{id}/history — sub-resource / action
```

**Authentication** — JWT Bearer only:

- Configure via `builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(...)`.
- Read `Jwt:Secret`, `Jwt:Issuer`, `Jwt:Audience` from `IConfiguration` (environment variables or `appsettings.json`).
- **Never** hard-code secrets, connection strings, API keys, or tokens in source files.
- All secrets go into environment variables, `.env` (git-ignored), or a secrets manager — not `appsettings.json` committed to the repo.
- Use `appsettings.json` only for non-sensitive defaults (timeouts, feature flags, URLs that are not credentials).

**Secret hygiene rules (enforced in every PR):**

1. No literal passwords, tokens, or keys anywhere in `*.cs`, `*.json`, `*.yml` committed files.
2. `appsettings.Development.json` is git-ignored; secrets live there locally.
3. Docker Compose env vars are read from a git-ignored `.env` file — never inlined in `docker-compose.yml`.
4. Connection strings use placeholder `${VAR_NAME}` resolved at runtime.



### Commands

```powershell
dotnet build
dotnet run --project SmartPrice.Api
dotnet test
```

Database migrations are applied automatically on startup.

### Structure

- **Controllers/** — REST endpoints (`ItemsController`, `ComparisonController`)
- **Hubs/** — `PriceHub` (SignalR, clients subscribe by itemId)
- **Application/Services/** — `ParserDispatchService`, `IngestorService`
- **Application/Scheduler/** — `ParseJob` (Quartz)
- **Infrastructure/Parsers/** — `IStoreParser` strategy pattern; one impl per store
- **Infrastructure/Kafka/** — `KafkaProducer`, `PriceResultsConsumer`, message types
- **Infrastructure/Persistence/** — `AppDbContext`, EF Core migrations
- **Infrastructure/Cache/** — `RedisCacheService` (rate limiting)
- **Domain/** — `TrackedItem`, `PriceSnapshot`, `StoreType` enum

### API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/api/items` | List all tracked items |
| POST | `/api/items` | Add item to track |
| DELETE | `/api/items/{id}` | Remove item |
| GET | `/api/items/{id}/history?days=90` | Price history |

### SignalR

- Hub path: `/hubs/price`
- Client calls `SubscribeToItem(itemId)` on connect
- Server broadcasts `PriceUpdated` with `{ itemId, price, parsedAt }`

### Database Schema

```
TrackedItem: Id, Store (enum), Title, Sub, Url, TargetPrice, CreatedAt, IsActive
PriceSnapshot: Id, TrackedItemId (FK), Price, RecordedAt
  — index on (TrackedItemId, RecordedAt)
```

### Key Decisions

- **Kafka** decouples scraping from DB ingestion; allows async, buffered writes
- **Redis** rate-limits scraping per item (1 parse/item/10 min) to prevent store bans
- **Soft deletes** on `TrackedItem` via `IsActive` flag
- **EF Core auto-migration** runs at startup — no manual migration step in dev
