#!/bin/bash
# 「模组界面预览.app」主启动脚本。
# 安装时会被复制到 <app>/Contents/MacOS/preview-launcher；
# 项目路径记录在 <app>/Contents/Resources/launch.conf 的 REPO_ROOT。
# 从程序坞/访达启动时没有终端，输出统一写入日志；编译失败才弹系统提示。

CONTENTS="$(cd "$(dirname "$0")/.." && pwd -P)"
LOG_DIR="${HOME}/Library/Logs/MelvorModPreview"
LOG_FILE="${LOG_DIR}/preview.log"
mkdir -p "$LOG_DIR" 2>/dev/null || true

# 简单轮转，避免日志无限增长（超过 1 MB 时保留一份旧日志）。
if [ -f "$LOG_FILE" ] && [ "$(stat -f%z "$LOG_FILE" 2>/dev/null || echo 0)" -gt 1048576 ]; then
  mv -f "$LOG_FILE" "${LOG_FILE}.1" 2>/dev/null || true
fi
exec >>"$LOG_FILE" 2>&1
echo
echo "=== $(date '+%Y-%m-%d %H:%M:%S') 启动模组界面预览 ==="

show_error() {
  local message="$1"
  echo "[error] $message" >&2
  # 用系统标准对话框提示，不依赖终端，也不需要辅助功能/自动化权限。
  /usr/bin/osascript -e 'on run argv' \
    -e 'display alert "模组界面预览启动失败" message (item 1 of argv) as critical' \
    -e 'end run' "${message}"$'\n\n'"日志：${LOG_FILE}" >/dev/null 2>&1 || true
}

if [ ! -f "$CONTENTS/Resources/launch.conf" ]; then
  show_error "应用包缺少 launch.conf，请重新运行 scripts/install-preview-app-mac.sh。"
  exit 1
fi
# shellcheck disable=SC1091
source "$CONTENTS/Resources/launch.conf"

if [ -z "${REPO_ROOT:-}" ] || [ ! -d "$REPO_ROOT" ]; then
  show_error "找不到项目目录：${REPO_ROOT:-未配置}
请把仓库恢复到原路径，或重新运行 scripts/install-preview-app-mac.sh。"
  exit 1
fi
if [ ! -x "$CONTENTS/MacOS/Godot" ]; then
  show_error "应用内缺少 Godot 运行时，请重新运行 scripts/install-preview-app-mac.sh。"
  exit 1
fi

# 从程序坞启动时 PATH 只有系统目录，Godot 的 .NET 模块需要 DOTNET_ROOT 才能加载 hostfxr。
if [ -z "${DOTNET_ROOT:-}" ] || [ ! -x "${DOTNET_ROOT}/dotnet" ]; then
  if [ -x "${HOME}/.dotnet/dotnet" ]; then
    DOTNET_ROOT="${HOME}/.dotnet"
  else
    DOTNET_BIN="$(command -v dotnet 2>/dev/null || true)"
    if [ -n "$DOTNET_BIN" ]; then
      DOTNET_ROOT="$(dirname "$DOTNET_BIN")"
    fi
  fi
fi
if [ -z "${DOTNET_ROOT:-}" ] || [ ! -x "${DOTNET_ROOT}/dotnet" ]; then
  show_error "找不到 .NET 运行时（DOTNET_ROOT=${DOTNET_ROOT:-未配置}）。
请确认 .NET 10 SDK 仍安装在原目录，或重新运行 scripts/install-preview-app-mac.sh。"
  exit 1
fi
export DOTNET_ROOT
export PATH="${DOTNET_ROOT}:${PATH}"
echo "[env] DOTNET_ROOT=${DOTNET_ROOT}"

NO_BUILD=0
PASS=()
for arg in "$@"; do
  case "$arg" in
    --no-build) NO_BUILD=1 ;;
    -psn_*) ;;  # 旧版 macOS 从访达启动时可能附带的进程序列号参数
    *) PASS+=("$arg") ;;
  esac
done

if [ "$NO_BUILD" -eq 0 ]; then
  echo "[1/2] 编译 Loader、相关模组与预览壳..."
  if ! /bin/bash "$REPO_ROOT/scripts/preview-mac.sh" --build-only; then
    show_error "编译失败，未启动预览。请打开日志查看具体错误：
${LOG_FILE}"
    exit 1
  fi
else
  echo "[1/2] 跳过编译（--no-build）"
fi

RESOLUTION="${RESOLUTION:-1300x1000}"
echo "[2/2] 启动预览（${RESOLUTION}）..."
cd "$REPO_ROOT" || {
  show_error "无法进入项目目录：$REPO_ROOT"
  exit 1
}

if [ "${#PASS[@]}" -gt 0 ]; then
  exec "$CONTENTS/MacOS/Godot" --path "$REPO_ROOT/tools/onestyle-preview" --resolution "$RESOLUTION" -- "${PASS[@]}"
else
  exec "$CONTENTS/MacOS/Godot" --path "$REPO_ROOT/tools/onestyle-preview" --resolution "$RESOLUTION"
fi
