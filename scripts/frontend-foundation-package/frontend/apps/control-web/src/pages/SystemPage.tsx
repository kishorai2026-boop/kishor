import type {
  HealthResponse,
  SystemInfo
} from "@noviq/rtg-contracts";
import {
  useEffect,
  useState
} from "react";
import { apiClient } from "../api/client";

export function SystemPage(): React.JSX.Element {
  const [info, setInfo] =
    useState<SystemInfo | null>(null);

  const [health, setHealth] =
    useState<HealthResponse | null>(null);

  const [error, setError] =
    useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    setError(null);

    Promise.all([
      apiClient.getSystemInfo(
        controller.signal
      ),
      apiClient.getReadyHealth(
        controller.signal
      )
    ])
      .then(([systemInfo, readyHealth]) => {
        if (controller.signal.aborted) {
          return;
        }

        setInfo(systemInfo);
        setHealth(readyHealth);
        setError(null);
      })
      .catch((reason: unknown) => {
        if (controller.signal.aborted) {
          return;
        }

        if (
          reason instanceof DOMException &&
          reason.name === "AbortError"
        ) {
          return;
        }

        setError(
          reason instanceof Error
            ? reason.message
            : "Unable to load system status."
        );
      });

    return () => {
      controller.abort();
    };
  }, []);

  return (
    <section>
      <h1>System Status</h1>

      {error && (
        <p className="error">
          {error}
        </p>
      )}

      <div className="card-grid">
        <article className="card">
          <h2>API</h2>

          <p>
            Status:
            {" "}
            {health?.status ?? "Loading"}
          </p>

          <p>
            Version:
            {" "}
            {info?.version ?? "Loading"}
          </p>

          <p>
            Environment:
            {" "}
            {info?.environment ?? "Loading"}
          </p>
        </article>

        {health?.checks.map((check) => (
          <article
            className="card"
            key={check.name}
          >
            <h2>{check.name}</h2>

            <p>
              Status:
              {" "}
              {check.status}
            </p>

            {check.description && (
              <p>{check.description}</p>
            )}
          </article>
        ))}
      </div>
    </section>
  );
}