#!/usr/bin/env bash
set -euo pipefail

: "${PGHOST:=localhost}"
: "${PGDATABASE:=candidate_search_db}"
: "${PGUSER:=candidate_app}"
: "${PGPASSWORD:?Set PGPASSWORD before running this script}"

ROWS="${ROWS:-10000}"

if ! [[ "$ROWS" =~ ^[0-9]+$ ]] || (( ROWS < 1 )); then
    echo "ROWS must be a positive integer."
    exit 1
fi

echo "Inserting up to $ROWS synthetic records..."

psql -v ON_ERROR_STOP=1 <<SQL
INSERT INTO "Users"
("Name", "Email", "PasswordHash", "Age", "Gender",
 "Location", "Education", "TenantId", "CreatedAt", "LastLoginAt")
SELECT
    'Benchmark User ' || n,
    'benchmark_' || n || '@example.test',
    'benchmark_hash',
    18 + (n % 50)::integer,
    CASE WHEN n % 2 = 0 THEN 'Female' ELSE 'Male' END,
    CASE WHEN n % 3 = 0 THEN 'Kerala' ELSE 'India' END,
    CASE WHEN n % 2 = 0 THEN 'B.Tech' ELSE 'M.Tech' END,
    'benchmark-company',
    NOW() - (n || ' minutes')::interval,
    CASE WHEN n % 4 = 0 THEN NULL
         ELSE NOW() - (n || ' minutes')::interval END
FROM generate_series(1, $ROWS) AS n
ON CONFLICT ("Email") DO NOTHING;
SQL

echo
echo "Query execution plan:"
psql -v ON_ERROR_STOP=1 <<'SQL'
EXPLAIN (ANALYZE, BUFFERS)
SELECT "Id", "Name", "Email", "Age", "Location", "Education"
FROM "Users"
WHERE "TenantId" = 'benchmark-company'
  AND "Age" BETWEEN 20 AND 40
ORDER BY "CreatedAt" DESC
LIMIT 20 OFFSET 0;
SQL

echo
echo "Benchmark completed. Record the actual execution time above."
