#!/usr/bin/env bash
# Runs a test part in a build for this computer, on a screen nobody sees, with a home of its own: settings and saved games of the person at this computer are neither read nor written.
# Needs sway with Xwayland.   tools/run-build.sh <build> <part> <folder for log and pictures> [seconds]
set -u
game=$(realpath "${1:?the build, such as Build/desktop/release-tests/offroad}") part=${2:?a test part} out=$(realpath -m "${3:?a folder}") most=${4:-300}
mkdir -p "$out"; run=$(mktemp -d); chmod 700 "$run"; log="$out/$part.log"; rm -f "$log"
export XDG_RUNTIME_DIR="$run" SWAYSOCK="$run/sway" XDG_CONFIG_HOME="$run/config" XDG_DATA_HOME="$run/data" XDG_CACHE_HOME="$run/cache" WLR_BACKENDS=headless WLR_LIBINPUT_NO_DEVICES=1
unset WAYLAND_DISPLAY DISPLAY
printf 'output HEADLESS-1 resolution 1280x720\ndefault_border none\nxwayland force\n' > "$run/sway.conf"
sway -c "$run/sway.conf" > "$out/sway.log" 2>&1 & screen=$!
player=
trap '[ -n "$player" ] && kill $player 2>/dev/null; kill $screen 2>/dev/null; wait 2>/dev/null; rm -rf "$run"' EXIT
for _ in $(seq 50); do [ -S "$SWAYSOCK" ] && break; sleep 0.2; done
swaymsg -q "exec sh -c 'echo \$DISPLAY > $run/display'"
for _ in $(seq 50); do [ -s "$run/display" ] && break; sleep 0.2; done
[ -s "$run/display" ] || { echo "no screen, see $out/sway.log"; exit 1; }
HOME="$run" DISPLAY=$(cat "$run/display") OFFROAD_CHECK="$out" OFFROAD_PARTS="$part" OFFROAD_SETTINGS=${SET:-} "$game" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "$log" > /dev/null 2>&1 & player=$!
for _ in $(seq "$most"); do
    sleep 1
    grep -qE '^DRIVECHECK (PASSED|FAILED)' "$log" 2>/dev/null && break
    kill -0 $player 2>/dev/null || break
done
grep -E '^DRIVECHECK|Exception|^Shader' "$log" | cut -c1-400
grep -q '^DRIVECHECK PASSED' "$log" || { echo "NO PASS, see $log"; exit 1; }
