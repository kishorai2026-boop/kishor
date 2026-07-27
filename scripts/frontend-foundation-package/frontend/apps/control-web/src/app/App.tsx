import {
  createBrowserRouter,
  RouterProvider
} from "react-router-dom";
import { AppLayout } from "../layouts/AppLayout";
import { DashboardPage } from "../pages/DashboardPage";
import { SystemPage } from "../pages/SystemPage";

const router = createBrowserRouter([
  {
    path: "/",
    element: <AppLayout />,
    children: [
      {
        index: true,
        element: <DashboardPage />
      },
      {
        path: "system",
        element: <SystemPage />
      }
    ]
  }
]);

export function App(): React.JSX.Element {
  return <RouterProvider router={router} />;
}
