# Noviq RTG Production Logging

Adds structured Serilog logging to API and Worker.

## Features

- console + asynchronous rolling file sinks
- daily rotation and size rollover
- retention and file-size configuration
- correlation ID and authenticated user enrichment
- machine, process, thread, environment and version enrichment
- global exception handling
- structured HTTP completion logs
- security response headers
- startup/shutdown/fatal logs
- reduced worker heartbeat noise

## Install

Extract to:

```text
C:\NoviqRTG\scripts\production-logging
```

Then run:

```powershell
powershell -ExecutionPolicy Bypass -File `
  .\scripts\production-logging\Create-ProductionLogging.ps1 `
  -RepositoryRoot C:\NoviqRTG
```

Default log directory:

```text
%LOCALAPPDATA%\NOVIQ\NoviqRtg\Logs
```
