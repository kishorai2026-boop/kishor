import { ApiError } from "@noviq/api-client";
import type { CreateRoleCommand, PagedResult, PermissionListItem, RoleDetails, RoleListItem } from "@noviq/rtg-contracts";
import { useCallback, useEffect, useMemo, useState, type FormEvent } from "react";
import { apiClient } from "../api/client";
import { useAuth } from "../auth/AuthContext";

const pageSize = 20;
function errorText(reason: unknown): string {
  if (reason instanceof ApiError) return reason.errorMessage ?? `Request failed (${reason.status}).`;
  return reason instanceof Error ? reason.message : "The operation failed.";
}

export function RolesPage(): React.JSX.Element {
  const { hasPermission } = useAuth();
  const canManage = hasPermission("roles.manage");
  const [result, setResult] = useState<PagedResult<RoleListItem> | null>(null);
  const [permissions, setPermissions] = useState<readonly PermissionListItem[]>([]);
  const [selected, setSelected] = useState<RoleDetails | null>(null);
  const [page, setPage] = useState(1);
  const [searchInput, setSearchInput] = useState("");
  const [search, setSearch] = useState("");
  const [includeInactive, setIncludeInactive] = useState(false);
  const [showCreate, setShowCreate] = useState(false);
  const [loading, setLoading] = useState(true);
  const [working, setWorking] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true); setError(null);
    try { setResult(await apiClient.getRoles({ page, pageSize, search, includeInactive })); }
    catch (reason) { setError(errorText(reason)); }
    finally { setLoading(false); }
  }, [page, search, includeInactive]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => { void apiClient.getPermissions().then(setPermissions).catch(() => setPermissions([])); }, []);

  function submitSearch(event: FormEvent<HTMLFormElement>): void { event.preventDefault(); setPage(1); setSearch(searchInput.trim()); }
  async function openRole(id: string): Promise<void> { setWorking(true); setError(null); try { setSelected(await apiClient.getRole(id)); } catch (r) { setError(errorText(r)); } finally { setWorking(false); } }
  async function mutate(action: () => Promise<RoleDetails>): Promise<void> { setWorking(true); setError(null); try { setSelected(await action()); await load(); } catch (r) { setError(errorText(r)); } finally { setWorking(false); } }

  return <section className="roles-page">
    <div className="page-heading"><div><h1>Role Management</h1><p className="muted">Manage roles, status and permission assignments.</p></div>{canManage && <button type="button" onClick={() => setShowCreate(true)}>Create role</button>}</div>
    <form className="roles-toolbar" onSubmit={submitSearch}><input aria-label="Search roles" placeholder="Search role name, display name or description" value={searchInput} onChange={(e) => setSearchInput(e.target.value)} /><button type="submit">Search</button><label className="checkbox-label"><input type="checkbox" checked={includeInactive} onChange={(e) => { setPage(1); setIncludeInactive(e.target.checked); }} />Include inactive</label></form>
    {error && <p className="error" role="alert">{error}</p>}{loading && <p>Loading roles…</p>}
    {!loading && result?.items.length === 0 && <div className="empty-state">No roles found.</div>}
    {!loading && result && result.items.length > 0 && <div className="table-shell"><table className="data-table"><thead><tr><th>Role</th><th>Status</th><th>Type</th><th>Permissions</th><th></th></tr></thead><tbody>{result.items.map((role) => <tr key={role.id}><td><strong>{role.displayName}</strong><div className="muted">{role.name}</div>{role.description && <div className="muted">{role.description}</div>}</td><td>{role.isActive ? "Active" : "Inactive"}</td><td>{role.isSystemRole ? "System role" : "Custom role"}</td><td>{role.permissionCount}</td><td><button className="secondary-button" type="button" onClick={() => void openRole(role.id)}>Manage</button></td></tr>)}</tbody></table></div>}
    <div className="pagination"><button className="secondary-button" disabled={page <= 1} type="button" onClick={() => setPage(v => v - 1)}>Previous</button><span>Page {result?.page ?? page} of {Math.max(result?.totalPages ?? 0, 1)}</span><button className="secondary-button" disabled={!result || page >= result.totalPages} type="button" onClick={() => setPage(v => v + 1)}>Next</button></div>
    {showCreate && <CreateRoleDialog permissions={permissions} onClose={() => setShowCreate(false)} onCreated={async role => { setShowCreate(false); setSelected(role); await load(); }} />}
    {selected && <RoleDialog role={selected} permissions={permissions} canManage={canManage} working={working} onClose={() => setSelected(null)} onMutate={mutate} />}
  </section>;
}

