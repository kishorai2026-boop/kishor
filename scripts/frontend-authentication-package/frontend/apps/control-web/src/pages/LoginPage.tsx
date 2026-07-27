import { useState, type FormEvent } from "react";
import {
  Navigate,
  useLocation,
  useNavigate
} from "react-router-dom";
import { useAuth } from "../auth/AuthContext";

interface LoginLocationState {
  readonly returnTo?: string;
}

export function LoginPage(): React.JSX.Element {
  const { authenticated, login } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [userName, setUserName] = useState("");
  const [password, setPassword] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (authenticated) {
    return <Navigate to="/" replace />;
  }

  async function submit(event: FormEvent<HTMLFormElement>): Promise<void> {
    event.preventDefault();
    setSubmitting(true);
    setError(null);

    const outcome = await login(userName.trim(), password);
    setSubmitting(false);

    if (!outcome.succeeded) {
      setError(outcome.errorMessage ?? "Authentication failed.");
      return;
    }

    const state = location.state as LoginLocationState | null;
    navigate(state?.returnTo || "/", { replace: true });
  }

  return (
    <main className="login-page">
      <form
        className="login-card"
        onSubmit={(event) => { void submit(event); }}
      >
        <div>
          <strong className="login-brand">NOVIQ RTG</strong>
          <p className="muted">Broadcast Control Authentication</p>
        </div>

        <label>
          User name
          <input
            autoComplete="username"
            autoFocus
            disabled={submitting}
            required
            value={userName}
            onChange={(event) => setUserName(event.target.value)}
          />
        </label>

        <label>
          Password
          <input
            autoComplete="current-password"
            disabled={submitting}
            required
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
          />
        </label>

        {error && <p className="error" role="alert">{error}</p>}

        <button
          disabled={submitting || !userName.trim() || !password}
          type="submit"
        >
          {submitting ? "Signing in…" : "Sign in"}
        </button>
      </form>
    </main>
  );
}
