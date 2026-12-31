# Runs ON THE PHONE, started by phone-check.sh, and goes on without a cable. Writes one line for each look into a file and ends by itself.
#   sh phone-watch.sh <folder> <app> <seconds> <seconds between looks at the heat> [log]
# Lines: "g <time> <MHz> <busy %> <highest MHz allowed>" every second, "h <time> <status> <skin C> <battery %> <battery C> <plugged 0|1> <memory MB>".
# "-" is what this phone does not say. With "log" the lines of the game are kept too, in the phone's own way.
D=$1; P=$2; END=$(($(date +%s) + $3)); EVERY=$4
echo $$ > $D/offroad-watch.pid
if [ "$5" = log ]; then logcat -v time Unity:V '*:S' > $D/offroad-game.log & LOG=$!; fi
first() { for f in "$@"; do [ -r "$f" ] && { echo "$f"; return; }; done; }
CLOCK=$(first /sys/kernel/gpu/gpu_clock /sys/class/kgsl/kgsl-3d0/gpuclk /sys/class/misc/mali0/device/clock)
BUSY=$(first /sys/kernel/gpu/gpu_busy /sys/class/kgsl/kgsl-3d0/gpu_busy_percentage /sys/class/misc/mali0/device/utilization)
MOST=$(first /sys/kernel/gpu/gpu_max_clock /sys/class/kgsl/kgsl-3d0/max_gpuclk /sys/class/misc/mali0/device/max_clock)
# In MHz, whether the file has Hz, kHz or MHz.
mhz() { [ -n "$1" ] && read -r v rest < "$1" || { echo -; return; }; case "$v" in ''|*[!0-9]*) echo -; return ;; esac; [ $v -gt 10000000 ] && v=$((v / 1000)); [ $v -gt 10000 ] && v=$((v / 1000)); echo $v; }
part() { [ -n "$1" ] && read -r v rest < "$1" || { echo -; return; }; v=${v%\%}; echo ${v:--}; }
heat() {
    t=$(dumpsys thermalservice); b=$(dumpsys battery)
    status=$(echo "$t" | grep -m1 'Thermal Status' | grep -oE '[0-9]+'); skin=$(echo "$t" | grep -oE 'mValue=[0-9.]+, mType=3' | head -1 | grep -oE '[0-9.]+' | head -1)
    level=$(echo "$b" | grep -m1 -E '^ +level:' | grep -oE '[0-9]+'); warm=$(echo "$b" | grep -m1 -E '^ +temperature:' | grep -oE '[0-9]+')
    case "$b" in *"powered: true"*) plugged=1 ;; *) plugged=0 ;; esac
    pid=$(pidof $P); mb=
    [ -n "$pid" ] && mb=$(run-as $P cat /proc/$pid/status 2>/dev/null | awk '/^(RssAnon|VmSwap):/{s+=$2} END{if (s) printf "%d", s/1024}')
    [ -n "$warm" ] && warm=$((warm / 10)).$((warm % 10))
    echo "h $(date +%s) ${status:--} ${skin:--} ${level:--} ${warm:--} $plugged ${mb:--}"
}
next=0
while now=$(date +%s); [ $now -lt $END ] && [ ! -e $D/offroad-stop ]; do
    echo "g $now $(mhz "$CLOCK") $(part "$BUSY") $(mhz "$MOST")"
    [ $now -ge $next ] && { next=$((now + EVERY)); heat; }
    sleep 1
done > $D/offroad-watch.txt
[ -n "$LOG" ] && kill $LOG
rm -f $D/offroad-watch.pid
