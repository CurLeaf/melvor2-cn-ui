#!/usr/bin/env bash
# 将编译产物部署到本地便携游戏目录（默认 ~/WorkSpace/mi2linux），不动 Steam 本体。
# 用法：scripts/deploy.sh <Mod|loader>
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
GAME_DIR="${MELVOR_LINUX_GAME_DIR:-$HOME/WorkSpace/mi2linux}"
[ $# -ge 1 ] || { echo "用法: $0 <Mod|loader>"; exit 1; }
TARGET="$1"
if [ "$TARGET" = "loader" ]; then
  SRC="$ROOT/Loader/bin/Release/net10.0/linux-x64"
  DST="$GAME_DIR/data_MelvorModLoader_linuxbsd_x86_64"
  [ -f "$SRC/MelvorModLoader.dll" ] || { echo "未找到 $SRC/MelvorModLoader.dll，请先构建 Loader"; exit 1; }
  cp -a "$SRC"/. "$DST"/
  echo "Loader 已部署到 $DST"
else
  SRC="$ROOT/Mods/$TARGET/bin/Release/net10.0/$TARGET.dll"
  DST="$GAME_DIR/mods/$TARGET"
  [ -f "$SRC" ] || { echo "未找到 $SRC，请先构建 Mods/$TARGET"; exit 1; }
  mkdir -p "$DST"
  cp -a "$SRC" "$DST/$TARGET.dll"
  echo "$TARGET 已部署到 $DST/$TARGET.dll"
fi
