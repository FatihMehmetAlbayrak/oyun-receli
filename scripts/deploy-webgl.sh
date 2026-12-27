#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT_DIR="$ROOT_DIR/HarputKalesindenKacis"
DIST_DIR="$ROOT_DIR/Build/webgl"
UNITY_CLI="${UNITY_CLI:-$HOME/.unity/bin/unity}"
COMPRESSION="${WEBGL_COMPRESSION:-brotli}"
SCOPE="${VERCEL_SCOPE:-ohualtexs-projects}"
PROJECT="${VERCEL_PROJECT:-oyun-receli}"

if ! command -v "$UNITY_CLI" >/dev/null 2>&1; then
  UNITY_CLI="$(command -v unity || true)"
fi
if [ -z "$UNITY_CLI" ]; then
  echo "ERROR: unity CLI bulunamadi (~/.unity/bin/unity)" >&2
  exit 1
fi

echo "==> [1/3] Unity WebGL derlemesi baslatiliyor ($COMPRESSION)..."
rm -rf "$DIST_DIR"
mkdir -p "$DIST_DIR"

"$UNITY_CLI" build "$PROJECT_DIR" \
  --target WebGL \
  --execute-method HarputWebGLBuilder.PerformBuild \
  --output "$DIST_DIR" \
  --allow-dirty-build \
  --args "-webglCompression $COMPRESSION"

echo "==> [2/3] vercel.json ekleniyor ve izinler duzenleniyor..."
cp "$ROOT_DIR/vercel.json" "$DIST_DIR/vercel.json"
chmod -R a+rX "$DIST_DIR"

echo "==> [3/3] Vercel ($SCOPE / $PROJECT) uzerine yayinlaniyor..."
npx --yes vercel link --yes --scope "$SCOPE" --project "$PROJECT" --cwd "$DIST_DIR"
npx --yes vercel deploy "$DIST_DIR" --prod --yes --scope "$SCOPE"
