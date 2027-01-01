#!/usr/bin/env bash
# Tries tools/phone-check.sh against a stand-in for a phone: a folder and a program that answers like adb. Shows that the script does what it says and leaves
# the player's files alone. It does NOT show that a real phone answers the same way.   tools/phone-check-test.sh
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
W=$(mktemp -d)
trap 'touch "$W/data/local/tmp/offroad-stop"; sleep 1.5; rm -r "$W"' EXIT
P=com.offroad.prototype
mkdir -p "$W"/{bin,out,sys/kernel/gpu,data/local/tmp,sdcard/Android/data/$P/files,app/shared_prefs}
SAVES=$W/sdcard/Android/data/$P/files
echo '{"money":1234}' > "$SAVES/progress.save"; echo '{"money":1200}' > "$SAVES/progress.save.bak"
echo '<string name="Offroad.Old">7</string>' > "$W/app/shared_prefs/$P.v2.playerprefs.xml"
echo 295 > "$W/sys/kernel/gpu/gpu_clock"; echo "78 %" > "$W/sys/kernel/gpu/gpu_busy"; echo 719 > "$W/sys/kernel/gpu/gpu_max_clock"
echo one > "$W/dev.apk"; echo two > "$W/rel.apk"; echo old > "$W/installed.apk"; echo 1 > "$W/plugged"; echo 0 > "$W/status"; echo $P > "$W/packages"

# The programs of the phone. Paths of the phone lead into the folder.
cat > "$W/bin/adb" <<'X'
#!/usr/bin/env bash
W=$(cd "$(dirname "$0")/.." && pwd)
echo "$*" >> "$W/asked"
in_phone() { sed "s#/sdcard/#$W/sdcard/#g; s#/data/local/tmp#$W/data/local/tmp#g; s#/sys/#$W/sys/#g" <<< "$1"; }
[ -e "$W/gone" ] && exit 1
case "$1" in
get-state) echo device ;;
get-serialno) echo "${ADDRESS:-STANDIN01}" ;;
shell) shift; cd "$W" && PATH=$W/phone:$PATH W=$W bash -c "$(in_phone "$*")" ;;
exec-out) shift; cd "$W" && PATH=$W/phone:$PATH W=$W bash -c "$(in_phone "$*")" ;;
push) sed "s#/sys/#$W/sys/#g; s#/proc/#$W/proc/#g" "$2" > "$(in_phone "$3")" ;;
pull) from=$(in_phone "$2"); [ -e "$from" ] || exit 1; cp -r "$from" "$3" ;;
install) [ -e "$W/refuse" ] && { echo "Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE]"; exit 1; }; cp "${@: -1}" "$W/installed-${#}.apk"; case "${@: -1}" in *rel*) echo com.offroad.prototype.releasecheck >> "$W/packages" ;; esac; echo Success ;;
logcat) case "$*" in *-c*) : > "$W/log" ;; *-d*crash*) ;; *-d*) cat "$W/log" ;; *) PATH=$W/phone:$PATH W=$W logcat ;; esac ;;
esac
X
mkdir "$W/phone"
phone() { { echo '#!/usr/bin/env bash'; cat; } > "$W/phone/$1"; chmod +x "$W/phone/$1"; }
phone logcat <<'X'
exec tail -n +1 -f "$W/log"
X
phone getprop <<'X'
case "$1" in ro.serialno) echo STANDIN01 ;; ro.product.model) echo "Stand-in" ;; ro.build.version.sdk) echo 37 ;; ro.build.version.release) echo 17 ;; esac
X
phone settings <<'X'
case "$3 $4" in *brightness_mode*) cat "$W/light" 2> /dev/null || echo 0 ;; *brightness*) echo 128 ;; *airplane*) echo 1 ;; *low_power*) echo 0 ;; esac
X
phone pidof <<'X'
[ -e "$W/running" ] && cat "$W/running"
X
phone pm <<'X'
[ "$1" = path ] && grep -qx "$2" "$W/packages" && echo "package:$W/installed.apk"
X
phone run-as <<'X'
shift; cd "$W/app"
case "$1" in id) echo "uid=10001" ;; sh) shift 2; eval "$*" ;; *) "$@" ;; esac
X
phone dumpsys <<'X'
case "$1" in
battery) [ "$(cat "$W/plugged")" = 1 ] && echo "  AC powered: true"; echo "  level: 91"; echo "  temperature: 312" ;;
thermalservice) echo "Thermal Status: $(cat "$W/status")"; echo "  Temperature{mValue=33.4, mType=3, mName=SKIN, mStatus=0}" ;;
meminfo) n=$(cat "$W/grown" 2> /dev/null || echo 300000); echo $((n + 1024)) > "$W/grown"; echo " App Summary"; echo "  TOTAL PSS: $n  TOTAL RSS: 1 TOTAL SWAP PSS: 0" ;;
package) echo "versionName=0" ;;
esac
X
# The game: writes what the parts write, in a second or so. "Not kept" is a phone on which a setting went off by itself.
phone am <<'X'
case "$1" in
force-stop) rm -f "$W/running" ;;
start)
    echo 4242 > "$W/running"; part= set= scale=
    while [ $# -gt 0 ]; do [ "$1" = -e ] && { case "$2" in offroad) part=$3 ;; settings) set=$3 ;; scale) scale=$3 ;; esac; shift 2; }; shift; done
    echo "$part|$set|$scale" >> "$W/started"
    line() { echo "12-31 10:00:00.000 I/Unity   (4242): DRIVECHECK $*" >> "$W/log"; }
    now() { date +%s%3N; }
    meter() { local f=$(now); sleep "$2"; line "meter $1: ${2%.*} s, 60.0 frames a second, scale 0.75 | frame ms: mean 16.7, median 16.7, 95 % 17.0, worst 20.0, 99 % 18.0, late 0.00 % | main thread ms: mean 5.0 | GPU ms: mean 13.1, median 13.0 | heat: status 0, headroom 0.50 now, 0.55 in 10 s | from $f to $(now)"; }
    if [ -n "$part" ] && [ "$part" != nothing ]; then ( # "if", or the shell around it keeps the pipe open and starting takes as long as the drive
        line "PASS this run has the settings it was started with [$set]"
        case "$part" in
        levels) for r in 1 2 3; do for w in USUAL "75 % with FSR"; do meter "level Forest Track; $w; round $r" 2.5; done; done; for i in 1 2 3 4 5 6 7 8; do echo picture > "$W/sdcard/Android/data/com.offroad.prototype/files/level-$i.png"; line "picture level-$i.png: way $i"; done ;;
        play*) meter "minute 1" 3; meter "minute 2" 3 ;;
        *) meter "Forest Track" 2.5; [ -e "$W/notkept" ] && line "FAIL it kept what it was started with to the end [NewForest 0]" || line "PASS it kept what it was started with to the end [$set]" ;;
        esac
        [ -e "$W/slow" ] && sleep 60
        [ -e "$W/notkept" ] && line FAILED || line PASSED
    ) > /dev/null 2>&1 < /dev/null & fi
    [ "$part" = nothing ] && line PASSED
    ;;
