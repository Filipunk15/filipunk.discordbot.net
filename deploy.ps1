<#
.SYNOPSIS
    Nasadí DiscordBota na VPS s Ubuntu jako službu, která běží pořád a spustí se i po restartu.

.DESCRIPTION
    Stejným příkazem bota poprvé nainstaluješ i později aktualizuješ.
    Nastavení (.env) a data bota (otázky, skóre, feeds.json) při aktualizaci zůstanou.

.EXAMPLE
    .\deploy.ps1 -Server root@1.2.3.4

.EXAMPLE
    .\deploy.ps1 -Server root@1.2.3.4 -EditEnv
    Znovu otevře .env, třeba když chceš změnit token.
#>
param(
    # Přihlášení na VPS ve tvaru uzivatel@adresa. Uživatel musí být root nebo mít sudo.
    [Parameter(Mandatory)]
    [ValidatePattern('^[^-\s]\S*$')]
    [string]$Server,

    # Port SSH, pokud nepoužíváš výchozí 22.
    [int]$Port = 22,

    # Cesta k SSH klíči. Bez ní se použije výchozí klíč nebo heslo.
    [string]$KeyPath,

    # Procesor VPS. Většina serverů je linux-x64.
    [ValidateSet('linux-x64', 'linux-arm64')]
    [string]$Runtime = 'linux-x64',

    # Otevře .env, i když už je vyplněný.
    [switch]$EditEnv
)

$ErrorActionPreference = 'Stop'

function Assert-LastExitCode([string]$Message) {
    if ($LASTEXITCODE -ne 0) { throw "$Message (kód $LASTEXITCODE)" }
}

# ---------------------------------------------------------------------------
# Tahle část se spustí na VPS pod rootem.
# ---------------------------------------------------------------------------
$setupScript = @'
#!/usr/bin/env bash
set -euo pipefail

SRC="$1"        # rozbalený balíček
RUNTIME="$2"    # pro jaký procesor je bot sestavený
EDIT_ENV="$3"   # 1 = otevřít .env vždy

ROOT=/opt/discordbot
UNIT=/etc/systemd/system/discordbot.service
MARKER="$ROOT/.deploy-ps1"

fail() { echo "CHYBA: $*" >&2; exit 1; }

command -v apt-get >/dev/null || fail "Tohle není Ubuntu ani Debian."
command -v systemctl >/dev/null || fail "Na serveru není systemd."

case "$(uname -m)" in
    x86_64)  ACTUAL=linux-x64 ;;
    aarch64) ACTUAL=linux-arm64 ;;
    *)       fail "Nepodporovaný procesor: $(uname -m)" ;;
esac
[ "$ACTUAL" = "$RUNTIME" ] || fail "Server má jiný procesor. Spusť skript s parametrem -Runtime $ACTUAL"

# Nepřepíšeme cizí instalaci, která se náhodou jmenuje stejně.
if { [ -e "$ROOT" ] || [ -e "$UNIT" ]; } && [ ! -e "$MARKER" ]; then
    fail "$ROOT nebo $UNIT už existuje a nevytvořil je tento skript."
fi

echo "==> Instaluji potřebné balíčky"
export DEBIAN_FRONTEND=noninteractive
apt-get update -qq
# .NET potřebuje knihovnu ICU, její balíček se v každé verzi Ubuntu jmenuje jinak.
ICU="$(apt-cache search --names-only '^libicu[0-9]+$' | awk '{print $1}' | sort -V | tail -n 1)"
[ -n "$ICU" ] || fail "Nenašel jsem balíček libicu."
apt-get install -y -qq "$ICU" ca-certificates nano >/dev/null

echo "==> Připravuji uživatele a složky"
# Bot neběží pod rootem, ale pod vlastním uživatelem bez možnosti přihlášení.
id discordbot >/dev/null 2>&1 ||
    useradd --system --user-group --no-create-home --home-dir "$ROOT" --shell /usr/sbin/nologin discordbot
mkdir -p "$ROOT/data"
touch "$MARKER"

# Data bota. Existující feeds.json se nepřepisuje, můžeš ho upravovat přímo na serveru.
if [ -f "$SRC/feeds.json" ] && [ ! -e "$ROOT/data/feeds.json" ]; then
    cp "$SRC/feeds.json" "$ROOT/data/feeds.json"
fi
chown -R discordbot:discordbot "$ROOT/data"

# Token smí číst jen root, službě ho předá systemd.
if [ ! -e "$ROOT/.env" ]; then
    (umask 077 && cat > "$ROOT/.env" <<'ENV'
# Token bota: Discord Developer Portal -> tvoje aplikace -> Bot
DISCORD_TOKEN=

# ID serveru (zatím ho bot nepoužívá, příkazy registruje na všech serverech, kde je)
DISCORD_GUILD_ID=

# ID kanálu, kam bot posílá novinky (prázdné = novinky se neposílají)
DISCORD_FEED_CHANNEL_ID=
ENV
    )
fi

has_token() { grep -qE '^DISCORD_TOKEN=[^[:space:]]+' "$ROOT/.env"; }

if [ "$EDIT_ENV" = 1 ] || ! has_token; then
    echo
    echo "Teď se otevře .env. Hodnoty piš hned za rovnítko, bez mezer."
    echo "Uložíš ho přes Ctrl+O a Enter, zavřeš přes Ctrl+X."
    read -r -p "Pokračuj klávesou Enter... " _
    nano "$ROOT/.env"
    sed -i 's/\r$//' "$ROOT/.env"
