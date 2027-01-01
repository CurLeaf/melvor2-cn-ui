#!/usr/bin/env bash
# macOS 一键预览：编译 Loader + 相关模组 + 预览壳，然后用 Godot 4.8 mono 打开真实模组窗口。
# 不启动 Melvor 游戏本体，不读存档；所有窗口都是仓库里真实的 C# 窗口类，样式与游戏内一致。
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

DOTNET_BIN="${DOTNET:-$HOME/.dotnet/dotnet}"
if [ ! -x "$DOTNET_BIN" ]; then
  DOTNET_BIN="$(command -v dotnet || true)"
fi
if [ -z "$DOTNET_BIN" ] || [ ! -x "$DOTNET_BIN" ]; then
  echo "找不到 dotnet SDK（需要 .NET 10）。可用 DOTNET=/path/to/dotnet 指定，或先安装到 ~/.dotnet。" >&2
  exit 1
fi

usage() {
  cat <<'EOF'
macOS 预览环境（Godot 4.8 mono，独立加载仓库里的真实模组窗口）

用法:
  bash scripts/preview-mac.sh [--no-build] [--build-only] [--shots] [--window=<名称>] [--help]

选项:
  --no-build          跳过编译，直接启动（只改了代码才需要重新编译）
  --build-only        只编译 Loader、相关模组和预览壳，不启动预览
  --shots             依次给 3 个可见窗口截图到 tools/onestyle-preview/shots/，然后自动退出
  --window=<名称>     启动时直接显示指定窗口（不区分大小写）
                      可选: ActionQueue | CheatMenu | Mods
  --help, -h          显示本帮助

交互快捷键（窗口打开后）:
  Tab / ← →           切换窗口
  1 - 3               直达对应窗口（顺序同顶部切换栏）
  F12                 保存当前窗口截图到 tools/onestyle-preview/shots/
  H                   显示/隐藏顶部切换栏

环境变量:
  RESOLUTION=1300x1000   预览窗口 / 截图分辨率
  GODOT=/path/to/Godot   指定 Godot 4.8 mono 可执行文件
  DOTNET=/path/to/dotnet 指定 dotnet
  MelvorGameData=...     （编译用）游戏脚本 DLL 目录，默认取 Steam 安装目录里的 macos arm64 数据目录

示例:
  bash scripts/preview-mac.sh                       # 日常：编译并打开交互预览
  bash scripts/preview-mac.sh --no-build            # 已编译过，直接打开
  bash scripts/preview-mac.sh --window=ActionQueue  # 直接看动作队列
  bash scripts/preview-mac.sh --shots               # 自动截图 3 个可见窗口
EOF
}

NO_BUILD=0
BUILD_ONLY=0
PASS=()
for a in "$@"; do
  case "$a" in
    --no-build) NO_BUILD=1 ;;
    --build-only) BUILD_ONLY=1 ;;
    --help|-h) usage; exit 0 ;;
    *) PASS+=("$a") ;;
  esac
done

GODOT_BIN="${GODOT:-}"
if [ "$BUILD_ONLY" -eq 0 ]; then
  if [ -z "$GODOT_BIN" ]; then
    for cand in \
      "$HOME/WorkSpace/tools/Godot_mono.app/Contents/MacOS/Godot" \
      "/Applications/Godot_mono.app/Contents/MacOS/Godot" \
      "$HOME/Applications/Godot_mono.app/Contents/MacOS/Godot"; do
      if [ -x "$cand" ]; then GODOT_BIN="$cand"; break; fi
    done
  fi
  if [ -z "$GODOT_BIN" ] || [ ! -x "$GODOT_BIN" ]; then
    echo "找不到 Godot 4.8 mono。可用 GODOT=/path/to/Godot 指定（macOS 版 .app 内的 Contents/MacOS/Godot）。" >&2
    exit 1
  fi
fi

export DOTNET_ROOT="$(dirname "$DOTNET_BIN")"
export PATH="$(dirname "$DOTNET_BIN"):$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

step_build() {
  local proj="$1" cfg="$2" label="$3" msg
  if ! msg="$("$DOTNET_BIN" build "$proj" -c "$cfg" --nologo -v q 2>&1)"; then
    echo "编译失败: $proj" >&2
    printf '%s\n' "$msg" | grep -E "error|错误|MSB" | head -30 >&2 || printf '%s\n' "$msg" | tail -30 >&2
    exit 1
  fi
  echo "  ✓ $label"
}

if [ "$NO_BUILD" -eq 0 ]; then
  echo "[1/3] 编译加载器 Loader..."
  step_build "Loader/MelvorModLoader.csproj" Release "MelvorModLoader"
  echo "[2/3] 编译当前启用的模组..."
  for m in ActionQueue CheatMenu PhoneScreen SaveBackup; do
    step_build "Mods/$m/$m.csproj" Release "$m"
  done
  echo "[3/3] 编译预览壳 Preview..."
  step_build "tools/onestyle-preview/Preview.csproj" Debug "Preview"
else
  echo "跳过编译（--no-build）"
fi

if [ "$BUILD_ONLY" -eq 1 ]; then
  echo "编译完成（--build-only，不启动预览）"
  exit 0
fi

RESOLUTION="${RESOLUTION:-1300x1000}"
echo "启动预览：$GODOT_BIN (窗口 ${RESOLUTION}，脚本: scripts/preview-mac.sh)"
if [ "${#PASS[@]}" -gt 0 ]; then
  exec "$GODOT_BIN" --path "$ROOT/tools/onestyle-preview" --resolution "$RESOLUTION" -- "${PASS[@]}"
else
  exec "$GODOT_BIN" --path "$ROOT/tools/onestyle-preview" --resolution "$RESOLUTION"
fi
