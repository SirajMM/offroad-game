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
#   For the session of docs/plans/picture-and-heat.md:
#   tools/phone-check.sh ready               only looks: heat, battery, light, other conditions, and what this phone tells about its graphics chip
#   tools/phone-check.sh session <dev> <rel> ready, backup, and both apps of the same commit installed; the release check stands beside the game
#   tools/phone-check.sh levels              eight ways to draw at three places by turns, with the clock of the graphics chip. Pictures of all eight
#   tools/phone-check.sh blind               four drives by hand at 75 and 85 %, in an order nobody is told; asks, and says at the end what was right
#   tools/phone-check.sh turns [rounds]      the Forest Track by itself: nothing on trial, each trial alone, all of them
#   tools/phone-check.sh unplugged [minutes] starts the long drive, to go on without a cable; then
#   tools/phone-check.sh collect             reads what the phone wrote meanwhile
#   tools/phone-check.sh memory              what fills the memory, and what Android counts
#   tools/phone-check.sh grow <minutes>      memory of the release check once a minute, while somebody plays
#
# ADB chooses the adb program, ANDROID_SERIAL the device, OUT the folder for results and backups (never inside the repository).
# SET chooses the settings of a run: "usual" (when nothing is said), "NewTyres=2,Rain=1" by the names in Options.cs, or "own" for what the player has chosen
# on the phone. SCALE=0.75 keeps the resolution. Every run says both in its first lines.
set -u
SET=${SET:-usual}
SCALE=${SCALE:-}
HERE=$(cd "$(dirname "$0")" && pwd)
ONPHONE=/data/local/tmp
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
    # Over Wi-Fi adb calls the phone by its address, so the phone itself is asked: the same phone, the same backup.
    local own; own=$(sh_ getprop ro.serialno)
    ID=$(echo "${own:-$serial} $(sh_ getprop ro.product.model)" | sha256sum | cut -c1-12)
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
    local more=
    [ "$SET" = own ] || more="-e settings $SET"
    [ -z "$SCALE" ] || more="$more -e scale $SCALE"
    sh_ am force-stop $P
    a logcat -c; a logcat -b crash -c
    sh_ am start -n $GAME -e offroad "$1" $more > /dev/null
}

watch() { # watch <seconds> <seconds between looks at the heat> [log]: the loop on the phone, which needs no cable
    unwatch
    a push "$HERE/phone-watch.sh" $ONPHONE/offroad-watch.sh > /dev/null 2>&1 || { say "the loop could not be copied to the phone"; return 1; }
    sh_ "rm -f $ONPHONE/offroad-stop $ONPHONE/offroad-watch.txt $ONPHONE/offroad-game.log; setsid sh $ONPHONE/offroad-watch.sh $ONPHONE $P $1 $2 ${3:-} > /dev/null 2>&1 < /dev/null &"
    sleep 2
    sh_ "cat $ONPHONE/offroad-watch.txt" | grep -q "^g" || { say "the loop does not run on this phone"; return 1; }
}

unwatch() { # ends it and waits until it has
    local i
    [ -n "$(sh_ "ls $ONPHONE/offroad-watch.pid 2>/dev/null")" ] || return 0
    sh_ "touch $ONPHONE/offroad-stop"
    for i in 1 2 3 4 5 6 7 8; do [ -n "$(sh_ "ls $ONPHONE/offroad-watch.pid 2>/dev/null")" ] || return 0; sleep 1; done
    sh_ "rm -f $ONPHONE/offroad-watch.pid" # it was ended by Android and could not clean up
}

fetch() { a pull "$ONPHONE/$1" "$2" > /dev/null 2>&1; }

