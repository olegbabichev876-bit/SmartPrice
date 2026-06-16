import { useEffect, useState } from "react";
import "./styles/tracker.css";
import PriceTracker from "./pages/PriceTracker";
import PriceComparison from "./pages/PriceComparison";
import LoginPage from "./pages/LoginPage";
import { authApi } from "./api/authApi";

type Tab = "tracker" | "comparison";

const TABS: { key: Tab; label: string }[] = [
  { key: "tracker",    label: "📋 Трекер" },
  { key: "comparison", label: "📊 Сравнение" },
];

export default function App() {
  const [tab, setTab]       = useState<Tab>("tracker");
  const [authed, setAuthed] = useState<boolean | null>(null); // null = loading

  useEffect(() => {
    authApi.me()
      .then(() => setAuthed(true))
      .catch(() => setAuthed(false));
  }, []);

  async function logout() {
    await authApi.logout().catch(() => {});
    setAuthed(false);
  }

  if (authed === null) return null; // brief auth check, no flash
  if (!authed) return <LoginPage onLogin={() => setAuthed(true)} />;

  return (
    <>
      <nav className="app-tabs">
        {TABS.map(t => (
          <button
            key={t.key}
            className={tab === t.key ? "on" : ""}
            onClick={() => setTab(t.key)}
          >
            {t.label}
          </button>
        ))}
        <button className="app-logout" onClick={logout}>Выйти</button>
      </nav>

      <div className="app-content">
        {tab === "tracker"    && <PriceTracker />}
        {tab === "comparison" && <PriceComparison />}
      </div>
    </>
  );
}
