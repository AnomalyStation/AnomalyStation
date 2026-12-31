#!/bin/bash
# The client's frame measurement on MetaStation (docs/ai/specs/performance.md): a Release server without the lobby, the walk from the
# station's centre (fly, noclip and godmode, then --autowalk; the owner, 2026-10-29: from the spawn at the map's edge a walk mostly
# crosses space) with the frame probe, then the bench at the centre for each preset. One summary file per run.
#
#   tools/perf/walk.sh                          the walk (120 s) and the bench (20 s a preset: medium, low, medium, high, max)
#   tools/perf/walk.sh --out DIR --walk 60 --bench 0 -- --option=shadowed_lights=16     a shorter walk, no bench, extra client args
#   tools/perf/walk.sh --optimize               (the client compiles optimized in every build now; the flag is kept for old command lines)
#   tools/perf/walk.sh --at 45,133              start the walk and fly the bench at another tile (default the centre, 131,127)
#   GODOT=/path/to/godot-mono tools/perf/walk.sh     the engine binary (default godot-mono on the PATH)
#   tools/perf/walk.sh --map metastation_tall --tour    no random walk: a fixed teleport every 4 s through 14 tiles, the station's two levels in turn
#                                                (the same frames every run, for comparing two builds)
#   ANOMALY_FRAMEPROBE_MS=15 tools/perf/walk.sh     log every frame over 15 ms (default 50)
#   GODOT_ARGS="--disable-vsync" tools/perf/walk.sh     the engine's own arguments (before the game's)
#   tools/perf/walk.sh --map metastation_tall -- "--dev-after=40,tp me 131 127 2002"     another map; level switches as extra dev commands
#
# Output: DIR (default tools/perf/results/<UTC stamp>/), summary.txt is the file to read: the join's build time, the walk's
# frames (the frame probe's summary line: p50/p95/p99/max frame time, frames over 33/50/100 ms, draw calls, memory at the end) and one bench line
# per preset (the first preset overlaps the join's streaming: read the second).
#
# bash 3.2 (macOS's /bin/bash) compatible.

set -u

ROOT=$(cd "$(dirname "$0")/../.." && pwd)
OUT="$ROOT/tools/perf/results/$(date -u +%Y%m%dT%H%M%SZ)"
PORT=7791
WALK=120
BENCH=20
PRESETS=medium,low,medium,high,max
OPTIMIZE=false
AT=131,127
MAP=metastation
TOUR=false
GODOT=${GODOT:-godot-mono}
while [ $# -gt 0 ]; do
    case "$1" in
        --out) OUT=$2; shift 2 ;;
        --port) PORT=$2; shift 2 ;;
        --walk) WALK=$2; shift 2 ;;
        --bench) BENCH=$2; shift 2 ;;
        --presets) PRESETS=$2; shift 2 ;;
        --optimize) OPTIMIZE=true; shift ;;
        --at) AT=$2; shift 2 ;;
        --map) MAP=$2; shift 2 ;;
        --tour) TOUR=true; shift ;;
        --) shift; break ;;
        *) echo "unknown argument $1" >&2; exit 2 ;;
    esac
done
mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd) # the client takes absolute paths only
cd "$ROOT" || exit 1

# the server into its own folder: a server already running from src/Server/bin keeps its files locked
dotnet build src/Server -c Release --artifacts-path build/perf-server -v q -nologo > "$OUT/build.log" 2>&1 || { echo "server build failed: $OUT/build.log" >&2; exit 1; }
dotnet build godot/Anomaly.Client.csproj -v q -nologo >> "$OUT/build.log" 2>&1 || { echo "client build failed: $OUT/build.log" >&2; exit 1; }
# the client project alone again, optimized (the core projects set their own Optimize; a global one would override them), and
# back to the editor's Debug at the end
client_only() { dotnet build godot/Anomaly.Client.csproj -v q -nologo --no-incremental -p:BuildProjectReferences=false "$@" >> "$OUT/build.log" 2>&1; }
if [ "$OPTIMIZE" = true ]; then
    client_only -p:Optimize=true || { echo "optimized client build failed: $OUT/build.log" >&2; exit 1; }
fi

dotnet build/perf-server/bin/Anomaly.Server/release/Anomaly.Server.dll --realtime --map "$MAP" --port "$PORT" --no-lobby > "$OUT/server.log" 2>&1 &
SERVER=$!
trap 'kill $SERVER 2>/dev/null; [ "$OPTIMIZE" = true ] && client_only' EXIT INT TERM
until grep -q "joins open" "$OUT/server.log"; do
    kill -0 $SERVER 2>/dev/null || { echo "the server stopped: $OUT/server.log" >&2; exit 1; }
    sleep 1
done
sleep 3 # the first ticks after the joins open take over a second each: a connect then can time out

# the server keeps a name for its token: every run plays new names
TAG="$(date +%s)x$$"
MOVE=("--dev-after=4,tp me ${AT%,*} ${AT#*,}" --autowalk --seed=11)
if [ "$TOUR" = true ]; then
    MOVE=()
    t=4; z=2001 # (MetaStation Tall's levels are 2001 and 2002)
    for at in 131,127 110,140 150,110 90,120 170,130 120,90 140,160 70,130 190,120 131,170 100,100 160,150 60,110 200,140; do
        MOVE+=("--dev-after=$t,tp me ${at%,*} ${at#*,} $z")
        t=$((t + 4)); z=$((4003 - z))
    done
fi
if [ "$WALK" -gt 0 ]; then
    ANOMALY_FRAMEPROBE=1 ANOMALY_FRAMEPROBE_MS=${ANOMALY_FRAMEPROBE_MS:-50} "$GODOT" ${GODOT_ARGS:-} --path godot --resolution 1600x900 -- --windowed --connect=127.0.0.1:"$PORT" --name="Walk$TAG" \
        --token-store="$OUT/walk-token.txt" "$@" "--dev-after=3,god me" "${MOVE[@]}" \
        --quit-after=$((WALK + 5)) > "$OUT/walk.log" 2>&1
fi
if [ "$BENCH" -gt 0 ]; then
    "$GODOT" ${GODOT_ARGS:-} --path godot --resolution 1600x900 -- --windowed --connect=127.0.0.1:"$PORT" --name="Bench$TAG" --token-store="$OUT/bench-token.txt" "$@" \
        "--dev-after=1,tp me ${AT%,*} ${AT#*,}" --bench="$BENCH" --bench-presets="$PRESETS" --bench-at="$AT" --bench-out="$OUT/bench.txt" > "$OUT/bench.log" 2>&1
fi

{
    grep -h -m1 "\[anomaly\] world:" "$OUT/walk.log" "$OUT/bench.log" 2>/dev/null | sed -E 's/.*built in ([0-9.,]+) s.*/join_build_s=\1/' | head -1
    grep -h "\[frameprobe\] summary" "$OUT/walk.log" 2>/dev/null | sed 's/\[frameprobe\] summary /walk /'
    grep -h "bench: preset=" "$OUT/bench.log" 2>/dev/null | sed -E 's/.*bench: (preset=[^ ]+ avg_fps=[^ ]+ p50_fps=[^ ]+ p99_fps=[^ ]+ min_fps=[^ ]+).*draw_calls=([0-9]+).*/bench \1 draw_calls=\2/'
} > "$OUT/summary.txt"
cat "$OUT/summary.txt"
