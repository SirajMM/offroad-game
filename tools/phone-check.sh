#!/usr/bin/env bash
# Runs the tests of a development build on one connected phone or emulator, and keeps what they say.
# The player's progress is backed up first and never touched by a test. Nothing is ever uninstalled.
#
#   tools/phone-check.sh backup              copy saved progress and the installed app to a folder outside the repository.
#                                            Everything below stops without a whole backup of the same device from today
#   tools/phone-check.sh install <apk>       update the app; only when the backup has exactly the progress of now
#   tools/phone-check.sh migrate             first normal start: is old progress taken over?
#   tools/phone-check.sh run <part> [s]      one test part, for example save-stand; waits at most s seconds
#   tools/phone-check.sh restore             all restart tests
#   tools/phone-check.sh life                leaving, locking and coming back, ended in the background, ended by swiping away
#   tools/phone-check.sh kill <times>        ended while it is writing
#   tools/phone-check.sh bench <times>       the benchmark drive
#   tools/phone-check.sh play <minutes>      a long mixed drive with real saves
#   tools/phone-check.sh same                is the player's progress still what it was at the backup?
#
# ADB chooses the adb program, ANDROID_SERIAL the device, OUT the folder for results and backups (never inside the repository).
set -u
ADB=${ADB:-adb}
OUT=${OUT:-$HOME/offroad-phone-check}
P=com.offroad.prototype
GAME=$P/com.unity3d.player.UnityPlayerGameActivity
FILES=/sdcard/Android/data/$P/files
DAY=$(date +%F)
BACKUP=
mkdir -p "$OUT"

a() { timeout 60 "$ADB" "$@" < /dev/null; }
sh_() { a shell "$@" 2>/dev/null | tr -d '\r'; }
log() { a logcat -d -v time Unity:V '*:S' 2>/dev/null; }
running() { [ -n "$(sh_ pidof $P)" ]; }
say() { echo "$(date +%T) $*"; }

device() { # exactly one, and always the same one from here on
    local serial
    [ "$(a get-state 2>/dev/null)" = device ] || { echo "No phone, or more than one. Connect one, unlock it and allow USB debugging, or set ANDROID_SERIAL."; exit 1; }
    serial=$(a get-serialno 2>/dev/null | tr -d '\r')
    case "$serial" in "" | unknown | *" "*) echo "The device does not say which one it is."; exit 1 ;; esac
    export ANDROID_SERIAL=$serial
    # The folder names must not show the serial number.
    ID=$(echo "$serial $(sh_ getprop ro.product.model)" | sha256sum | cut -c1-12)
}

contents() { (cd "$1" && find files shared_prefs installed.apk -type f -exec md5sum {} + | sort -k2); }

backup() { # backup [now]: finds the newest whole backup of this very device; "now": its progress must be what the phone has now
    local dir
    for dir in $(ls -d "$OUT/backup-$ID-$DAY"-* 2> /dev/null | sort -r); do
        [ -e "$dir/done" ] && [ "$(cat "$dir/device" 2> /dev/null)" = "$ID" ] && [ "$(contents "$dir")" = "$(cat "$dir/contents")" ] || continue
        [ "${1:-}" = now ] && [ "$(sums)" != "$(cat "$dir/sums")" ] && { echo "The progress on this device has changed since its last backup."; break; }
        BACKUP=$dir
        return 0
    done
    echo "STOPPED: there is no usable backup of THIS device from today. Run: $0 backup"
    exit 1
}

state() { # one line: heat, battery, memory
    echo "thermal status $(sh_ dumpsys thermalservice | grep -m1 'Thermal Status' | grep -oE '[0-9]+'), skin $(sh_ dumpsys thermalservice | grep -oE 'mValue=[0-9.]+, mType=3' | head -1 | grep -oE '[0-9.]+' | head -1), battery $(sh_ dumpsys battery | awk '/^ +level:/{l=$2} /^ +temperature:/{t=$2} /powered: true/{p="charging"} END{print l "% " t/10 " C " p}'), memory $(sh_ dumpsys meminfo $P | grep -m1 -oE 'TOTAL PSS: +[0-9]+' | awk '{printf "%d MB", $3/1024}')"
}

begin() { # begin <part>
    sh_ am force-stop $P
    a logcat -c; a logcat -b crash -c
    sh_ am start -n $GAME -e offroad "$1" > /dev/null
}

