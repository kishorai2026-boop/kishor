import React from "react";
import ReactDOM from "react-dom/client";
import { App } from "./app/App";
import { AuthProvider } from "./auth/AuthContext";
import "./styles/global.css";
import "./styles/user-management.css";
import "./styles/role-management.css";
import "./styles/audit-log.css";

const root = document.getElementById("root");

if (!root) {
  throw new Error(
    "The root element was not found."
  );
}

ReactDOM.createRoot(root).render(
  <React.StrictMode>
    <AuthProvider>
      <App />
    </AuthProvider>
  </React.StrictMode>
);
