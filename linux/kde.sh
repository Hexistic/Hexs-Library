#!/bin/sh
# Runs the window tests inside KDE's own window manager (KWin, on Wayland), drawn on a screen that only exists in memory.
Xvfb :77 -screen 0 1400x900x24 >/dev/null 2>&1 &
export DISPLAY=:77 XDG_CURRENT_DESKTOP=KDE KDE_FULL_SESSION=true KDE_SESSION_VERSION=6 XDG_SESSION_TYPE=wayland LANG=C.UTF-8 BROWSER_NAME="$1"
mkdir -p "$HOME/bin"
if [ "$1" = chromium ]; then
  # the test machine doesn't allow the browser's own sandbox; nothing else is changed
  printf '#!/bin/sh\necho "browser: $*" >&2\nexec /usr/bin/chromium-browser --no-sandbox --no-first-run "$@"\n' > "$HOME/bin/google-chrome-stable"; chmod +x "$HOME/bin/google-chrome-stable"
fi
export PATH="$HOME/bin:$PATH"
sleep 2
exec dbus-run-session -- sh -c '
  kwin_wayland --x11-display :77 --width 1400 --height 900 --xwayland --socket wayland-hex >kwin.log 2>&1 &
  sleep 6
  [ -S "$XDG_RUNTIME_DIR/wayland-hex" ] || { echo "KWin did not start"; cat kwin.log; exit 1; }
  export WAYLAND_DISPLAY=wayland-hex QT_QPA_PLATFORM=wayland
  dbus-update-activation-environment WAYLAND_DISPLAY QT_QPA_PLATFORM XDG_CURRENT_DESKTOP KDE_FULL_SESSION KDE_SESSION_VERSION 2>/dev/null
  (kdialog --title hello --msgbox hello 2>&1 & sleep 3; ps -eo args | grep -c "[k]dialog --title hello"; pkill kdialog)
  python3 linux/test.py Hexs-Library-x86_64.AppImage shots window; r=$?
  echo "--- KWin"; pgrep -a kwin_wayland; tail -c 3000 kwin.log; exit $r'