# A look has the full second only, so one counts when all of that second lies within.
# Puts the clock of the graphics chip beside the lines of the game: work for one picture = clock x load x time for a picture. Compare that, not the milliseconds.
cycles() { # cycles <log of the game> <file of the loop>
    awk '
        FNR == NR { if ($1 == "g" && $3 != "-") { n++; at[n] = $2; mhz[n] = $3; busy[n] = $4; most[n] = $5 } else if ($1 == "h") { heat[++k] = $2; status[k] = $3; skin[k] = $4 } next }
        /DRIVECHECK meter / && /frames a second/ && / from [0-9]+ to [0-9]+/ {
            name = $0; sub(/.*DRIVECHECK meter /, "", name); sub(/: [0-9]+ s, .*/, "", name)
            match($0, / from [0-9]+ to [0-9]+/); split(substr($0, RSTART), w, " "); from = w[2] / 1000; to = w[4] / 1000
            match($0, /s, [0-9.]+ frames a second/); split(substr($0, RSTART), f, " "); fps = f[2]
            gpu = "-"; if (match($0, /GPU ms: mean [0-9.]+/)) { split(substr($0, RSTART), g, " "); gpu = g[4] + 0 }
            c = b = m = u = bad = 0; for (i = 1; i <= n; i++) if (at[i] >= from && at[i] + 1 <= to) { c++; b += busy[i]; m += mhz[i]; u += mhz[i] * busy[i] / 100; if (busy[i] == "-") bad = 1 }
            s = "-"; for (i = 1; i <= k; i++) if (heat[i] <= to) s = status[i] " " skin[i]
            if (!head++) printf "%-44s %7s %7s %6s %6s %16s %s\n", "", "fps", "GPU ms", "MHz", "busy %", "million cycles", "status, skin C"
            if (c && !bad && fps > 0) printf "%-44s %7s %7s %6.0f %6.0f %16.2f %s\n", name, fps, gpu, m / c, b / c, u / c / fps, s
            else printf "%-44s %7s %7s %6s %6s %16s %s\n", name, fps, gpu, "-", "-", "not known", s
        }' "$2" "$1"
}

memory() { # by category. "Counted by Android" is what Android 17 and Google Play limit: memory without a file behind it, and what of it is swapped out
    local pid; pid=$(sh_ pidof $P)
    sh_ dumpsys meminfo $P | sed -n '/App Summary/,/TOTAL SWAP/p'
    sh_ run-as $P cat "/proc/$pid/status" | awk '/^(RssAnon|VmSwap|RssFile|RssShmem):/{printf "%s %d MB  ", $1, $2/1024; if ($1 ~ /Anon|Swap/) s+=$2} END{printf "counted by Android: %d MB\n", s/1024}'
}

