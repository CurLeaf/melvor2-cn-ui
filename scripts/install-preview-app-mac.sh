#!/bin/bash
# 安装「模组界面预览.app」到 ~/Applications，并（默认）把入口加入程序坞。
# 应用包内嵌本机 Godot 4.8 mono 运行时；启动时仍调用仓库的 scripts/preview-mac.sh 编译，
# 所以改完 Mods/*.cs 后，从程序坞打开入口就能看到最新界面。
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd -P)"
SRC_APP="$ROOT/packaging/macos/preview-app"
APP_NAME="模组界面预览"
APP_BUNDLE="${APP_NAME}.app"
DEST_DIR="${APP_DEST_DIR:-$HOME/Applications}"
DEST_APP="${DEST_DIR}/${APP_BUNDLE}"
BUNDLE_ID="local.melvor2-cn-ui.preview"
MARKER="melvor-preview-app"
ADD_TO_DOCK=1

usage() {
  cat <<'EOF'
把「模组界面预览」封装成 macOS 应用并加入程序坞

用法:
  bash scripts/install-preview-app-mac.sh [--no-dock] [--help]

选项:
  --no-dock    只安装/更新 ~/Applications/模组界面预览.app，不修改程序坞
  --help, -h   显示本帮助

环境变量:
  GODOT_APP=/path/to/Godot_mono.app   指定 Godot 4.8 mono 应用包
  GODOT=/path/to/Godot                也可直接指定 `.app/Contents/MacOS/Godot`
  DOTNET=/path/to/dotnet              指定 .NET 10 SDK（默认 ~/.dotnet/dotnet）
  APP_DEST_DIR=/path                  安装目录（默认 ~/Applications）

说明:
  - 重复运行会更新应用包；程序坞已有「模组界面预览」时不会重复添加。
  - 应用启动日志：~/Library/Logs/MelvorModPreview/preview.log
  - 修改/移动仓库目录后，请重新运行本脚本更新应用内记录的项目路径。
EOF
}

for arg in "$@"; do
  case "$arg" in
    --no-dock) ADD_TO_DOCK=0 ;;
    --help|-h) usage; exit 0 ;;
    *) echo "未知参数：${arg}（用 --help 查看用法）" >&2; exit 2 ;;
  esac
done

fail() {
  echo "错误：$1" >&2
  exit 1
}

# 启动时需要 .NET 10 SDK；这里先做预检，避免装完才发现打不开。
DOTNET_BIN="${DOTNET:-$HOME/.dotnet/dotnet}"
if [ ! -x "$DOTNET_BIN" ]; then
  DOTNET_BIN="$(command -v dotnet || true)"
fi
if [ -z "$DOTNET_BIN" ] || [ ! -x "$DOTNET_BIN" ]; then
  fail "找不到 dotnet SDK（需要 .NET 10）。可用 DOTNET=/path/to/dotnet 指定。"
fi
# 记录 dotnet 的真实根目录（若 dotnet 是软链则解析到实际安装目录），
# 供 Godot 的 .NET 模块在 GUI 精简环境里定位 hostfxr。
DOTNET_ROOT_DIR="$(cd "$(dirname "$DOTNET_BIN")" && pwd -P)"
DOTNET_REAL="$(/usr/bin/python3 -c 'import os,sys; print(os.path.realpath(sys.argv[1]))' "$DOTNET_BIN" 2>/dev/null || true)"
if [ -n "$DOTNET_REAL" ] && [ -x "$DOTNET_REAL" ]; then
  DOTNET_ROOT_DIR="$(dirname "$DOTNET_REAL")"
fi
if [ ! -x "${DOTNET_ROOT_DIR}/dotnet" ] || [ ! -d "${DOTNET_ROOT_DIR}/host/fxr" ]; then
  fail "dotnet 安装目录无效（缺少 host/fxr）：${DOTNET_ROOT_DIR}"
fi

# 定位 Godot 4.8 mono 应用包。
GODOT_APP="${GODOT_APP:-}"
if [ -z "$GODOT_APP" ] && [ -n "${GODOT:-}" ]; then
  case "$GODOT" in
    */Contents/MacOS/Godot) GODOT_APP="${GODOT%/Contents/MacOS/Godot}" ;;
  esac
