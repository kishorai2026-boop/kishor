import type {
  PagedResult,
  RoleListItem,
  UserDetails,
  UserListItem
} from "@noviq/rtg-contracts";
import { useCallback, useEffect, useState, type FormEvent } from "react";
import { apiClient } from "../api/client";
import { useAuth } from "../auth/AuthContext";

const pageSize = 20;

export function UsersPage(): React.JSX.Element {
  const { hasPermission } = useAuth();
  const canManage = hasPermission("users.manage");

  const [result, setResult] = useState<PagedResult<UserListItem> | null>(null);
  const [roles, setRoles] = useState<readonly RoleListItem[]>([]);
  const [selected, setSelected] = useState<UserDetails | null>(null);
  const [page, setPage] = useState(1);
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [includeInactive, setIncludeInactive] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setResult(await apiClient.getUsers({
        page,
        pageSize,
        search,
        includeInactive
      }));
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Unable to load users.");
    } finally {
      setLoading(false);
    }
  }, [page, search, includeInactive]);

  useEffect(() => { void load(); }, [load]);

  useEffect(() => {
    void apiClient.getRoles()
      .then((value) => setRoles(value.items))
      .catch(() => setRoles([]));
  }, []);

  function submitSearch(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    setPage(1);
    setSearch(searchInput.trim());
  }

  async function openUser(id: string): Promise<void> {
    try {
      setSelected(await apiClient.getUser(id));
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Unable to load user.");
    }
  }

  async function refreshSelected(action: () => Promise<UserDetails>): Promise<void> {
    try {
      setSelected(await action());
      await load();
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Operation failed.");
    }
  }

  return (
    <section className="users-page">
      <div className="page-heading">
        <div>
          <h1>User Management</h1>
          <p className="muted">Search, inspect and administer user accounts.</p>
        </div>
      </div>

      <form className="users-toolbar" onSubmit={submitSearch}>
        <input
          aria-label="Search users"
          placeholder="Search username, display name or email"
          value={searchInput}
          onChange={(event) => setSearchInput(event.target.value)}
        />
        <button type="submit">Search</button>
        <label className="checkbox-label">
          <input
            type="checkbox"
            checked={includeInactive}
            onChange={(event) => {
              setPage(1);
              setIncludeInactive(event.target.checked);
            }}
          />
          Include inactive
        </label>
      </form>

      {error && <p className="error">{error}</p>}
      {loading && <p>Loading users…</p>}

      {!loading && result?.items.length === 0 && (
        <div className="empty-state">No users found.</div>
      )}

      {!loading && result && result.items.length > 0 && (
        <div className="table-shell">
          <table className="data-table">
            <thead>
              <tr>
                <th>User</th>
                <th>Email</th>
                <th>Status</th>
                <th>Roles</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {result.items.map((user) => (
                <tr key={user.id}>
                  <td>
                    <strong>{user.displayName}</strong>
                    <div className="muted">@{user.userName}</div>
                  </td>
                  <td>{user.email ?? "—"}</td>
                  <td>
                    {user.isActive ? "Active" : "Inactive"}
                    {user.isLocked ? " / Locked" : ""}
                  </td>
                  <td>{user.roles.join(", ") || "—"}</td>
                  <td>
                    <button
                      className="secondary-button"
                      type="button"
                      onClick={() => void openUser(user.id)}
                    >
                      Manage
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <div className="pagination">
        <button
          className="secondary-button"
          disabled={page <= 1}
          type="button"
          onClick={() => setPage((value) => value - 1)}
        >
          Previous
        </button>
        <span>Page {result?.page ?? page} of {Math.max(result?.totalPages ?? 0, 1)}</span>
        <button
          className="secondary-button"
          disabled={!result || page >= result.totalPages}
          type="button"
          onClick={() => setPage((value) => value + 1)}
        >
          Next
        </button>
      </div>

      {selected && (
        <UserDialog
          user={selected}
          roles={roles}
          canManage={canManage}
          onClose={() => setSelected(null)}
          onMutate={refreshSelected}
        />
      )}
    </section>
  );
}

function UserDialog(props: {
  readonly user: UserDetails;
  readonly roles: readonly RoleListItem[];
  readonly canManage: boolean;
  readonly onClose: () => void;
  readonly onMutate: (action: () => Promise<UserDetails>) => Promise<void>;
}): React.JSX.Element {
  const { user, roles, canManage, onClose, onMutate } = props;
  const [displayName, setDisplayName] = useState(user.displayName);
  const [email, setEmail] = useState(user.email ?? "");
  const [password, setPassword] = useState("");

  return (
    <div className="dialog-backdrop">
      <div className="dialog-panel">
        <div className="dialog-heading">
          <div>
            <h2>{user.displayName}</h2>
            <p className="muted">@{user.userName}</p>
          </div>
          <button className="secondary-button" type="button" onClick={onClose}>Close</button>
        </div>

        <p>Status: {user.isActive ? "Active" : "Inactive"}</p>
        <p>Failed logins: {user.failedLoginCount}</p>

        {canManage && (
          <>
            <label>Display name<input value={displayName} onChange={(event) => setDisplayName(event.target.value)} /></label>
            <label>Email<input value={email} onChange={(event) => setEmail(event.target.value)} /></label>
            <button type="button" onClick={() => void onMutate(() =>
              apiClient.updateUser(user.id, { displayName, email: email || null })
            )}>Save profile</button>

            <div className="button-row">
              <button className="secondary-button" type="button" onClick={() => void onMutate(() =>
                user.isActive
                  ? apiClient.deactivateUser(user.id)
                  : apiClient.activateUser(user.id)
              )}>
                {user.isActive ? "Deactivate" : "Activate"}
              </button>
              <button className="secondary-button" type="button" onClick={() => void onMutate(() =>
                apiClient.unlockUser(user.id)
              )}>Unlock</button>
            </div>

            <label>New password<input minLength={12} type="password" value={password} onChange={(event) => setPassword(event.target.value)} /></label>
            <button disabled={password.length < 12} type="button" onClick={() => void onMutate(() =>
              apiClient.resetUserPassword(user.id, {
                password,
                mustChangePassword: true
              })
            )}>Reset password</button>

            <fieldset>
              <legend>Roles</legend>
              {roles.map((role) => {
                const assigned = user.roles.includes(role.name);
                return (
                  <label className="checkbox-label" key={role.id}>
                    <input
                      type="checkbox"
                      checked={assigned}
                      onChange={() => void onMutate(() =>
                        assigned
                          ? apiClient.removeUserRole(user.id, role.id)
                          : apiClient.assignUserRole(user.id, role.id)
                      )}
                    />
                    {role.displayName}
                  </label>
                );
              })}
            </fieldset>
          </>
        )}
      </div>
    </div>
  );
}