look() { # is this phone ready to be measured? Changes nothing. Says no only where a measurement would be worth nothing
    local bad=0 level heat light air plugged
    ok() { echo "  ok   $*"; }
    no() { echo "  NOT  $*"; bad=1; }
    echo "$(sh_ getprop ro.product.model), Android $(sh_ getprop ro.build.version.release), API $(sh_ getprop ro.build.version.sdk)"
    level=$(sh_ dumpsys battery | grep -m1 -E '^ +level:' | grep -oE '[0-9]+')
    heat=$(sh_ dumpsys thermalservice | grep -m1 'Thermal Status' | grep -oE '[0-9]+')
    plugged=$(sh_ dumpsys battery | grep -c "powered: true")
    [ "${heat:-9}" = 0 ] && ok "thermal status 0" || no "thermal status ${heat:-not known}: let it cool down"
    [ "${level:-0}" -ge 80 ] && ok "battery $level %" || no "battery ${level:-not known} %, wanted 80"
    [ "$(sh_ settings get system screen_brightness_mode)" = 0 ] && ok "light of the screen is fixed at $(sh_ settings get system screen_brightness)" || no "the light of the screen changes by itself: fix it at half"
    [ "$(sh_ settings get global airplane_mode_on)" = 1 ] && ok "flight mode" || no "flight mode is off"
    [ "$(sh_ settings get global low_power)" = 0 ] && ok "no battery saver" || no "the battery saver is on"
    [ -n "$(sh_ "cat /sys/kernel/gpu/gpu_clock /sys/class/kgsl/kgsl-3d0/gpuclk /sys/class/misc/mali0/device/clock 2>/dev/null" | grep -m1 -E '^[0-9]+')" ] && ok "the clock of the graphics chip can be read" || no "the clock of the graphics chip cannot be read: times cannot be compared"
    [ "$(sh_ getprop ro.build.version.sdk)" -ge 30 ] 2>/dev/null && ok "Android can be asked for headroom; whether it answers is in the first lines of a run" || echo "  -    too old for headroom"
    echo "  -    $(sh_ df -h /data | tail -1 | awk '{print $4}') free, $([ "$plugged" = 0 ] && echo "not charging" || echo "charging")"
    echo "  -    to be seen by a person: room 20 to 24 degrees and written down, no case, other apps closed"
    return $bad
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
    local file=$OUT/$1-$(date +%H%M%S).log until=$((SECONDS + ${2:-600})) next=$SECONDS end=${3:-DRIVECHECK ($1 )?(PASSED|FAILED)}
    [ -z "${WATCH:-}" ] || watch "$((${2:-600} + 60))" "$WATCH"
    begin "$1"
    say "$1, settings $SET${SCALE:+, resolution kept at $SCALE}: $(state)" | tee "$file"
    timeout "$((${2:-600} + 60))" "$ADB" logcat -v time Unity:V '*:S' >> "$file" < /dev/null & local reader=$!
    while [ $SECONDS -lt $until ]; do
        sleep 2
        grep -qE "$end" "$file" && break
        [ $SECONDS -ge $next ] && { next=$((SECONDS + 30)); [ "$(a get-state 2>/dev/null)" = device ] || { say "THE PHONE IS GONE: nothing of this run counts" | tee -a "$file"; kill $reader 2> /dev/null; return 1; }; say "state: $(state)" >> "$file"; running || { sleep 3; running || { say "the app is no longer running"; break; }; }; }
    done
    sleep 1; kill $reader 2> /dev/null; wait $reader 2> /dev/null
    say "end: $(state)" >> "$file"
    [ -n "${QUIET:-}" ] && grep -oE "DRIVECHECK (FAIL|PASS|levels).*" "$file" | cut -c1-${WIDTH:-400} || grep -oE "DRIVECHECK.*" "$file" | cut -c1-${WIDTH:-400}
    grep "DRIVECHECK" "$file" | grep -qvE "DRIVECHECK (PASSED|FAILED)" || say "NOTHING RAN, NOT A PASS: is there a part called $1 in this build?"
    if [ -n "${WATCH:-}" ]; then unwatch; fetch offroad-watch.txt "${file%.log}.watch" && cycles "$file" "${file%.log}.watch" | tee "${file%.log}.cycles"; fi
    LAST=$file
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
ready) device; look && echo "Ready." || { echo "Not ready."; exit 1; } ;;
session)
    [ -f "${2:-}" ] && [ -f "${3:-}" ] || { echo "Both apps are needed: $0 session <development APK> <release check APK>"; exit 1; }
    device
    look || [ "${ANYWAY:-}" = yes ] || { echo "Not ready. ANYWAY=yes goes on, for a try and not for figures."; exit 1; }
    "$0" backup > "$OUT/session-backup.txt" || { cat "$OUT/session-backup.txt"; exit 1; }
    grep "compared with the phone" "$OUT/session-backup.txt"
    backup now
    for apk in "$2" "$3"; do
        answer=$(a install -r "$apk" 2>&1 | tail -1) # an update; if Android refuses it, stop and ask, never uninstall
        echo "$(basename "$apk"), $(sha256sum "$apk" | cut -c1-12): $answer"
        case "$answer" in *Success*) ;; *) echo "STOPPED. Nothing was uninstalled."; exit 1 ;; esac
    done
    [ -n "$(sh_ pm path $P.releasecheck)" ] || { echo "STOPPED: the release check is not there beside the game."; exit 1; }
    echo "Now: $0 levels"
    ;;
