#!/usr/bin/env bash
# Genera il file .env (root del progetto) con segreti casuali. Equivalente di init_env.ps1.
# Uso: ./init_env.sh mia.email@gmail.com [--force]
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
ENV_FILE="$ROOT/.env"
ADMIN_EMAIL="${1:-}"

if [[ -f "$ENV_FILE" && "${2:-}" != "--force" ]]; then
  echo "[INFO] .env esiste gia': nessuna modifica (usa --force per rigenerarlo)."; exit 0
fi
if [[ -z "$ADMIN_EMAIL" ]]; then read -rp "Email dell'account Google del primo amministratore: " ADMIN_EMAIL; fi
ADMIN_EMAIL="$(echo "$ADMIN_EMAIL" | xargs)"
if [[ ! "$ADMIN_EMAIL" =~ ^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$ ]]; then echo "[ERRORE] Email non valida: $ADMIN_EMAIL"; exit 1; fi

rand() { LC_ALL=C tr -dc 'A-Za-z0-9' < /dev/urandom | head -c "$1"; }
umask 077
cat > "$ENV_FILE" <<EOT
# Generato da init_env.sh - NON committare questo file
POSTGRES_PASSWORD=$(rand 32)
JWT_SECRET=$(rand 64)
ADMIN_EMAIL=$(echo "$ADMIN_EMAIL" | tr '[:upper:]' '[:lower:]' | xargs)
FRONTEND_URL=http://localhost:3000
ASPNETCORE_ENVIRONMENT=Development
EOT
echo "[OK] Creato $ENV_FILE"
