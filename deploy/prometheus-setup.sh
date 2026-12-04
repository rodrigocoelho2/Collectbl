#!/bin/bash
# Collectbl on Prometheus, from a fresh clone to a running Portainer stack:
#   .env (secrets generated, sa taken from shared-sql) → build on the NAS → apps.py → Portainer stack →
#   checks (database, collectbl login, website) → Homepage card.
# Safe to run again: what's already done is kept (the .env, the apps.py line, the Homepage card).
#
#   sudo bash /volume1/docker/apps/Collectbl/deploy/prometheus-setup.sh
# The folders are found from where the clone is (…/docker/apps/Collectbl, or …/docker/self-hosted/Collectbl on an older
# layout), so the script works on /volume1 as well as /volume3.
set -u
APP=$(cd "$(dirname "$0")/.." && pwd)
SELF=$(dirname "$APP")
ROOT=$(dirname "$SELF")
SHARED=$SELF/shared-sql/.env
APPS_PY=$ROOT/_scripts/apps/apps.py
APPS_SH=$ROOT/_scripts/apps/apps.sh
HOMEPAGE=$ROOT/dashboard/homepage
[ -d "$HOMEPAGE" ] || HOMEPAGE=$ROOT/homepage
PORT=5102

ok()   { echo "   OK  $*"; }
fail() { echo "   !!! $*"; exit 1; }
step() { echo; echo "== $*"; }

[ "$(id -u)" = 0 ] || fail "corre com sudo: sudo bash $0"
cd "$APP" || fail "não encontro $APP (faz primeiro o git clone)"

step "código"
# No NAS o git corre num contentor (alpine/git) quando não está instalado.
if command -v git >/dev/null 2>&1; then
  git -c safe.directory="$APP" pull --ff-only 2>&1 | sed 's/^/   /'
else
  docker run --rm -v "$APP:/git" -w /git alpine/git -c safe.directory=/git pull --ff-only 2>&1 | sed 's/^/   /'
fi

step ".env"
[ -f "$SHARED" ] || fail "não encontro $SHARED"
gen() { echo "Aa1$(LC_ALL=C tr -dc 'A-Za-z0-9' </dev/urandom | head -c 24)"; }
get() { grep -m1 "^$1=" "$2" 2>/dev/null | cut -d= -f2- | sed "s/^['\"]//; s/['\"]$//"; }
SA=$(get SQL_SA_PASSWORD "$SHARED")
[ -n "$SA" ] || fail "o $SHARED não tem SQL_SA_PASSWORD"

# A password própria do login collectbl fica também no .env do shared-sql, como a das outras apps.
APP_PW=$(get COLLECTBL_DB_PASSWORD "$SHARED")
if [ -z "$APP_PW" ]; then
  APP_PW=$(get SQL_APP_PASSWORD .env)
  [ -n "$APP_PW" ] || APP_PW=$(gen)
  printf '\nCOLLECTBL_DB_PASSWORD=%s\n' "$APP_PW" >> "$SHARED"
  ok "COLLECTBL_DB_PASSWORD acrescentada a $SHARED"
fi

if [ -f .env ]; then
  ok ".env já existe: fica como está (só acerto o sa e a password do collectbl)"
  sed -i "s|^SQL_SA_PASSWORD=.*|SQL_SA_PASSWORD=$SA|; s|^SQL_APP_PASSWORD=.*|SQL_APP_PASSWORD=$APP_PW|" .env
else
  cat > .env <<EOF
# Collectbl — gerado por deploy/prometheus-setup.sh. Guarda estes valores no Vaultwarden.
SQL_SA_PASSWORD=$SA
SQL_APP_PASSWORD=$APP_PW
COLLECTBL_API_KEY=$(gen)
COLLECTBL_SETUP_KEY=$(gen)

# IGDB (https://dev.twitch.tv/console/apps): o mesmo Client ID e Client Secret do Ludex servem. Cola-os aqui e corre
#   sudo bash $APPS_SH atualizar collectbl
IGDB_CLIENT_ID=$(get IGDB_CLIENT_ID "$SELF/Ludex/.env")
IGDB_CLIENT_SECRET=$(get IGDB_CLIENT_SECRET "$SELF/Ludex/.env")

# eBay (https://developer.ebay.com → Application Keys → Production): App ID e Cert ID, para o guia de preços.
EBAY_CLIENT_ID=
EBAY_CLIENT_SECRET=

# Discord: a mesma aplicação do Ludex. Acrescenta o redirect do Collectbl no Discord Developer Portal → OAuth2.
DISCORD_CLIENT_ID=$(get DISCORD_CLIENT_ID "$SELF/Ludex/.env")
DISCORD_CLIENT_SECRET=$(get DISCORD_CLIENT_SECRET "$SELF/Ludex/.env")
EOF
  ok ".env criado"
fi
chmod 600 .env

step "porta $PORT"
if ss -ltn 2>/dev/null | grep -q ":$PORT " && ! docker ps --format '{{.Names}}' | grep -q '^collectbl-website$'; then
  fail "a porta $PORT já está ocupada: acrescenta COLLECTBL_PORT=<outra> ao .env e corre outra vez"
fi
ok "livre"

step "a compilar no NAS (alguns minutos)"
if ! docker compose build > /tmp/collectbl-build.log 2>&1; then
  tail -40 /tmp/collectbl-build.log
  fail "a compilação falhou (log completo em /tmp/collectbl-build.log). Nada foi alterado no Portainer."
fi
ok "imagens collectbl-db-deploy, collectbl-webapi e collectbl-website"
docker volume inspect collectbl_keys >/dev/null 2>&1 || docker volume create collectbl_keys >/dev/null
ok "volume collectbl_keys"

