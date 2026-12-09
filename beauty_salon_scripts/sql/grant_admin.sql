-- ============================================================================
-- Concede il ruolo ADMIN (globale) a un account, creandolo se non esiste.
-- Idempotente: si puo' rilanciare senza effetti collaterali.
--
-- Uso (psql):  psql -v email="mia.email@gmail.com" -f grant_admin.sql
-- L'email deve essere quella dell'account GOOGLE con cui si fa il login.
-- ============================================================================
\set ON_ERROR_STOP on

\if :{?email}
\else
  \echo 'ERRORE: passa l''email con  -v email=indirizzo@dominio.it'
  DO $$ BEGIN RAISE EXCEPTION 'Parametro email mancante'; END $$;
\endif

SELECT lower(trim(:'email')) AS admin_email \gset

BEGIN;

-- 1. Crea l'utente se manca
INSERT INTO users (id, email, first_name, last_name, is_active, created_at_utc)
SELECT gen_random_uuid(), :'admin_email', '', '', true, now()
WHERE NOT EXISTS (SELECT 1 FROM users WHERE lower(email) = :'admin_email');

-- 2. Se esisteva ma era disattivato, lo riattiva
UPDATE users SET is_active = true, updated_at_utc = now()
WHERE lower(email) = :'admin_email' AND is_active = false;

-- 3. Assegna il ruolo Admin globale (salon_id NULL) se non gia' presente
INSERT INTO user_roles (id, user_id, role_id, salon_id, created_at_utc)
SELECT gen_random_uuid(), u.id, r.id, NULL, now()
FROM users u
JOIN roles r ON r.name = 'Admin'
WHERE lower(u.email) = :'admin_email'
  AND NOT EXISTS (
        SELECT 1 FROM user_roles ur
        WHERE ur.user_id = u.id AND ur.role_id = r.id AND ur.salon_id IS NULL);

COMMIT;

-- Verifica
SELECT u.email, u.is_active, string_agg(r.name, ', ') AS ruoli
FROM users u
LEFT JOIN user_roles ur ON ur.user_id = u.id
LEFT JOIN roles r ON r.id = ur.role_id
WHERE lower(u.email) = :'admin_email'
GROUP BY u.email, u.is_active;
