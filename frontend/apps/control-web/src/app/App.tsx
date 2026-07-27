import { createBrowserRouter, RouterProvider } from "react-router-dom";
import { PermissionRoute } from "../auth/PermissionRoute";
import { ProtectedRoute } from "../auth/ProtectedRoute";
import { AppLayout } from "../layouts/AppLayout";
import { AccessDeniedPage } from "../pages/AccessDeniedPage";
import { DashboardPage } from "../pages/DashboardPage";
import { LoginPage } from "../pages/LoginPage";
import { SystemPage } from "../pages/SystemPage";
import { RolesPage } from "../pages/RolesPage";
import { UsersPage } from "../pages/UsersPage";
import { AuditLogPage } from "../pages/AuditLogPage";

const router = createBrowserRouter([
  { path: "/login", element: <LoginPage /> },
  {
    element: <ProtectedRoute />,
    children: [
      { path: "/access-denied", element: <AccessDeniedPage /> },
      {
        path: "/",
        element: <AppLayout />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: "system", element: <SystemPage /> },
          {
            element: <PermissionRoute permission="users.read" />,
            children: [{ path: "users", element: <UsersPage /> }]
          },
          {
            element: <PermissionRoute permission="roles.read" />,
            children: [{ path: "roles", element: <RolesPage /> }]
          },
          {
            element: <PermissionRoute permission="audit.read" />,
            children: [{ path: "audit", element: <AuditLogPage /> }]
          }
        ]
      }
    ]
  }
]);

export function App(): React.JSX.Element {
  return <RouterProvider router={router} />;
}
