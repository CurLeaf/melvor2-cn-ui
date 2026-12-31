#!/usr/bin/env bash
# 用 Godot 4.8 mono 独立加载真实 OneStyle.ClassWindow 并截图（不启动游戏本体）。
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
GODOT="${GODOT:-$HOME/WorkSpace/tools/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}"
[ -x "$GODOT" ] || { echo "找不到 Godot 4.8 mono: $GODOT (可用 GODOT=... 指定)"; exit 1; }
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet" XDG_RUNTIME_DIR=/run/user/1000
cd "$ROOT"
for m in OneStyle ActionQueue BulkSell CheatMenu Multitask Facelift; do
  dotnet build Mods/$m/$m.csproj -c Release --nologo
 done
export DISPLAY="${DISPLAY:-:0}"
dotnet build tools/onestyle-preview/Preview.csproj -c Debug --nologo
timeout 45 "$GODOT" --path tools/onestyle-preview --rendering-driver opengl3 --resolution 1300x1000
cp tools/onestyle-preview/preview-*.png docs/preview/ 2>/dev/null || true
echo "截图输出: docs/preview/preview-*.png"
