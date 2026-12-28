#!/usr/bin/env bash
# Collectbl: reading photos with Gemini, with the key Kardia already uses.
#
#   sudo bash /opt/docker/apps/Collectbl/deploy/gemini-from-kardia.sh
#
# On Atlas each stack has its own docker-compose.yml and stack.env in /opt/docker/stacks/<app>. This copies Kardia's
# KARDIA_AI_API_KEY into Collectbl's stack.env as COLLECTBL_AI_API_KEY and passes it to the WebApi in Collectbl's
# compose. It never prints the key, keeps a copy of both files, and puts them back when the compose doesn't check out.
# Running it again is fine. Afterwards, update Collectbl as usual.
set -euo pipefail

STACKS="${STACKS:-/opt/docker/stacks}"
APPS="${APPS:-/opt/docker/apps}"
ENV_FILE="$STACKS/collectbl/stack.env"
COMPOSE="$STACKS/collectbl/docker-compose.yml"

say() { printf '%s\n' "$*"; }
die() { say "ERROR: $*" >&2; exit 1; }

[ -f "$ENV_FILE" ] || die "there's no $ENV_FILE"
[ -f "$COMPOSE" ] || die "there's no $COMPOSE"

# The value of a variable in an env file, without its quotes.
value() { sed -n "s/^[[:space:]]*$1[[:space:]]*=[[:space:]]*//p" "$2" | tail -n 1 | sed -e 's/\r$//' -e "s/^'\(.*\)'\$/\1/" -e 's/^"\(.*\)"$/\1/'; }

KEY=""
for file in "$STACKS/kardia/stack.env" "$STACKS/kardia/.env" "$APPS/Kardia/.env"; do
    [ -f "$file" ] || continue
    KEY="$(value KARDIA_AI_API_KEY "$file")"
    [ -n "$KEY" ] && { say "Found Kardia's key in $file"; break; }
done
[ -n "$KEY" ] || die "Kardia has no KARDIA_AI_API_KEY in $STACKS/kardia. Put COLLECTBL_AI_API_KEY in $ENV_FILE by hand."
case "$KEY" in sk-*) die "Kardia's key isn't a Gemini one. Get one at https://aistudio.google.com/apikey and put it in $ENV_FILE as COLLECTBL_AI_API_KEY." ;; esac

STAMP="$(date +%Y%m%d-%H%M%S)"
cp -p "$ENV_FILE" "$ENV_FILE.$STAMP.bak"
cp -p "$COMPOSE" "$COMPOSE.$STAMP.bak"
put_back() { cat "$ENV_FILE.$STAMP.bak" > "$ENV_FILE"; cat "$COMPOSE.$STAMP.bak" > "$COMPOSE"; }

# The key: the old line goes, the new one is added at the end (written in place, so owner and permissions stay).
REST="$(grep -v '^[[:space:]]*COLLECTBL_AI_API_KEY[[:space:]]*=' "$ENV_FILE" || true)"
{ printf '%s\n' "$REST"; printf 'COLLECTBL_AI_API_KEY=%s\n' "$KEY"; } > "$ENV_FILE"
say "COLLECTBL_AI_API_KEY is in $ENV_FILE"

# The compose: the variable goes to the WebApi, right after its eBay keys, written the way the others are.
if grep -q 'Collectbl__AiApiKey' "$COMPOSE"; then
    say "The compose passes it to the WebApi already"
else
    NEW="$(awk '
        { print }
        !done && /Collectbl__EbayClientSecret/ {
            line = $0
            match(line, /^[[:space:]]*(-[[:space:]]*)?/)
            lead = substr(line, 1, RLENGTH)
            if (lead ~ /-/) print lead "Collectbl__AiApiKey=${COLLECTBL_AI_API_KEY:-}"
            else print lead "Collectbl__AiApiKey: ${COLLECTBL_AI_API_KEY:-}"
            done = 1
        }' "$COMPOSE")"
    printf '%s\n' "$NEW" > "$COMPOSE"
    grep -q 'Collectbl__AiApiKey' "$COMPOSE" || { put_back; die "couldn't find where the WebApi's settings are in $COMPOSE. Nothing changed."; }
    say "The compose passes it to the WebApi now"
fi

if command -v docker >/dev/null 2>&1; then
    docker compose -p collectbl --env-file "$ENV_FILE" -f "$COMPOSE" config -q || { put_back; die "the compose doesn't check out. Nothing changed."; }
fi

chmod 600 "$ENV_FILE.$STAMP.bak"
say "Done. Now update Collectbl:  sudo bash $STACKS/atualizar-app.sh collectbl"
