#!/usr/bin/env bash
# 程序坞入口：编译并直接运行 OneStyle 真实窗口独立预览（不启动游戏本体）。
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
GODOT="${GODOT:-$HOME/WorkSpace/tools/Godot_v4.8-stable_mono_linux_x86_64/Godot_v4.8-stable_mono_linux.x86_64}"
export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"
cd "$ROOT"
for m in OneStyle ActionQueue BulkSell CheatMenu Multitask Facelift; do
  dotnet build Mods/$m/$m.csproj -c Release --nologo >/dev/null
done
dotnet build tools/onestyle-preview/Preview.csproj -c Debug --nologo >/dev/null
exec "$GODOT" --path tools/onestyle-preview --rendering-driver opengl3 --resolution 1300x1000
