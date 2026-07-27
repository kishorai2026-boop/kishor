# Noviq RTG Deployment Foundation

Primary production target:

- Windows Server
- IIS for API
- Windows Service for Worker
- Microsoft SQL Server

Secondary target:

- Linux
- Nginx
- systemd
- Microsoft SQL Server

Container target:

- Docker Compose
- API, Worker, SQL Server

Secrets must be supplied using environment variables or a secure secret store.
Do not put production database passwords, JWT signing keys, or license private keys
inside repository configuration files.