levels)
    device; backup
    WATCH=30 QUIET=yes WIDTH=200 run levels 900
    echo "The middle of three rounds:"
    # By place and way: the three rounds next to each other, and the middle one.
    awk '/ level|^level/ && /round/ { split($0, p, "; round [0-9]+"); rest = p[2]; split(rest, v, " "); if (v[5] != "not") all[p[1]] = all[p[1]] " " v[5] } END { for (n in all) { c = split(all[n], x, " "); for (i = 1; i <= c; i++) for (j = i + 1; j <= c; j++) if (x[j] + 0 < x[i] + 0) { t = x[i]; x[i] = x[j]; x[j] = t } printf "%-44s %8.2f million cycles, from %.2f to %.2f\n", n, x[int((c + 1) / 2)], x[1], x[c] } }' "${LAST%.log}.cycles" | sort | tee "${LAST%.log}.middle"
    for i in 1 2 3 4 5 6 7 8; do a pull "$FILES/level-$i.png" "${LAST%.log}-$i.png" > /dev/null 2>&1 && sh_ rm -f "$FILES/level-$i.png"; done
    grep -oE "DRIVECHECK picture level.*" "$LAST" | sed "s#DRIVECHECK picture level-#${LAST%.log}-#"
    ;;
blind)
    device; backup
    file=$OUT/blind-$(date +%H%M%S).txt right=0 pairs=0
    echo "Four drives of three minutes along the Forest Track, two and two. In each pair one is sharper. Steering as in SET, for example SET=SteerBySlider=2."
    for pair in 1 2; do
        order=$(printf '0.75\n0.85\n' | shuf | tr '\n' ' ')
        for scale in $order; do
            read -r -p "Take the phone. Enter begins the next drive: " _
            SCALE=$scale begin blind
            wait_for "DRIVECHECK (PASSED|FAILED)" "${BLIND:-300}" || exit 1
            log | grep -oE "DRIVECHECK (PASS|FAIL).*(kept|settings).*" >> "$file"
            sh_ am force-stop $P
        done
        answer=
        while [ "$answer" != 1 ] && [ "$answer" != 2 ] && [ "$answer" != 0 ]; do read -r -p "Which of the two was sharper, 1 or 2? 0 for no difference: " answer || exit 1; done
        sharper=1; [ "${order%% *}" = 0.85 ] || sharper=2
        echo "pair $pair: $order, said $answer, sharper was $sharper" >> "$file"
        pairs=$((pairs + 1)); [ "$answer" = $sharper ] && right=$((right + 1))
    done
    ! grep "DRIVECHECK FAIL" "$file" || echo "A drive was not as asked: this says nothing."
    echo "$right of $pairs right. $([ $right = 2 ] && echo "The difference can be seen; one in four gets this by guessing." || echo "Not seen for certain.")" | tee -a "$file"
    grep "^pair" "$file"
    ;;
turns)
    device; backup
    file=$OUT/turns-$(date +%H%M%S).txt
    SCALE=${SCALE:-0.75}
    for round in $(seq "${2:-2}"); do
        for one in usual NewTruck=1 NewForest=1 NewTyres=2 Ruts=2 DayTime=1,Rain=1 NewTruck=1,NewForest=1,NewTyres=2,Ruts=2,DayTime=1,Rain=1; do
            echo "== round $round, $one"
            SET=$one WATCH=30 QUIET=yes run track 400
            tail -n +2 "${LAST%.log}.cycles" | sed "s/^Forest Track */round $round, $one: /" >> "$file"
            grep -q "DRIVECHECK PASSED" "$LAST" || echo "round $round, $one: DOES NOT COUNT, see $LAST" >> "$file"
        done
    done
    echo "fps, GPU ms, MHz, busy %, million cycles a picture, status, skin C:"; cat "$file"
    ;;