wait_for() { # wait_for <pattern> <seconds>
    local until=$((SECONDS + $2))
    while [ $SECONDS -lt $until ]; do
        log | grep -qE "$1" && return 0
        [ $((until - SECONDS)) -lt $(($2 - 15)) ] && ! running && { say "the app is no longer running"; return 1; }
        sleep 2
    done
    say "nothing after $2 s"
    return 1
}

run() { # run <part> <seconds> [pattern that ends it]
    local file=$OUT/$1-$(date +%H%M%S).log until=$((SECONDS + ${2:-600})) next=$SECONDS end=${3:-DRIVECHECK (PASSED|FAILED)}
    begin "$1"
    say "$1: $(state)" | tee "$file"
    timeout "$((${2:-600} + 60))" "$ADB" logcat -v time Unity:V '*:S' >> "$file" < /dev/null & local reader=$!
    while [ $SECONDS -lt $until ]; do
        sleep 2
        grep -qE "$end" "$file" && break
        [ $SECONDS -ge $next ] && { next=$((SECONDS + 30)); say "state: $(state)" >> "$file"; running || { sleep 3; running || { say "the app is no longer running"; break; }; }; }
    done
    sleep 1; kill $reader 2> /dev/null; wait $reader 2> /dev/null
    say "end: $(state)" >> "$file"
    grep -oE "DRIVECHECK.*" "$file" | cut -c1-${WIDTH:-400}
    say "$1: $(grep -c 'DRIVECHECK PASS ' "$file") passed, $(grep -c 'DRIVECHECK FAIL ' "$file") failed, $(grep -cE 'Exception|E/Unity' "$file") errors, $(a logcat -d -b crash 2> /dev/null | grep -c $P) crashes; $file"
    sh_ am force-stop $P
}

sums() { sh_ "cd $FILES 2>/dev/null && md5sum progress.save progress.save.bak 2>/dev/null"; sh_ "run-as $P sh -c 'cat shared_prefs/*playerprefs.xml'" | grep Offroad | sort | md5sum; }

case "${1:-}" in
backup)
    device
    BACKUP=$OUT/backup-$ID-$DAY-$(date +%H%M%S)
    mkdir -p "$BACKUP/files" "$BACKUP/shared_prefs"
    sh_ am force-stop $P
    a pull $FILES/. "$BACKUP/files" > /dev/null 2>&1
    for f in $(sh_ "run-as $P ls shared_prefs"); do a exec-out run-as $P cat "shared_prefs/$f" > "$BACKUP/shared_prefs/$f"; done
    apk=$(sh_ pm path $P | head -1 | cut -d: -f2)
    [ -n "$apk" ] && a pull "$apk" "$BACKUP/installed.apk" > /dev/null
    sh_ dumpsys package $P | grep -E 'versionName|versionCode|lastUpdateTime' > "$BACKUP/version.txt"
    sums > "$BACKUP/sums"
    # Every file must be there with the same content, or it is not a backup.
    [ -s "$BACKUP/installed.apk" ] || { echo "NOT A BACKUP: the installed app could not be copied."; exit 1; }
    sh_ "run-as $P id" | grep -q uid= || { echo "NOT A BACKUP: the installed app is no development build, so old progress cannot be read."; exit 1; }
    bad=0
    while read -r sum name; do
        [ -n "$name" ] || continue
        [ "$sum" = "$(md5sum < "$BACKUP/files/$name" 2> /dev/null | cut -d' ' -f1)" ] || { echo "missing or different: $name"; bad=1; }
    done <<< "$(sh_ "cd $FILES 2>/dev/null && find . -name 'progress*' -type f -exec md5sum {} +")"
    while read -r sum name; do
        [ -n "$name" ] || continue
        [ "$sum" = "$(md5sum < "$BACKUP/shared_prefs/$(basename "$name")" 2> /dev/null | cut -d' ' -f1)" ] || { echo "missing or different: $name"; bad=1; }
    done <<< "$(sh_ "run-as $P sh -c 'md5sum shared_prefs/*'")"
    [ $bad = 0 ] || { echo "NOT A BACKUP."; exit 1; }
    echo "$(find "$BACKUP/files" -name 'progress*' | wc -l) save files and $(ls "$BACKUP/shared_prefs" | wc -l) files with old values, compared with the phone."
    [ "$(sums)" = "$(cat "$BACKUP/sums")" ] || { echo "NOT A BACKUP: the progress changed meanwhile."; exit 1; }
    echo "$ID" > "$BACKUP/device"
    contents "$BACKUP" > "$BACKUP/contents"
    touch "$BACKUP/done"
    ls -l "$BACKUP" "$BACKUP/files" "$BACKUP/shared_prefs"
    ;;