fi
if [ -z "$GODOT_APP" ]; then
  for cand in \
    "$HOME/WorkSpace/tools/Godot_mono.app" \
    "/Applications/Godot_mono.app" \
    "$HOME/Applications/Godot_mono.app"; do
    if [ -x "$cand/Contents/MacOS/Godot" ]; then GODOT_APP="$cand"; break; fi
  done
fi
if [ -z "$GODOT_APP" ] || [ ! -x "$GODOT_APP/Contents/MacOS/Godot" ]; then
  fail "找不到 Godot 4.8 mono 应用包。可用 GODOT_APP=/path/to/Godot_mono.app 指定。"
fi
if [ ! -d "$GODOT_APP/Contents/Resources/GodotSharp" ]; then
  fail "指定的是普通版 Godot，不是 .NET/mono 版（缺少 Contents/Resources/GodotSharp）：$GODOT_APP"
fi
GODOT_VERSION="$("$GODOT_APP/Contents/MacOS/Godot" --version 2>/dev/null | head -1 || true)"
case "$GODOT_VERSION" in
  4.8.*) ;;
  *) fail "需要 Godot 4.8 mono，当前为：${GODOT_VERSION:-未知}（${GODOT_APP}）" ;;
esac

for f in Info.plist Entitlements.plist AppIcon.icns launcher.sh; do
  [ -f "$SRC_APP/$f" ] || fail "缺少打包资源：$SRC_APP/$f"
done

if [ -L "$DEST_APP" ] || { [ -e "$DEST_APP" ] && [ ! -f "$DEST_APP/Contents/Resources/$MARKER" ]; }; then
  fail "目标路径已存在且不是本脚本创建的应用，已停止以避免覆盖：$DEST_APP"
fi

mkdir -p "$DEST_DIR"
STAGE_DIR="$(mktemp -d "$DEST_DIR/.melvor-preview-install.XXXXXX")"
BACKUP_APP=""
cleanup() {
  if [ -n "$BACKUP_APP" ] && [ -d "$BACKUP_APP" ]; then
    if [ ! -e "$DEST_APP" ]; then
      mv "$BACKUP_APP" "$DEST_APP" 2>/dev/null || true
    else
      rm -rf "$BACKUP_APP"
    fi
  fi
  if [ -n "${STAGE_DIR:-}" ] && [ -d "$STAGE_DIR" ]; then
    rm -rf "$STAGE_DIR"
  fi
}
trap cleanup EXIT

STAGED_APP="$STAGE_DIR/$APP_BUNDLE"
echo "[1/4] 封装应用（复制 Godot 运行时 + 启动器 + 图标）..."
/usr/bin/ditto "$GODOT_APP" "$STAGED_APP"
rm -rf "$STAGED_APP/Contents/_CodeSignature"
rm -f "$STAGED_APP/Contents/Info.plist"
cp "$SRC_APP/Info.plist" "$STAGED_APP/Contents/Info.plist"
cp "$SRC_APP/AppIcon.icns" "$STAGED_APP/Contents/Resources/AppIcon.icns"
cp "$SRC_APP/launcher.sh" "$STAGED_APP/Contents/MacOS/preview-launcher"
chmod 755 "$STAGED_APP/Contents/MacOS/preview-launcher"
{
  printf 'REPO_ROOT=%q\n' "$ROOT"
  printf 'DOTNET_ROOT=%q\n' "$DOTNET_ROOT_DIR"
} > "$STAGED_APP/Contents/Resources/launch.conf"
chmod 644 "$STAGED_APP/Contents/Resources/launch.conf"
printf 'melvor2-cn-ui preview app wrapper\n' > "$STAGED_APP/Contents/Resources/$MARKER"
chmod 644 "$STAGED_APP/Contents/Resources/$MARKER"
/usr/bin/plutil -lint "$STAGED_APP/Contents/Info.plist" >/dev/null

