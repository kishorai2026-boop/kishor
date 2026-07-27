import { Navigate, Outlet, useLocation } from "react-router-dom";
import { useAuth } from "./AuthContext";

export function ProtectedRoute(): React.JSX.Element {
  const { authenticated, loading } = useAuth();
  const location = useLocation();

  if (loading) {
    return <main className="centered-page"><p>Restoring session…</p></main>;
  }

  if (!authenticated) {
    return (
      <Navigate
        to="/login"
        replace
        state={{ returnTo: location.pathname + location.search }}
      />
    );
  }

  return <Outlet />;
}
