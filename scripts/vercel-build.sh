#!/usr/bin/env bash
set -euo pipefail

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

# Ensure .NET 10 SDK is available (installs on Vercel Linux build containers if missing)
DOTNET_INSTALL_DIR="${DOTNET_ROOT:-$HOME/.dotnet}"
if ! command -v dotnet >/dev/null 2>&1 || ! dotnet --list-sdks 2>/dev/null | grep -qE '^10\.'; then
  echo "Installing .NET 10 SDK into ${DOTNET_INSTALL_DIR}..."
  mkdir -p "${DOTNET_INSTALL_DIR}"
  curl -sSL https://dot.net/v1/dotnet-install.sh | bash -s -- --channel 10.0 --install-dir "${DOTNET_INSTALL_DIR}"
  export DOTNET_ROOT="${DOTNET_INSTALL_DIR}"
  export PATH="${DOTNET_INSTALL_DIR}:${PATH}"
fi

echo "Using dotnet $(dotnet --version)"

# Read public client-side environment variables
SUPABASE_URL="${SUPABASE_URL:-}"
SUPABASE_ANON_KEY="${SUPABASE_ANON_KEY:-}"
GOOGLE_MAPS_API_KEY="${GOOGLE_MAPS_API_KEY:-}"
GOOGLE_MAPS_MAP_ID="${GOOGLE_MAPS_MAP_ID:-}"

if [[ "${VERCEL:-}" == "1" && "${ALLOW_EMPTY_ENV:-0}" != "1" ]]; then
  if [[ -z "${SUPABASE_URL}" || -z "${SUPABASE_ANON_KEY}" ]]; then
    echo "Error: SUPABASE_URL and SUPABASE_ANON_KEY must be configured in Vercel environment variables." >&2
    exit 1
  fi
fi

if [[ -z "${GOOGLE_MAPS_API_KEY}" ]]; then
  echo "Warning: GOOGLE_MAPS_API_KEY is empty. The web app will render the map fallback state." >&2
fi

# Build Tailwind CSS v4 bundle deterministically
pushd IskolarsSaanTayo.Web >/dev/null
if [[ -f package-lock.json ]]; then
  npm ci --no-audit --no-fund
else
  npm install --no-audit --no-fund
fi
npm run css:build
popd >/dev/null

if [[ ! -s "IskolarsSaanTayo.Web/wwwroot/css/app.min.css" ]]; then
  echo "Error: IskolarsSaanTayo.Web/wwwroot/css/app.min.css was not generated or is empty." >&2
  exit 1
fi

# Publish Blazor WebAssembly Standalone app
dotnet publish IskolarsSaanTayo.Web/IskolarsSaanTayo.Web.csproj -c Release -o dist -p:SkipTailwindBuild=true

for required_file in \
  "dist/wwwroot/index.html" \
  "dist/wwwroot/css/app.min.css" \
  "dist/wwwroot/_framework/blazor.webassembly.js"; do
  if [[ ! -f "${required_file}" ]]; then
    echo "Error: Expected published asset missing: ${required_file}" >&2
    exit 1
  fi
done

# Inject runtime appsettings.json into dist/wwwroot only (never modify tracked wwwroot/appsettings.json)
export SUPABASE_URL SUPABASE_ANON_KEY GOOGLE_MAPS_API_KEY GOOGLE_MAPS_MAP_ID
node -e '
const fs = require("fs");
const config = {
  Supabase: {
    Url: process.env.SUPABASE_URL || "",
    AnonKey: process.env.SUPABASE_ANON_KEY || ""
  },
  GoogleMaps: {
    ApiKey: process.env.GOOGLE_MAPS_API_KEY || "",
    MapId: process.env.GOOGLE_MAPS_MAP_ID || ""
  }
};
fs.writeFileSync("dist/wwwroot/appsettings.json", JSON.stringify(config, null, 2) + "\n", "utf8");
'

# Remove pre-compressed copies of the placeholder appsettings.json so updated config is always served
rm -f dist/wwwroot/appsettings.json.br dist/wwwroot/appsettings.json.gz

echo "Vercel build completed successfully."
