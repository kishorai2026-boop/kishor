import {
  NavLink,
  Outlet
} from "react-router-dom";
import { useAuth } from "../auth/AuthContext";

export function AppLayout(): React.JSX.Element {
  const { user } = useAuth();

  return (
    <div className="app-shell">
      <header className="topbar">
        <div>
          <strong>NOVIQ RTG</strong>
          <span className="subtitle">
            Broadcast Control
          </span>
        </div>

        <span>
          {user?.displayName ?? "Unauthenticated"}
        </span>
      </header>

      <aside className="sidebar">
        <NavLink to="/">Dashboard</NavLink>
        <NavLink to="/system">System</NavLink>
      </aside>

      <main className="content">
        <Outlet />
      </main>
    </div>
  );
}
