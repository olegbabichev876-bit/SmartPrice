## Frontend (`SmartPriceUi/`)

### Commands

```powershell
npm run dev       # Vite dev server at http://localhost:5173
npm run build     # tsc -b && vite build
npm run lint      # ESLint
npm run preview   # Preview production build
```

### Structure (`src/`)

- **pages/** — `PriceTracker` (main), `PriceComparison`
- **hooks/** — `useTracker` (items + SignalR), `useComparison`
- **components/** — `PriceChart` (Recharts), `PriceHistory`, `ItemCard`, `ParseBanner`
- **App.tsx** — Tab-based navigation between pages

### Real-time

SignalR pushes `PriceUpdated` events to clients; `useTracker` subscribes per itemId on mount.

### Tech

React 19, TypeScript, Vite, Axios, @microsoft/signalr, Recharts
