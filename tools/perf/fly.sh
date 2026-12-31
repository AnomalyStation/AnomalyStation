#!/bin/bash
# The streaming hitch test (docs/testing.md, "Profiling"): a Release server on MetaStation without the lobby, one client that flies
# with noclip at the normal speed across the map along one row, from the west edge to the east edge, and back the same way. The
# first leg meets every part of the station for the first time; the way back meets them again, so the two legs' hitches tell the
# first-time loads apart from the rest. With Tracy's client built (tools/perf/tracy-client.sh) and its tools on hand, the run is
# recorded with tracy-capture and summed up by tools/perf/tracy-frames.py.
#
#   tools/perf/fly.sh                              row 127, 80 s a leg (the normal speed crosses the map in about 75 s); DIR defaults to tools/perf/results/fly-<UTC stamp>/
#   tools/perf/fly.sh --row 100 --leg 50 --out DIR -- --quality=high      another row, longer legs, extra client arguments
#   GODOT=/path/to/godot-mono TRACY_TOOLS=/path/to/tracy tools/perf/fly.sh
#   GODOT_ARGS="--disable-vsync --max-fps 60" tools/perf/fly.sh       the engine's own arguments (before the game's)
#   ANOMALY_TRACY=engine GODOT=/path/to/godot-built-with-tracy tools/perf/fly.sh      the engine's own Tracy client and zones
#                                                (a Godot built with profiler=tracy and TRACY_EXPORTS: docs/testing.md)
#   tools/perf/fly.sh --still                    no flight: as long standing at the station's centre, looking east (what hitches
#                                                with no streaming at all)
#   tools/perf/fly.sh --space                    the flight in space (docs/ai/specs/endless-space.md 3.9): MetaStation Tall, seed 1, the
#                                                client's code compiled as in a release, along the hull, round its corner and in over the roof
#                                                (75 s). summary.txt gets the hitches and whether the flight kept to the limits
#   tools/perf/fly.sh --space --legs round,over  the long one, for the end of a stage: once round the hull (4 minutes), then across the
#                                                whole roof (1.5 minutes)
#   tools/perf/fly.sh --space --legs tall        136 m straight up, across the station up there, down the far side and back 80 m under it,
#                                                looking at it all the time (3 minutes)
#   tools/perf/fly.sh --space --legs ruin        from 200 m away to the ruin nearest to the station, over it and back under it (1.5 to 2 minutes)
#   tools/perf/fly.sh --space --legs build       round a place 1 km from everything where a hut is built meanwhile, a piece every 0.6 s (45 s)
#
# Output in DIR: server.log, client.log, fly.tracy (open it in tracy-profiler) and summary.txt (each leg's frame times and the
# longest frames with their zones).

set -u

ROOT=$(cd "$(dirname "$0")/../.." && pwd)
OUT="$ROOT/tools/perf/results/fly-$(date -u +%Y%m%dT%H%M%SZ)"
PORT=7791
ROW=127
LEG=80
STILL=false
SPACE=false
PIECES=()
LEGS=short
GODOT=${GODOT:-godot-mono}
TRACY_TOOLS=${TRACY_TOOLS:-}
TRACY_LIB=${ANOMALY_TRACY:-$ROOT/build/tracy/TracyClient.dll}
while [ $# -gt 0 ]; do
    case "$1" in
        --out) OUT=$2; shift 2 ;;
        --port) PORT=$2; shift 2 ;;
        --row) ROW=$2; shift 2 ;;
        --leg) LEG=$2; shift 2 ;;
        --still) STILL=true; shift ;;
        --space) SPACE=true; shift ;;
        --legs) LEGS=$2; shift 2 ;;
        --) shift; break ;;
        *) echo "unknown argument $1" >&2; exit 2 ;;
    esac
done
mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd)
cd "$ROOT" || exit 1

# the server into its own folder: a server already running from src/Server/bin keeps its files locked
dotnet build src/Server -c Release --artifacts-path build/perf-server -v q -nologo > "$OUT/build.log" 2>&1 || { echo "server build failed: $OUT/build.log" >&2; exit 1; }
if [ "$SPACE" = true ]; then
    # the release's code in the installed engine, which loads the assemblies of bin/Debug: the next plain build of the client puts its own back there
    BIN=godot/.godot/mono/temp/bin
    dotnet build godot/Anomaly.Client.csproj -c ExportRelease -v q -nologo >> "$OUT/build.log" 2>&1 || { echo "client build failed: $OUT/build.log" >&2; exit 1; }
    mkdir -p "$BIN/Debug" && cp -R "$BIN/ExportRelease/." "$BIN/Debug/" || exit 1
    MAP=(--map metastation_tall --seed 1)
else
    dotnet build godot/Anomaly.Client.csproj -v q -nologo >> "$OUT/build.log" 2>&1 || { echo "client build failed: $OUT/build.log" >&2; exit 1; }
    MAP=(--map metastation)