step "apps.py"
[ -f "$APPS_PY" ] || fail "não encontro $APPS_PY"
if grep -q '"collectbl"' "$APPS_PY"; then
  ok "o Collectbl já está lá"
else
  cp "$APPS_PY" "$APPS_PY.bak-$(date +%Y%m%d%H%M%S)"
  python3 - "$APPS_PY" <<'PY' || fail "não consegui acrescentar o Collectbl ao apps.py"
import re, sys
p = sys.argv[1]; s = open(p).read()
m = re.search(r'^(\s*)"holo":[^\n]*\n', s, re.M) or re.search(r'^(\s*)"obol":[^\n]*\n', s, re.M)
if not m: sys.exit("no holo/obol line")
s = s[:m.end()] + f'{m.group(1)}"collectbl":      ("Collectbl",      "collectbl"),\n' + s[m.end():]
s = re.sub(r'^(Apps: [^\n]*?)(\n)', lambda x: x.group(1) + ("" if "collectbl" in x.group(1) else ", collectbl") + x.group(2), s, count=1, flags=re.M)
open(p, "w").write(s)
PY
  python3 -m py_compile "$APPS_PY" || fail "o apps.py ficou inválido (cópia em $APPS_PY.bak-*)"
  ok "linha \"collectbl\" acrescentada (cópia de segurança ao lado)"
fi

step "stack no Portainer"
set -o pipefail
if bash "$APPS_SH" 2>/dev/null | grep -qE '^collectbl +sim'; then
  bash "$APPS_SH" atualizar collectbl 2>&1 | sed 's/^/   /' || fail "o apps.sh atualizar falhou (vê acima)"
else
  bash "$APPS_SH" migrar collectbl 2>&1 | sed 's/^/   /' || fail "o apps.sh migrar falhou (vê acima)"
fi
set +o pipefail

step "verificações"
for i in $(seq 1 60); do
  state=$(docker inspect -f '{{.State.Status}} {{.State.ExitCode}}' collectbl-db-deploy 2>/dev/null)
  [ "${state%% *}" = exited ] && break
  sleep 3
done
[ "$state" = "exited 0" ] || { docker logs collectbl-db-deploy 2>&1 | tail -30; fail "o collectbl-db-deploy não terminou bem ($state)"; }
ok "base de dados Collectbl publicada"

SQLCMD="docker exec shared-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -C -b -h -1 -W"
n=$($SQLCMD -U collectbl -P "$APP_PW" -d Collectbl -Q "SET NOCOUNT ON; SELECT COUNT(*) FROM sys.procedures" 2>&1 | tr -d '[:space:]')
[[ "$n" =~ ^[0-9]+$ ]] && [ "$n" -ge 15 ] || fail "o login collectbl não entra na base Collectbl: $n"
ok "login collectbl entra na Collectbl ($n procedures)"
for other in Obol Milo Kardia LivingDex Ludex Ledger; do
  if $SQLCMD -U collectbl -P "$APP_PW" -d "$other" -Q "SELECT 1" >/dev/null 2>&1; then
    fail "o login collectbl consegue abrir a base $other (não devia)"
  fi
done
ok "e não consegue abrir as bases das outras apps"

for i in $(seq 1 40); do
  code=$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$PORT/create-account")
  [ "$code" = 200 ] && break
  sleep 3
done
[ "$code" = 200 ] || { docker logs collectbl-webapi 2>&1 | tail -20; docker logs collectbl-website 2>&1 | tail -20; fail "o site não responde (HTTP $code)"; }
ok "site a responder em http://<ip-do-nas>:$PORT"

step "Homepage"
add_card() {
  local f=$1
  [ -f "$f" ] || return 0
  if grep -q -- '- Collectbl:' "$f"; then ok "$(basename "$(dirname "$f")")/services.yaml já tem o Collectbl"; return 0; fi
  cp "$f" "$f.bak-$(date +%Y%m%d%H%M%S)"
  python3 - "$f" <<'PY' || { echo "   (não encontrei o cartão do Ludex nem do Obol em $1: acrescenta o Collectbl à mão)"; return 0; }
import re, sys
p = sys.argv[1]; s = open(p).read()
m = re.search(r'^( +)- Ludex:\n((?:\1 +[^\n]*\n)+)', s, re.M) or re.search(r'^( +)- Obol:\n((?:\1 +[^\n]*\n)+)', s, re.M)
if not m: sys.exit(1)
i, j = m.group(1), m.group(1) + "    "
server = f"{j}server: prometheus\n" if "server: prometheus" in m.group(2) else ""
card = (f"\n{i}- Collectbl:\n{j}icon: mdi-nintendo-game-boy-#f2b84b\n{j}href: http://{{{{HOMEPAGE_VAR_NAS}}}}:5102\n"
        f"{j}description: Coleção de jogos e consolas, e quanto vale\n{server}{j}container: collectbl-website\n")
end = m.end()
s = s[:end] + card + s[end:]
open(p, "w").write(s)
PY
  ok "cartão do Collectbl em $f"
}
add_card "$HOMEPAGE/config/services.yaml"
add_card "$HOMEPAGE/themes/shared/services.yaml"      # o use-theme.sh copia este para config
grep -q -- '- Collectbl:' "$HOMEPAGE/config/services.yaml" 2>/dev/null && ok "o Homepage recarrega sozinho (refresca a página)"

echo
echo "Feito. Abre http://<ip-do-nas>:$PORT e cria a primeira conta com o setup key:"
echo "   $(get COLLECTBL_SETUP_KEY .env)"
echo "Guarda o .env no Vaultwarden:  sudo cat $APP/.env"
