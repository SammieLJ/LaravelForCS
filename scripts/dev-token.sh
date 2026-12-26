#!/usr/bin/env bash
# Prints a one-hour token for LOCAL DEVELOPMENT. Real applications get tokens from an identity provider.
# With --project the signing key is read from that project's user secrets; otherwise from
# Authentication__Jwt__SigningKey.
# Usage: scripts/dev-token.sh [--project <dir>] <issuer-and-audience> [permission ...]
set -euo pipefail
usage="Usage: dev-token.sh [--project <dir>] <issuer-and-audience> [permission ...]"
project=""
if [ "${1:-}" = "--project" ]; then
  project="${2:?$usage}"
  shift 2
fi
issuer="${1:?$usage}"
shift
if [ -n "$project" ]; then
  key=$(dotnet user-secrets list --project "$project" | tr -d '\r' | sed -n 's/^Authentication:Jwt:SigningKey = //p')
  : "${key:?No Authentication:Jwt:SigningKey in the user secrets of $project}"
else
  key="${Authentication__Jwt__SigningKey:?Use --project <dir>, or set Authentication__Jwt__SigningKey to the key the application uses}"
fi
permissions=""
for permission in "$@"; do
  permissions="${permissions:+$permissions,}\"$permission\""
done
b64() { openssl base64 -A | tr '+/' '-_' | tr -d '='; }
header=$(printf '{"alg":"HS256","typ":"JWT"}' | b64)
payload=$(printf '{"iss":"%s","aud":"%s","sub":"dev","exp":%s,"permission":[%s]}' \
  "$issuer" "$issuer" "$(($(date +%s) + 3600))" "$permissions" | b64)
signature=$(printf '%s.%s' "$header" "$payload" | openssl dgst -sha256 -hmac "$key" -binary | b64)
printf '%s.%s.%s\n' "$header" "$payload" "$signature"