fi

dotnet build/perf-server/bin/Anomaly.Server/release/Anomaly.Server.dll --realtime "${MAP[@]}" --port "$PORT" --no-lobby > "$OUT/server.log" 2>&1 &
SERVER=$!
CAPTURE=
trap 'kill $SERVER 2>/dev/null; [ -n "$CAPTURE" ] && kill $CAPTURE 2>/dev/null' EXIT INT TERM
until grep -q "joins open" "$OUT/server.log"; do
    kill -0 $SERVER 2>/dev/null || { echo "the server stopped: $OUT/server.log" >&2; exit 1; }
    grep -q "cannot listen" "$OUT/server.log" && { echo "port $PORT is taken: $OUT/server.log" >&2; exit 1; }
    sleep 1
done

TRACY_ENV=
if [ -n "$TRACY_TOOLS" ] && { [ -f "$TRACY_LIB" ] || [ "$TRACY_LIB" = engine ]; }; then
    "$TRACY_TOOLS/tracy-capture" -o "$OUT/fly.tracy" -a 127.0.0.1 -f > "$OUT/capture.log" 2>&1 &
    CAPTURE=$!
    TRACY_ENV=$TRACY_LIB
fi

# the script's times count from the world's reveal; the view faces east (Godot's yaw: 90 is west), then west for the way back
BACK=$((8 + LEG))
END=$((BACK + LEG))
START="tp me 2 $ROW"
KEYS="5:yaw=-90,5:pitch=0,6:W+,$BACK:W-,$BACK:yaw=90,$((BACK + 1)):W+,$END:W-"
if [ "$STILL" = true ]; then
    START="tp me 131 $ROW"
    KEYS="5:yaw=-90,5:pitch=0"
fi
SIZE=1600x900
if [ "$SPACE" = true ]; then
    # MetaStation Tall's hull lies in x 30..228, y 21..206 of the levels 2001 and 2002 (2000 levels of space lie under them). A body flies 3.4 tiles a second,
    # and as many levels.
    SIZE=1280x720
    GODOT_ARGS=${GODOT_ARGS:---disable-vsync}
    # the join and the teleport to the start are not the flight
    export ANOMALY_FRAMEPROBE=1 ANOMALY_FRAMEPROBE_MS=${ANOMALY_FRAMEPROBE_MS:-33} ANOMALY_FRAMEPROBE_SKIP=8
    export DOTNET_TC_QuickJitForLoops=0 # as in a release (godot/Anomaly.Client.csproj): the installed engine does not read the game's own runtimeconfig
    set -- --camera=first --quality=medium "$@"
    START="tp me 24 14 2002"
    case "$LEGS" in short | tall) START="tp me 24 110 2002" ;; esac
    if [ "$LEGS" = build ]; then
        START="tp me -492 92 1950"
        AT=10
        piece() { PIECES+=("--dev-after=$AT,spawn $1 $2 $3 1950"); AT=$(awk "BEGIN { print $AT + 0.6 }"); }
        for x in 482 483 484 485 486; do for y in 98 99 100 101 102; do piece /turf/open/floor/plating -$x $y; done; done
        for x in 482 483 484 485 486; do piece /turf/closed/wall -$x 98; piece /turf/closed/wall -$x 102; done
        for y in 99 100 101; do piece /turf/closed/wall -486 $y; done
        piece /obj/structure/window/reinforced/fulltile -482 99
        piece /obj/machinery/door/airlock/public/glass -482 100
        piece /obj/structure/window/reinforced/fulltile -482 101
        for y in 99 100 101; do piece /turf/open/floor/iron -484 $y; done
        piece /obj/machinery/light/directional/north -484 101
        piece /obj/structure/table -485 99
        piece /obj/machinery/computer/crew -485 101
        piece /obj/structure/closet/crate -483 99
    fi
    if [ "$LEGS" = ruin ]; then
        # where the server put the ruins of space, and of those the one nearest to the station's middle: its middle, its level and half its width
        read -r RUIN_X RUIN_Y RUIN_Z RUIN_HALF <<< "$(sed -nE 's/^Successfully placed .* ruin \((-?[0-9]+),(-?[0-9]+),([0-9]+) to (-?[0-9]+),(-?[0-9]+),[0-9]+\).*/\1 \2 \3 \4 \5/p' "$OUT/server.log" |
            awk '$3 < 4003 { x = int(($1 + $4) / 2); y = int(($2 + $5) / 2); d = (x - 128) ^ 2 + (y - 114) ^ 2 + ($3 - 2001) ^ 2
                 if (!n++ || d < best) { best = d; at = x " " y " " $3 " " int(($4 - $1) / 2) + 1 } } END { print at }')"
        [ -n "$RUIN_HALF" ] || { echo "no ruin in space: $OUT/server.log" >&2; exit 1; }
        START="tp me $((RUIN_X - 100)) $RUIN_Y $RUIN_Z"
        NEAR=$(awk "BEGIN { print (100 - $RUIN_HALF - 8) / 3.4 }")   # to 16 m before it, in seconds
        ACROSS=$(awk "BEGIN { print (2 * $RUIN_HALF + 16) / 3.4 }")
    fi
    KEYS="5:pitch=0"
    END=8
    at() { END=$(awk "BEGIN { print $END + $1 }"); }
    leg() { KEYS="$KEYS,$END:yaw=$1,$END:W+"; at "$2"; KEYS="$KEYS,$END:W-"; } # a leg: the view's yaw (0 north, 90 west), its seconds
    hold() { KEYS="$KEYS,$END:pitch=$1,$END:$2+"; at "$3"; KEYS="$KEYS,$END:$2-"; } # a key held for some seconds with the view so far up (north)
    for l in ${LEGS//,/ }; do
        case "$l" in
            short) leg 0 30; leg -90 15; KEYS="$KEYS,$END:SPACE+"; at 2; KEYS="$KEYS,$END:SPACE-"; leg -135 28 ;;
            round) leg 0 58.5; leg -90 61.8; leg 180 58.5; leg 90 61.8 ;;
            over) KEYS="$KEYS,$END:SPACE+"; at 2; KEYS="$KEYS,$END:SPACE-"; leg -45 83 ;;
            tall) KEYS="$KEYS,$END:yaw=0"; hold 0 SPACE 20; hold -45 D 61.8; hold 0 CTRL 32; hold 45 A 61.8; hold 0 SPACE 12 ;;
            build) for _ in 1 2; do leg 0 5.5; leg -90 5.5; leg 180 5.5; leg 90 5.5; done ;;
            ruin) leg -90 "$NEAR"; hold 0 SPACE 2; leg -90 "$ACROSS"; hold 0 CTRL 4; leg 90 "$ACROSS"; hold 0 SPACE 2; leg 90 "$NEAR" ;;
            *) echo "unknown leg $l" >&2; exit 2 ;;
        esac
    done