esac
exit 0
X
chmod +x "$W/bin/adb"
check() { ADB=$W/bin/adb OUT=$W/out ANDROID_SERIAL= "$HERE/phone-check.sh" "$@" 2>&1; }
good=0 bad=0
is() { if [ "$2" = yes ]; then good=$((good + 1)); echo "PASS $1"; else bad=$((bad + 1)); echo "FAIL $1"; [ -z "${3:-}" ] || echo "$3" | sed 's/^/     /' | tail -25; fi; }
has() { grep -qE "$2" <<< "$1" && echo yes || echo no; }
before=$(cat "$SAVES"/progress.save* "$W/app/shared_prefs/"* | md5sum)

t=$(check levels); is "without a backup nothing is started" "$([ ! -e "$W/started" ] && has "$t" "STOPPED: there is no usable backup")" "$t"
t=$(check ready); is "a phone that is ready is called ready" "$(has "$t" '^Ready')" "$t"
echo 2 > "$W/status"; echo 1 > "$W/light"; t=$(check ready); is "a warm phone, or light that changes, is not" "$([ "$(grep -c 'NOT ' <<< "$t")" = 2 ] && has "$t" '^Not ready')" "$t"
t=$(check session "$W/dev.apk" "$W/rel.apk"); is "then no session begins" "$(grep -q '^install' "$W/asked" && echo no || has "$t" 'Not ready')" "$t"
echo 0 > "$W/status"; rm "$W/light"
t=$(check session "$W/dev.apk" "$W/none.apk"); is "a session needs both apps" "$(grep -q '^install' "$W/asked" && echo no || has "$t" 'Both apps')" "$t"
touch "$W/refuse"; t=$(check session "$W/dev.apk" "$W/rel.apk"); is "a refused update ends it" "$(has "$t" 'STOPPED. Nothing was uninstalled')" "$t"; rm "$W/refuse"
t=$(check session "$W/dev.apk" "$W/rel.apk"); is "a session makes a backup and installs both" "$([ "$(grep -c Success <<< "$t")" = 2 ] && has "$t" 'Now: .* levels')" "$t"
t=$(ADDRESS=192.0.2.7:5555 check same); is "over Wi-Fi it is still the same phone with the same backup" "$(has "$t" 'unchanged since the backup')" "$t"

