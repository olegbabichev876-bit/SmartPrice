## Infrastructure

### Commands

```powershell
docker-compose up   # Starts PostgreSQL 16, Redis 7, Zookeeper + Kafka
```

Backend expects services at default localhost ports: PostgreSQL `5432`, Redis `6379`, Kafka `9092`.

### Services

| Service | Version | Purpose |
|---------|---------|---------|
| PostgreSQL | 16 | Main data store |
| Redis | 7 | Rate limiting (1 parse/item/10 min) |
| Kafka | 7.6.1 | Async event streaming (topic: `price.results`) |
| Zookeeper | 7.6.1 | Kafka coordination |

### Data Flow

```
Quartz ParseJob (every 15 min)
  → ParserDispatchService (rate-limits via Redis)
    → IStoreParser (Onliner, VekParser, KufarParser — HTTP scraping)
      → KafkaProducer → topic: price.results
        → PriceResultsConsumer
          → IngestorService (saves PriceSnapshot to PostgreSQL)
            → PriceHub (SignalR broadcast to subscribed clients)
```

### Notifications

Telegram Bot API used for price-drop alerts.
