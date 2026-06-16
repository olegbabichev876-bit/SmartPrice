import { type FormEvent, useState } from "react";
import { authApi } from "../api/authApi";

type Mode = "login" | "register";

interface Props { onLogin: () => void }

export default function LoginPage({ onLogin }: Props) {
  const [mode, setMode]         = useState<Mode>("login");
  const [email, setEmail]       = useState("");
  const [password, setPassword] = useState("");
  const [error, setError]       = useState<string | null>(null);
  const [busy, setBusy]         = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    setBusy(true);
    try {
      const fn = mode === "login" ? authApi.login : authApi.register;
      await fn(email, password);
      onLogin();
    } catch (err: unknown) {
      const status = (err as { response?: { status?: number } })?.response?.status;
      if (status === 401)       setError("Неверный email или пароль");
      else if (status === 409)  setError("Email уже зарегистрирован");
      else                      setError("Что-то пошло не так, попробуй снова");
    } finally {
      setBusy(false);
    }
  }

  function switchMode(m: Mode) { setMode(m); setError(null); }

  return (
    <div className="lp-root">
      <div className="lp-card">
        <div className="lp-logo">S</div>
        <div className="lp-title">Smart<span>Price</span></div>
        <div className="lp-sub">Трекер цен белорусских магазинов</div>

        <div className="lp-tabs">
          <button className={mode === "login" ? "on" : ""} onClick={() => switchMode("login")}>Вход</button>
          <button className={mode === "register" ? "on" : ""} onClick={() => switchMode("register")}>Регистрация</button>
        </div>

        <form onSubmit={submit} className="lp-form">
          <label>
            Email
            <input type="email" required autoFocus
              value={email} onChange={e => setEmail(e.target.value)}
              placeholder="you@example.com" />
          </label>
          <label>
            Пароль
            <input type="password" required minLength={6}
              value={password} onChange={e => setPassword(e.target.value)}
              placeholder="••••••••" />
          </label>

          {error && <div className="lp-error">{error}</div>}

          <button type="submit" disabled={busy} className="lp-submit">
            {busy ? "..." : mode === "login" ? "Войти" : "Создать аккаунт"}
          </button>
        </form>
      </div>
    </div>
  );
}