unplugged)
    device; backup
    minutes=${2:-20}
    sh_ am force-stop $P
    watch $((minutes * 60 + 900)) 5 log || exit 1 # before the game, so that its first lines are kept too
    begin "play$minutes"
    wait_for "DRIVECHECK" 90 || exit 1
    echo "$minutes $SET $(date +%s)" > "$OUT/unplugged-now"
    say "It drives. Pull out the cable now, and put it back after $((minutes + 3)) minutes. Then: $0 collect"
    ;;
collect)
    device
    [ -e "$OUT/unplugged-now" ] || { echo "No drive was started with: $0 unplugged"; exit 1; }
    read -r minutes set since < "$OUT/unplugged-now"
    file=$OUT/unplugged-$(date +%H%M%S)
    fetch offroad-game.log "$file.log" && fetch offroad-watch.txt "$file.watch" || { echo "The phone has no files of the drive."; exit 1; }
    grep -qE "DRIVECHECK (PASSED|FAILED)" "$file.log" || { say "The drive is not at its end yet, or the loop was ended by Android. Last line: $(tail -1 "$file.watch"). Nothing was deleted."; exit 1; }
    unwatch
    grep -oE "DRIVECHECK (PASS|FAIL).*" "$file.log" | cut -c1-200
    cycles "$file.log" "$file.watch" | tee "$file.cycles"
    awk -v minutes="$minutes" '
        $1 == "h" { if (!n++) { from = $2; first = $5; cold = $4 } last = $5; to = $2; if ($3 + 0 > worst) worst = $3 + 0; if ($4 + 0 > hot) hot = $4 + 0; if ($2 - before > gap && before) gap = $2 - before; before = $2; if ($7) cable++ }
        END { printf "%d minutes watched, longest gap %d s, plugged in for %d %% of it. Battery %s to %s %%. Skin %s to at most %s C, worst thermal status %d.\n", (to - from) / 60, gap, cable * 100 / n, first, last, cold, hot, worst
              if (to - from < minutes * 60) print "SHORTER THAN THE DRIVE: Android ended the loop. Use Wi-Fi instead: docs/testing.md"
              if (cable * 10 > n * 3) print "MOSTLY AT THE CABLE: this is no unplugged drive" }' "$file.watch" | tee "$file.sum"
    python3 "$HERE/phone_verdict.py" "$file.log" "$file.watch" | tee "$file.verdict" # each limit: kept, broken or not measured
    sh_ am force-stop $P
    sh_ "rm -f $ONPHONE/offroad-watch.sh $ONPHONE/offroad-watch.txt $ONPHONE/offroad-game.log $ONPHONE/offroad-stop"
    rm -f "$OUT/unplugged-now"
    say "$file.*, settings $set"
    ;;
memory)
    device; backup
    sh_ am memory-limiter status | head -20
    { sh_ grep MemTotal /proc/meminfo; ( sleep 25; while running; do echo "== $(date +%T)"; memory; sleep 25; done ) & run memory 900; wait; } | tee "$OUT/memory-$(date +%F-%H%M%S).txt" ;;
grow)
    device
    P=$P.releasecheck
    running || { echo "Start the release check on the phone first, and drive."; exit 1; }
    file=$OUT/grow-$(date +%H%M%S).txt
    for i in $(seq 0 "${2:-65}"); do
        running || { say "it is no longer running" | tee -a "$file"; break; }
        echo "$i $(sh_ dumpsys meminfo $P | awk '/TOTAL PSS:/{printf "%.1f", $3/1024}') $(state | grep -oE 'thermal status [0-9]+')" | tee -a "$file"
        [ "$i" = "${2:-65}" ] || sleep 60
    done
    awk '$2 + 0 > 0 { n++; m[n] = $2; at[n] = $1 } END { for (i = 1; i <= n && at[n] - at[i] > 20; i++); printf "The last %d minutes added %.1f MB (all memory, PSS). The aim is less than 5 in 20 minutes.\n", at[n] - at[i], m[n] - m[i] }' "$file"
    ;;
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
*) sed -n '2,/^set -u/p' "$0" | sed '$d'; exit 1 ;;
esac
