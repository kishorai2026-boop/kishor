# Health Monitoring

Endpoints:

```text
GET /health/live
GET /health/ready
GET /health/database
GET /api/system/info
GET /api/system/diagnostics
```

`/api/system/diagnostics` requires authentication.

The Worker writes an atomic heartbeat snapshot to:

```text
%LOCALAPPDATA%\NOVIQ\NoviqRtg\Health\worker-heartbeat.json
```

Override with:

```text
WorkerHealth__HeartbeatFilePath
```

Smoke test:

```powershell
.\scripts\health-monitoring\Test-HealthEndpoints.ps1
```