fi
has_token || fail "V .env chybí DISCORD_TOKEN. Spusť skript znovu a doplň ho."

echo "==> Nahrávám novou verzi bota"
rm -rf "$ROOT/app.new"
cp -r "$SRC/app" "$ROOT/app.new"
chown -R root:root "$ROOT/app.new"
chmod -R u=rwX,go=rX "$ROOT/app.new"
chmod 755 "$ROOT/app.new/DiscordBot"

cat > "$UNIT" <<'SERVICE'
[Unit]
Description=DiscordBot
Wants=network-online.target
After=network-online.target
# Po pěti pádech za 5 minut to vzdá, ať třeba se špatným tokenem nezkouší přihlášení donekonečna.
StartLimitIntervalSec=300
StartLimitBurst=5

[Service]
User=discordbot
Group=discordbot
# Bot ukládá JSON soubory do aktuální složky, proto běží v data.
WorkingDirectory=/opt/discordbot/data
EnvironmentFile=/opt/discordbot/.env
Environment=LANG=C.UTF-8
ExecStart=/opt/discordbot/app/DiscordBot
Restart=on-failure
RestartSec=10

# Bot smí zapisovat jen do své složky s daty.
NoNewPrivileges=true
PrivateTmp=true
ProtectHome=true
ProtectSystem=strict
ReadWritePaths=/opt/discordbot/data

[Install]
WantedBy=multi-user.target
SERVICE

systemctl daemon-reload
systemctl stop discordbot 2>/dev/null || true
rm -rf "$ROOT/app"
mv "$ROOT/app.new" "$ROOT/app"
systemctl reset-failed discordbot 2>/dev/null || true
systemctl enable --quiet discordbot
systemctl start discordbot

echo "==> Čekám, jestli se bot rozjede"
sleep 8
journalctl -u discordbot -n 15 --no-pager -o cat || true
echo
systemctl is-active --quiet discordbot || fail "Bot neběží, důvod je ve výpisu výše."
echo "HOTOVO: služba discordbot běží a spustí se i po restartu serveru."
[ -e "$ROOT/data/feeds.json" ] || echo "POZOR: na serveru zatím není feeds.json."
'@

# ---------------------------------------------------------------------------
# Tahle část běží u tebe na počítači.
# ---------------------------------------------------------------------------
$work = Join-Path ([IO.Path]::GetTempPath()) "discordbot-deploy-$([Guid]::NewGuid().ToString('N'))"
$package = Join-Path $work 'package'
$archive = Join-Path $work 'discordbot-deploy.tar.gz'
New-Item -ItemType Directory -Path $package | Out-Null

try {
    Write-Host "==> Sestavuji bota pro $Runtime" -ForegroundColor Cyan
    # Self-contained: .NET je součástí balíčku, na server se instalovat nemusí.
    dotnet publish (Join-Path $PSScriptRoot 'DiscordBot\DiscordBot.csproj') `
        -c Release -r $Runtime --self-contained true -o (Join-Path $package 'app') --nologo -v quiet
    Assert-LastExitCode 'Sestavení se nepovedlo'

    $feeds = Join-Path $PSScriptRoot 'DiscordBot\feeds.json'
    if (Test-Path $feeds) {
        Copy-Item $feeds $package
    } else {
        Write-Warning 'DiscordBot\feeds.json neexistuje, bot se nasadí bez něj.'
    }

    # Linux potřebuje konce řádků LF a soubor bez BOM.
    [IO.File]::WriteAllText(
        (Join-Path $package 'setup.sh'),
        ($setupScript -replace "`r`n", "`n") + "`n",
        (New-Object Text.UTF8Encoding $false))

    # Výslovně tar z Windows, ten z Gitu nerozumí cestám typu C:\.
    & "$env:SystemRoot\System32\tar.exe" -czf $archive -C $package .
    Assert-LastExitCode 'Zabalení se nepovedlo'

    $keyArgs = @()
    if ($KeyPath) { $keyArgs = @('-i', $KeyPath) }

    Write-Host "==> Nahrávám na $Server (bez SSH klíče zadáš heslo dvakrát)" -ForegroundColor Cyan
    scp @keyArgs -P $Port $archive "${Server}:discordbot-deploy.tar.gz"
    Assert-LastExitCode 'Nahrání se nepovedlo'

    Write-Host '==> Nastavuji server' -ForegroundColor Cyan
    $edit = [int][bool]$EditEnv
    # Rozbalí balíček do dočasné složky, spustí setup.sh pod rootem a uklidí po sobě.
    $remote = 'd=$(mktemp -d) && tar -xzf ~/discordbot-deploy.tar.gz -C $d; ' +
        'if [ $(id -u) = 0 ]; then s=; else s=sudo; fi; ' +
        "`$s bash `$d/setup.sh `$d $Runtime $edit; c=`$?; " +
        'rm -rf $d ~/discordbot-deploy.tar.gz; exit $c'
    # -t vytvoří terminál, bez něj by nefungovalo nano ani heslo pro sudo.
    ssh @keyArgs -t -p $Port $Server $remote
    Assert-LastExitCode 'Nastavení serveru se nepovedlo'

    Write-Host ''
    Write-Host 'Užitečné příkazy na serveru:' -ForegroundColor Green
    Write-Host '  sudo journalctl -u discordbot -f              výpis bota'
    Write-Host '  sudo systemctl restart discordbot             restart (třeba po změně .env)'
    Write-Host '  sudo nano /opt/discordbot/data/feeds.json     úprava zdrojů novinek'
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
