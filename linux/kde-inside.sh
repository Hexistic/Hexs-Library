#!/bin/sh
# The part of kde.sh that runs with a message bus of its own.
export KWIN_LOG="$PWD/kwin.log"
ways="gl plain"; ls /dev/dri/renderD* >/dev/null 2>&1 || ways=plain # without a graphics device it can only draw plainly, and then no pictures can be taken
for how in $ways; do
  [ $how = plain ] && export KWIN_COMPOSE=Q
  kwin_wayland --virtual --width 1400 --height 900 --xwayland --socket wayland-hex >"$KWIN_LOG" 2>&1 &
  k=$!
  sleep 7
  if kill -0 $k 2>/dev/null && [ -S "$XDG_RUNTIME_DIR/wayland-hex" ]; then echo "KWin runs ($how)"; export KWIN_HOW=$how; break; fi
  wait $k; echo "KWin ($how) stopped with $?"; tail -c 2500 "$KWIN_LOG"; k=
done
[ -n "$k" ] || { ls -l /usr/bin/kwin_wayland; getcap /usr/bin/kwin_wayland; ldd /usr/bin/kwin_wayland | grep 'not found'; exit 1; }
export WAYLAND_DISPLAY=wayland-hex QT_QPA_PLATFORM=wayland
dbus-update-activation-environment WAYLAND_DISPLAY QT_QPA_PLATFORM XDG_CURRENT_DESKTOP KDE_FULL_SESSION KDE_SESSION_VERSION XDG_SESSION_TYPE
r=0
shift
for part in "$@"; do python3 linux/test.py Hexs-Library-x86_64.AppImage shots $part || r=1; done
echo "--- KWin"; grep -v ' WIN ' "$KWIN_LOG" | tail -c 2500
exit $r