install)
    device
    backup now
    a install -r "$2" 2>&1 | tail -1 # an update; if Android refuses it, stop and ask, never uninstall
    ;;
migrate)
    device
    backup now
    echo "old values:"; cat "$BACKUP"/shared_prefs/*playerprefs.xml 2> /dev/null | grep Offroad
    echo "file before: $(sh_ "ls -l $FILES/progress.save*")"
    sh_ am force-stop $P; a logcat -c; sh_ am start -n $GAME > /dev/null
    sleep 25; sh_ input keyevent KEYCODE_HOME; sleep 3
    echo "file now:"; sh_ "cat $FILES/progress.save"; echo
    log | grep -iE "saved progress|exception" | cut -c1-300
    sh_ am force-stop $P
    ;;
run) device; backup; run "$2" "${3:-600}" ;;
restore) device; backup; for part in save-stand save-load save-winch save-changed save-job save-again save-files start; do run $part 900; done ;;
bench) device; backup; for i in $(seq "${2:-3}"); do run phone 1500 "DRIVECHECK phone (PASSED|FAILED)"; [ "$i" = "${2:-3}" ] || { say "cooling down for ${COOL:-300} s"; sleep "${COOL:-300}"; }; done ;;
play) device; backup; run "play${2:-20}" $((${2:-20} * 60 + 900)) ;;
kill)
    device; backup
    for i in $(seq "${2:-10}"); do
        begin keep; wait_for "keep ready" 90 || continue
        sleep $((RANDOM % 3)).$((RANDOM % 1000)); sh_ am force-stop $P
        begin kept; wait_for "DRIVECHECK (PASSED|FAILED)" 90
        log | grep -oE "DRIVECHECK (PASS|FAIL) killed.*" | cut -c1-230 | tee -a "$OUT/kill-$DAY.txt"
    done
    sh_ am force-stop $P
    ;;
life)
    device; backup
    file=$OUT/life-$(date +%H%M%S).log
    back() { sh_ am start -n $GAME > /dev/null; }
    show() { log >> "$file"; log | grep -oE "DRIVECHECK (resume|meter back|meter before|PASS|FAIL).*" | grep -vE "game time|memory:" | cut -c1-${WIDTH:-330}; a logcat -c; }
    begin resume; wait_for "resume.*ready" 90 || exit 1
    sleep 12
    for away in ${AWAY:-4 20 180}; do
        say "Home for $away s"; sh_ input keyevent KEYCODE_HOME; sleep "$away"; back; sleep 22; show
    done
    say "five times quickly"; for i in 1 2 3 4 5; do sh_ input keyevent KEYCODE_HOME; sleep 1.5; back; sleep 2; done; sleep 20; show
    say "locked for 10 s"; sh_ input keyevent KEYCODE_SLEEP; sleep 10; sh_ input keyevent KEYCODE_WAKEUP; sleep 1; sh_ wm dismiss-keyguard
    for i in $(seq 30); do sh_ dumpsys window | grep -q "mDreamingLockscreen=true" || break; [ "$i" = 3 ] && say "please unlock the phone"; sleep 2; done
    sleep 22; show
    for way in background swipe; do
        sh_ input keyevent KEYCODE_HOME; sleep 3
        log >> "$file"
        if [ $way = background ]; then
            say "ended by Android in the background"; sh_ am kill $P; sleep 2
            running && { say "Android keeps it for now, trying again"; sleep 20; sh_ am kill $P; sleep 2; }
        else
            say "swiped away"; sh_ am stack remove "$(sh_ am stack list | grep $P | grep -oE 'taskId=[0-9]+' | head -1 | cut -d= -f2)"; sleep 2
        fi
        running && say "NOT ENDED: this part says nothing" || say "it is gone"
        begin resumed; wait_for "DRIVECHECK (PASSED|FAILED)" 90; show
        [ $way = background ] && { begin resume; wait_for "resume.*ready" 90; sleep 5; }
    done
    sh_ am force-stop $P
    say "$file"
    ;;
same)
    device; backup
    sums > "$OUT/sums-now"
    if diff "$BACKUP/sums" "$OUT/sums-now"; then echo "The player's progress is unchanged since the backup."; else echo "The player's progress is different from the backup (it is after the first normal start)."; exit 1; fi
    ;;
*) sed -n '2,21p' "$0"; exit 1 ;;
esac
