#!/bin/bash
# Run as root in an empty Fedora: installs the whole KDE desktop, as people get it, and then runs the tests in it as an ordinary person.
cat /etc/fedora-release
dnf -yq install @kde-desktop-environment >/dev/null 2>&1 || dnf -yq install @kde-desktop >/dev/null 2>&1
for p in kdialog zenity dolphin spectacle fuse-libs fuse3 xdg-utils firefox pipewire-jack-audio-connection-kit-libs clamav; do
  if rpm -q $p >/dev/null; then echo "comes with $p"; else echo "does not come with $p"; fi
done
dnf -yq install python3 procps-ng sudo libcap "$1" spectacle dbus-daemon xorg-x11-server-Xvfb xdotool ImageMagick desktop-file-utils >/dev/null 2>&1
useradd -m tester
echo 'tester ALL=(ALL) NOPASSWD: ALL' > /etc/sudoers.d/tester
mkdir -p /run/user/1000 && chown tester /run/user/1000 && chmod 700 /run/user/1000
chmod 666 /dev/fuse /dev/dri/* 2>/dev/null
cp -r /w /home/tester/w && chown -R tester /home/tester/w && cd /home/tester/w && chmod +x Hexs-Library-x86_64.AppImage
exec runuser -u tester -- env HOME=/home/tester XDG_RUNTIME_DIR=/run/user/1000 sh linux/kde.sh "$@"
