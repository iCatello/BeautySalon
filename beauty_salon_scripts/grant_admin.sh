#!/usr/bin/env bash
# Concede il ruolo Admin a un account Google (lo crea se manca). Equivalente di grant_admin.ps1.
# Uso: ./grant_admin.sh mia.email@gmail.com [nome-container]
set -euo pipefail
EMAIL="${1:?Uso: ./grant_admin.sh email@dominio.it [container]}"
EMAIL="$(echo "$EMAIL" | xargs)"   # toglie gli spazi attorno
CONTAINER="${2:-beauty-salon-db}"
DIR="$(cd "$(dirname "$0")" && pwd)"
[[ "$EMAIL" =~ ^[^@[:space:]]+@[^@[:space:]]+\.[^@[:space:]]+$ ]] || { echo "[ERRORE] Email non valida"; exit 1; }
ENGINE="$(command -v podman || command -v docker || true)"
[[ -n "$ENGINE" ]] || { echo "[ERRORE] podman/docker non trovati"; exit 1; }
"$ENGINE" exec -i "$CONTAINER" psql -U salon_user -d salon_db -v "email=$EMAIL" -f - < "$DIR/sql/grant_admin.sql"
echo "[OK] Esci e rientra nell'app con l'account Google $EMAIL per ottenere i permessi."
