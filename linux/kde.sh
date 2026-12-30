#!/bin/sh
# Runs the window tests inside KDE's own window manager (KWin, on Wayland), drawn on a screen that only exists in memory.
Xvfb :77 -screen 0 1400x900x24 +extension GLX >/dev/null 2>&1 &
export DISPLAY=:77 XDG_CURRENT_DESKTOP=KDE KDE_FULL_SESSION=true KDE_SESSION_VERSION=6 XDG_SESSION_TYPE=wayland LANG=C.UTF-8 BROWSER_NAME="$1"
export QT_FORCE_STDERR_LOGGING=1 QT_LOGGING_RULES="js.debug=true;kwin_scripting.debug=true" LIBGL_ALWAYS_SOFTWARE=1 KWIN_SCREENSHOT_NO_PERMISSION_CHECKS=1
mkdir -p "$HOME/bin"
if [ "$1" = chromium ]; then
  # the test machine doesn't allow the browser's own sandbox, and has nobody to answer a first start's questions; nothing else is changed
  printf '#!/bin/sh\nexec /usr/bin/chromium-browser --no-sandbox --no-first-run --password-store=basic "$@"\n' > "$HOME/bin/google-chrome-stable"; chmod +x "$HOME/bin/google-chrome-stable"
fi
# while /tmp/typing is there, the file window goes to the screen on which the test can press keys
printf '#!/bin/sh\nif [ -e /tmp/typing ]; then export QT_QPA_PLATFORM=xcb DISPLAY=:77; unset WAYLAND_DISPLAY; fi\nexec /usr/bin/kdialog "$@"\n' > "$HOME/bin/kdialog"; chmod +x "$HOME/bin/kdialog"
export PATH="$HOME/bin:$PATH"
sleep 2
exec dbus-run-session -- sh linux/kde-inside.sh "$@"