echo "[2/4] 重新签名应用包（ad-hoc，保留 .NET 运行时所需 entitlements）..."
/usr/bin/xattr -dr com.apple.quarantine "$STAGED_APP" 2>/dev/null || true
/usr/bin/codesign --force --deep --sign - --options runtime \
  --entitlements "$SRC_APP/Entitlements.plist" "$STAGED_APP"
/usr/bin/codesign --verify --deep --strict "$STAGED_APP"

echo "[3/4] 安装到 $DEST_APP ..."
if [ -e "$DEST_APP" ]; then
  BACKUP_APP="$DEST_DIR/.${APP_BUNDLE}.backup.$$"
  mv "$DEST_APP" "$BACKUP_APP"
fi
if ! mv "$STAGED_APP" "$DEST_APP"; then
  fail "移动应用包到 $DEST_APP 失败（原应用将自动恢复）"
fi
if [ -n "$BACKUP_APP" ]; then
  rm -rf "$BACKUP_APP"
  BACKUP_APP=""
fi

LSREGISTER="/System/Library/Frameworks/CoreServices.framework/Frameworks/LaunchServices.framework/Support/lsregister"
if [ -x "$LSREGISTER" ]; then
  "$LSREGISTER" -f "$DEST_APP" >/dev/null 2>&1 || true
fi

if [ "$ADD_TO_DOCK" -eq 0 ]; then
  echo "[4/4] 已跳过程序坞（--no-dock）。"
else
  echo "[4/4] 添加到程序坞..."
  APP_URL="$(/usr/bin/osascript -l JavaScript -e 'ObjC.import("Foundation"); function run(argv) { return ObjC.unwrap($.NSURL.fileURLWithPath(argv[0]).absoluteString); }' "$DEST_APP" 2>/dev/null || true)"
  if [ -z "$APP_URL" ]; then
    fail "无法生成本地应用 URL，程序坞未修改；应用已安装到 $DEST_APP"
  fi
  case "$APP_URL" in
    */) ;;
    *) APP_URL="${APP_URL}/" ;;
  esac

  if /usr/bin/defaults read com.apple.dock persistent-apps 2>/dev/null | grep -Fq "\"$APP_URL\""; then
    echo "程序坞里已有「${APP_NAME}」，未重复添加。"
  else
    BACKUP_DIR="$HOME/Library/Application Support/MelvorModPreview"
    mkdir -p "$BACKUP_DIR"
    BACKUP_FILE="$BACKUP_DIR/dock-persistent-apps-$(date +%Y%m%d-%H%M%S).plist"
    /usr/bin/defaults export com.apple.dock "$BACKUP_FILE"
    GUID=$(( $(date +%s) % 900000000 + 100000000 + RANDOM % 1000 ))
    ENTRY="<dict><key>GUID</key><integer>${GUID}</integer><key>tile-data</key><dict><key>file-data</key><dict><key>_CFURLString</key><string>${APP_URL}</string><key>_CFURLStringType</key><integer>15</integer></dict><key>file-label</key><string>${APP_NAME}</string><key>tile-type</key><string>file-tile</string></dict><key>tile-type</key><string>file-tile</string></dict>"
    /usr/bin/defaults write com.apple.dock persistent-apps -array-add "$ENTRY"
    if /usr/bin/defaults read com.apple.dock persistent-apps 2>/dev/null | grep -Fq "\"$APP_URL\""; then
      /usr/bin/killall Dock 2>/dev/null || true
      echo "已加入程序坞（原 Dock 配置备份：${BACKUP_FILE}）"
    else
      echo "写入程序坞失败，正在恢复原 Dock 配置..." >&2
      /usr/bin/defaults import com.apple.dock "$BACKUP_FILE"
      /usr/bin/killall Dock 2>/dev/null || true
      fail "程序坞配置未改变"
    fi
  fi
fi

echo
echo "完成：$DEST_APP"
echo "Bundle ID：$BUNDLE_ID"
echo "点击程序坞里的「${APP_NAME}」即可编译并打开预览；日志：${HOME}/Library/Logs/MelvorModPreview/preview.log"
