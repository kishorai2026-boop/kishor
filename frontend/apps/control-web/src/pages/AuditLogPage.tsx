import type { AuditEventListItem, PagedResult } from "@noviq/rtg-contracts";
import { useCallback, useEffect, useState, type FormEvent } from "react";
import { apiClient } from "../api/client";

const pageSize = 25;

export function AuditLogPage(): React.JSX.Element {
  const [result, setResult] = useState<PagedResult<AuditEventListItem> | null>(null);
  const [page, setPage] = useState(1);
  const [eventType, setEventType] = useState("");
  const [entityType, setEntityType] = useState("");
  const [correlationId, setCorrelationId] = useState("");
  const [fromLocal, setFromLocal] = useState("");
  const [toLocal, setToLocal] = useState("");
  const [applied, setApplied] = useState({ eventType: "", entityType: "", correlationId: "", fromLocal: "", toLocal: "" });
  const [selected, setSelected] = useState<AuditEventListItem | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setResult(await apiClient.getAuditEvents({
        page,
        pageSize,
        eventType: applied.eventType || undefined,
        entityType: applied.entityType || undefined,
        correlationId: applied.correlationId || undefined,
        occurredFromUtc: applied.fromLocal ? new Date(applied.fromLocal).toISOString() : undefined,
        occurredToUtc: applied.toLocal ? new Date(applied.toLocal).toISOString() : undefined
      }));
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Unable to load audit events.");
    } finally {
      setLoading(false);
    }
  }, [page, applied]);

  useEffect(() => { void load(); }, [load]);

  function submit(event: FormEvent<HTMLFormElement>): void {
    event.preventDefault();
    setPage(1);
    setApplied({ eventType, entityType, correlationId, fromLocal, toLocal });
  }

  return (
    <section className="audit-page">
      <div className="page-heading">
        <div>
          <h1>Audit Log</h1>
          <p className="muted">Review security, configuration and operational events.</p>
        </div>
      </div>

      <form className="audit-filters" onSubmit={submit}>
        <label>Event type<input value={eventType} onChange={(e) => setEventType(e.target.value)} /></label>
        <label>Entity type<input value={entityType} onChange={(e) => setEntityType(e.target.value)} /></label>
        <label>Correlation ID<input value={correlationId} onChange={(e) => setCorrelationId(e.target.value)} /></label>
        <label>From<input type="datetime-local" value={fromLocal} onChange={(e) => setFromLocal(e.target.value)} /></label>
        <label>To<input type="datetime-local" value={toLocal} onChange={(e) => setToLocal(e.target.value)} /></label>
        <div className="audit-filter-actions">
          <button type="submit">Apply filters</button>
          <button className="secondary-button" type="button" onClick={() => {
            setEventType(""); setEntityType(""); setCorrelationId(""); setFromLocal(""); setToLocal("");
            setApplied({ eventType: "", entityType: "", correlationId: "", fromLocal: "", toLocal: "" });
            setPage(1);
          }}>Clear</button>
        </div>
      </form>

      {error && <p className="error">{error}</p>}
      {loading && <p>Loading audit events…</p>}
      {!loading && result?.items.length === 0 && <div className="empty-state">No audit events found.</div>}

      {!loading && result && result.items.length > 0 && (
        <div className="table-shell">
          <table className="data-table">
            <thead><tr><th>Occurred</th><th>Event</th><th>Entity</th><th>Actor</th><th>Correlation</th><th>Source IP</th><th></th></tr></thead>
            <tbody>{result.items.map((item) => (
              <tr key={item.id}>
                <td>{new Date(item.occurredAtUtc).toLocaleString()}</td>
                <td><code>{item.eventType}</code></td>
                <td><strong>{item.entityType}</strong><div className="muted audit-id">{item.entityId ?? "—"}</div></td>
                <td>{item.actorName ?? "System"}<div className="muted audit-id">{item.actorUserId ?? "—"}</div></td>
                <td className="audit-id">{item.correlationId}</td>
                <td>{item.sourceIpAddress ?? "—"}</td>
                <td><button className="secondary-button" type="button" onClick={() => setSelected(item)}>Details</button></td>
              </tr>
            ))}</tbody>
          </table>
        </div>
      )}

      <div className="pagination">
        <button className="secondary-button" disabled={page <= 1} type="button" onClick={() => setPage((v) => v - 1)}>Previous</button>
        <span>Page {result?.page ?? page} of {Math.max(result?.totalPages ?? 0, 1)}</span>
        <button className="secondary-button" disabled={!result || page >= result.totalPages} type="button" onClick={() => setPage((v) => v + 1)}>Next</button>
      </div>

      {selected && (
        <div className="dialog-backdrop">
          <div className="dialog-panel audit-dialog">
            <div className="dialog-heading">
              <div><h2>{selected.eventType}</h2><p className="muted">{new Date(selected.occurredAtUtc).toLocaleString()}</p></div>
              <button className="secondary-button" type="button" onClick={() => setSelected(null)}>Close</button>
            </div>
            <div className="detail-grid">
              <span>Entity</span><strong>{selected.entityType}</strong>
              <span>Entity ID</span><code>{selected.entityId ?? "—"}</code>
              <span>Actor</span><strong>{selected.actorName ?? "System"}</strong>
              <span>Correlation ID</span><code>{selected.correlationId}</code>
              <span>Source IP</span><code>{selected.sourceIpAddress ?? "—"}</code>
            </div>
            <section className="audit-data-section">
              <h3>Event data</h3>
              <pre>{(() => { try { return JSON.stringify(JSON.parse(selected.dataJson), null, 2); } catch { return selected.dataJson; } })()}</pre>
            </section>
          </div>
        </div>
      )}
    </section>
  );
}