function CreateRoleDialog({ permissions, onClose, onCreated }: { readonly permissions: readonly PermissionListItem[]; readonly onClose: () => void; readonly onCreated: (role: RoleDetails) => Promise<void>; }): React.JSX.Element {
  const [form, setForm] = useState<CreateRoleCommand>({ name: "", displayName: "", description: null, permissionIds: [] });
  const [saving, setSaving] = useState(false); const [error, setError] = useState<string | null>(null);
  async function submit(event: FormEvent<HTMLFormElement>) { event.preventDefault(); setSaving(true); setError(null); try { await onCreated(await apiClient.createRole(form)); } catch (r) { setError(errorText(r)); } finally { setSaving(false); } }
  return <div className="dialog-backdrop"><form className="dialog-panel dialog-wide" onSubmit={e => void submit(e)}><div className="dialog-heading"><h2>Create role</h2><button className="secondary-button" type="button" onClick={onClose}>Close</button></div><label>Role name<input required value={form.name} onChange={e => setForm({ ...form, name: e.target.value })} /></label><label>Display name<input required value={form.displayName} onChange={e => setForm({ ...form, displayName: e.target.value })} /></label><label>Description<textarea value={form.description ?? ""} onChange={e => setForm({ ...form, description: e.target.value || null })} /></label><fieldset><legend>Permissions</legend><PermissionGrid permissions={permissions} assignedIds={new Set(form.permissionIds ?? [])} disabled={saving} onToggle={(id, assigned) => { const current=form.permissionIds ?? []; setForm({ ...form, permissionIds: assigned ? current.filter(x => x !== id) : [...current,id] }); }} /></fieldset>{error && <p className="error" role="alert">{error}</p>}<button disabled={saving} type="submit">{saving ? "Creating…" : "Create role"}</button></form></div>;
}

function RoleDialog({ role, permissions, canManage, working, onClose, onMutate }: { readonly role: RoleDetails; readonly permissions: readonly PermissionListItem[]; readonly canManage: boolean; readonly working: boolean; readonly onClose: () => void; readonly onMutate: (action: () => Promise<RoleDetails>) => Promise<void>; }): React.JSX.Element {
  const [displayName,setDisplayName]=useState(role.displayName); const [description,setDescription]=useState(role.description ?? ""); const assignedIds=useMemo(() => new Set(role.permissions.map(x=>x.id)),[role.permissions]);
  return <div className="dialog-backdrop"><div className="dialog-panel dialog-wide"><div className="dialog-heading"><div><h2>{role.displayName}</h2><p className="muted">{role.name}</p></div><button className="secondary-button" type="button" onClick={onClose}>Close</button></div><div className="detail-grid"><span>Status</span><strong>{role.isActive ? "Active" : "Inactive"}</strong><span>Type</span><strong>{role.isSystemRole ? "System role" : "Custom role"}</strong><span>Permissions</span><strong>{role.permissions.length}</strong></div>{canManage && <><section className="form-section"><h3>Role details</h3><label>Display name<input value={displayName} onChange={e=>setDisplayName(e.target.value)} /></label><label>Description<textarea value={description} onChange={e=>setDescription(e.target.value)} /></label><button disabled={working} type="button" onClick={() => void onMutate(() => apiClient.updateRole(role.id,{displayName,description:description||null}))}>Save role</button></section><section className="form-section"><h3>Role state</h3>{role.isSystemRole && <p className="muted">System roles cannot be deactivated, and their permissions cannot be removed.</p>}<button className="secondary-button" disabled={working || role.isSystemRole} type="button" onClick={() => void onMutate(() => role.isActive ? apiClient.deactivateRole(role.id) : apiClient.activateRole(role.id))}>{role.isActive ? "Deactivate" : "Activate"}</button></section><section className="form-section"><h3>Permissions</h3><PermissionGrid permissions={permissions} assignedIds={assignedIds} disabled={working} preventRemoval={role.isSystemRole} onToggle={(id,assigned) => void onMutate(() => assigned ? apiClient.removeRolePermission(role.id,id) : apiClient.assignRolePermission(role.id,id))} /></section></>}</div></div>;
}

function PermissionGrid({ permissions, assignedIds, disabled, preventRemoval=false, onToggle }: { readonly permissions: readonly PermissionListItem[]; readonly assignedIds: ReadonlySet<string>; readonly disabled: boolean; readonly preventRemoval?: boolean; readonly onToggle: (permissionId: string, assigned: boolean) => void; }): React.JSX.Element {
  return <div className="permission-grid">{permissions.map(p => { const assigned=assignedIds.has(p.id); return <label className="permission-option" key={p.id} title={p.description ?? undefined}><input type="checkbox" checked={assigned} disabled={disabled || (preventRemoval && assigned)} onChange={() => onToggle(p.id,assigned)} /><span><strong>{p.displayName}</strong><small>{p.name}</small></span></label>; })}</div>;
}
