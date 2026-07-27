#!/usr/bin/env bash
set -euo pipefail

ROOT="${1:-/opt/noviq/rtg}"
ARTIFACTS="${2:-./artifacts/publish/linux-x64}"

sudo useradd --system --home /opt/noviq --shell /usr/sbin/nologin noviq 2>/dev/null || true

sudo mkdir -p "$ROOT/api" "$ROOT/worker" /etc/noviq
sudo cp -a "$ARTIFACTS/api/." "$ROOT/api/"
sudo cp -a "$ARTIFACTS/worker/." "$ROOT/worker/"
sudo chown -R noviq:noviq /opt/noviq

sudo cp deployment/linux/systemd/noviq-rtg-api.service /etc/systemd/system/
sudo cp deployment/linux/systemd/noviq-rtg-worker.service /etc/systemd/system/
sudo cp deployment/linux/nginx/noviq-rtg.conf /etc/nginx/sites-available/noviq-rtg

sudo ln -sfn /etc/nginx/sites-available/noviq-rtg /etc/nginx/sites-enabled/noviq-rtg

sudo systemctl daemon-reload
sudo systemctl enable noviq-rtg-api noviq-rtg-worker
sudo systemctl restart noviq-rtg-api noviq-rtg-worker nginx
