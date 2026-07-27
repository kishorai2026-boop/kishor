import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../auth/AuthContext";

export function AppLayout(): React.JSX.Element {
  const { user, logout, hasPermission } = useAuth();
  const navigate = useNavigate();

  function signOut(): void {
    logout();
    navigate("/login", { replace: true });
  }

  return (
    <div className="app-shell">
      <header className="topbar">
        <div>
          <strong>NOVIQ RTG</strong>
          <span className="subtitle">Broadcast Control</span>
        </div>

        <div className="user-menu">
          <span>{user?.displayName}</span>
          <button className="secondary-button" onClick={signOut} type="button">
            Sign out
          </button>
        </div>
      </header>

      <aside className="sidebar">
        <NavLink to="/">Dashboard</NavLink>
        <NavLink to="/system">System</NavLink>
        {hasPermission("users.read") && <NavLink to="/users">Users</NavLink>}
        {hasPermission("roles.read") && <NavLink to="/roles">Roles</NavLink>}
        {hasPermission("audit.read") && <NavLink to="/audit">Audit</NavLink>}
      </aside>

      <main className="content"><Outlet /></main>
    </div>
  );
}