fi
# shellcheck disable=SC2086 # GODOT_ARGS is a list of words
ANOMALY_TRACY="$TRACY_ENV" "$GODOT" ${GODOT_ARGS:-} --path godot --resolution "$SIZE" -- --windowed --connect=127.0.0.1:"$PORT" --name="Fly$(date +%s)x$$" \
    --token-store="$OUT/token.txt" "$@" "--dev-after=2,god me" "--dev-after=3,$START" ${PIECES[@]+"${PIECES[@]}"} "--keys=$KEYS" --quit-after="$(awk "BEGIN { print $END + 14 }")" > "$OUT/client.log" 2>&1

if [ -n "$CAPTURE" ]; then
    wait $CAPTURE
    CAPTURE=
    "$TRACY_TOOLS/tracy-csvexport" -u -p "$OUT/fly.tracy" > "$OUT/zones.csv" 2> "$OUT/csvexport.log"
    "$TRACY_TOOLS/tracy-csvexport" -m "$OUT/fly.tracy" > "$OUT/messages.csv" 2>> "$OUT/csvexport.log"
    python "$ROOT/tools/perf/tracy-frames.py" "$OUT/zones.csv" "$OUT/messages.csv" > "$OUT/summary.txt"
    cat "$OUT/summary.txt"
fi
grep -h "client summary\|preload miss" "$OUT/client.log" | tail -5
if [ "$SPACE" = true ]; then
    FRAMES=$(grep -h "\[frameprobe\] summary" "$OUT/client.log")
    CLIENT=$(grep -h "client summary" "$OUT/client.log")
    [ -n "$FRAMES" ] && [ -n "$CLIENT" ] || { echo "the client left no summary: $OUT/client.log" >&2; exit 1; }
    value() { grep -o " $2=[0-9.]*" <<< "$1" | head -1 | cut -d= -f2; }
    {
        grep -h "status boot" "$OUT/server.log" | cut -d'|' -f1
        grep -h "the world is shown (" "$OUT/client.log"
        echo "$FRAMES" | sed 's/ | .*//'
        # the start's teleport is one correction (and two updates that differ), of a body that was moved: any other is a wrong prediction
        for limit in "$FRAMES|over50|0" "$FRAMES|hitches_a_minute|5" "$CLIENT|corrections|1" "$CLIENT|snaps|1" "$CLIENT|mismatches|2"; do
            name=${limit%|*}; name=${name##*|} # (the frame line has bars of its own)
            [[ "$limit" == *" $name="* ]] || { echo "MISSED: no $name in the summary"; continue; }
            got=$(value "$limit" "$name")
            awk "BEGIN { exit !($got <= ${limit##*|}) }" && echo "ok: $name $got, at most ${limit##*|}" || echo "MISSED: $name $got, at most ${limit##*|}"
        done
    } | tee "$OUT/summary.txt"
fi