t=$(check levels); is "levels: the clock stands beside each way" "$([ "$(grep -c '295     78             3.83 0 33.4' <<< "$t")" = 6 ] && [ "$(grep -c '3.83 million cycles, from 3.83 to 3.83' <<< "$t")" = 2 ] && echo yes)" "$t"
is "levels: eight pictures are here and no longer on the phone" "$([ "$(ls "$W"/out/levels-*-[1-8].png | wc -l)" = 8 ] && ! ls "$SAVES" | grep -q level && echo yes)"
is "the loop on the phone has ended" "$([ ! -e "$W/data/local/tmp/offroad-watch.pid" ] && echo yes)"
is "a run says its settings to the game" "$([ "$(tail -1 "$W/started")" = "levels|usual|" ] && echo yes)" "$(cat "$W/started")"
SET=own SCALE= check run track 30 > /dev/null; is "or leaves the player's own" "$([ "$(tail -1 "$W/started")" = "track||" ] && echo yes)" "$(tail -1 "$W/started")"
t=$(check run nothing 20); is "a part that does nothing is no pass" "$(has "$t" 'NOTHING RAN')" "$t"

: > "$W/started"; t=$(check turns 1); is "turns: seven drives, one after the other, at one resolution" "$([ "$(sort -u "$W/started" | wc -l)" = 7 ] && [ "$(grep -c '|0.75$' "$W/started")" = 7 ] && [ "$(grep -cE '^round 1, .*3.83' <<< "$t")" = 7 ] && echo yes)" "$t"
touch "$W/notkept"; t=$(check turns 1); is "turns: a setting that went off by itself does not count" "$([ "$(grep -c 'DOES NOT COUNT' <<< "$t")" = 7 ] && echo yes)" "$t"; rm "$W/notkept"

: > "$W/started"; t=$(printf '\n\n1\n\n\n2\n' | check blind); orders=$(cut -d'|' -f3 "$W/started" | tr '\n' ' ')
is "blind: each pair has both, and nobody is told before the end" "$([ "$(sed 's/|/ /g' <<< "$orders" | wc -w)" = 4 ] && [ "$(cut -d' ' -f1,2 <<< "$orders" | tr ' ' '\n' | sort -u | wc -l)" = 2 ] && [ "$(cut -d' ' -f3,4 <<< "$orders" | tr ' ' '\n' | sort -u | wc -l)" = 2 ] && ! sed '/ right\. /,$d' <<< "$t" | grep -q "0\.[78]5" && echo yes)" "$t"
want=0; [ "$(cut -d' ' -f1 <<< "$orders")" = 0.85 ] && want=$((want + 1)); [ "$(cut -d' ' -f4 <<< "$orders")" = 0.85 ] && want=$((want + 1))
is "blind: what was right is counted right" "$(has "$t" "^$want of 2 right")" "$t"

t=$(check unplugged 0); is "unplugged: says when to pull out the cable" "$(has "$t" 'Pull out the cable now')" "$t"
echo 0 > "$W/plugged"; sleep 10; echo 1 > "$W/plugged"
t=$(check collect); is "collect: the drive, its clock and its heat are read" "$(has "$t" 'minute 2 .*3.83' | grep -q yes && has "$t" 'Skin 33.4 to at most 33.4 C, worst thermal status 0')" "$t"
is "collect: each limit gets an answer, and a short drive is no pass" "$(has "$t" 'Heat, unplugged .*needs 20 minutes' | grep -q yes && has "$t" '[0-9]+ kept, [0-9]+ broken, [1-9][0-9]* not measured')" "$t"
is "collect: nothing of ours stays on the phone" "$([ -z "$(ls "$W/data/local/tmp")" ] && echo yes)" "$(ls "$W/data/local/tmp")"
t=$(check collect); is "collect: twice says so" "$(has "$t" 'No drive was started')" "$t"

touch "$W/slow"; (sleep 12; touch "$W/gone") & t=$(check run track 45); rm "$W/gone"; is "a phone that is gone is no result" "$(has "$t" 'THE PHONE IS GONE')" "$t"
is "the player's progress is untouched" "$([ "$(cat "$SAVES"/progress.save* "$W/app/shared_prefs/"* | md5sum)" = "$before" ] && echo yes)"
is "nothing was ever uninstalled or cleared" "$(grep -qE '^uninstall|pm (uninstall|clear)' "$W/asked" && echo no || echo yes)"
is "the serial number stands in no file" "$(grep -rq STANDIN01 "$W/out" && echo no || echo yes)"
echo "$good passed, $bad failed, with a stand-in for the phone"
[ $bad = 0 ]
