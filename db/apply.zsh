#!/bin/zsh
set -euo pipefail

if (( $# != 1 )) || [[ "$1" != "lms_dev" && "$1" != "lms_test" ]]; then
  print -u2 -r -- "usage: db/apply.zsh lms_dev|lms_test (no other database is allowed)"
  exit 2
fi

database="$1"
MIGRATIONS="${0:A:h}/migrations"

for file in "${MIGRATIONS}"/[0-9][0-9][0-9][0-9]_*.sql; do
  print -r -- "applying ${file:t} to ${database}"
  docker exec -i xl-postgres psql -U xl -d "${database}" -q -v ON_ERROR_STOP=1 -f - < "${file}"
done
