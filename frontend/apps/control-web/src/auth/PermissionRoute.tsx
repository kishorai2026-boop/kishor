import { Navigate, Outlet } from "react-router-dom";
import { useAuth } from "./AuthContext";

interface PermissionRouteProps {
  readonly permission: string;
}

export function PermissionRoute({
  permission
}: PermissionRouteProps): React.JSX.Element {
  const { hasPermission } = useAuth();
  return hasPermission(permission)
    ? <Outlet />
    : <Navigate to="/access-denied" replace />;
}
