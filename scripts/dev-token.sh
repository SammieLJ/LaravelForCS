#!/usr/bin/env bash
# Prints a one-hour token for LOCAL DEVELOPMENT, signed with the key in Authentication__Jwt__SigningKey.
# Real applications get tokens from an identity provider.
# Usage: scripts/dev-token.sh <issuer-and-audience> [permission ...]
set -euo pipefail
issuer="${1:?Usage: dev-token.sh <issuer-and-audience> [permission ...]}"
shift
key="${Authentication__Jwt__SigningKey:?Set Authentication__Jwt__SigningKey to the key the application uses}"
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
