#!/bin/bash
# Runs every replica set member in this container, so members and host clients share the same loopback addresses.
members=$MVFC_MONGO_MEMBERS
base_port=$MVFC_MONGO_BASE_PORT
pids=()

data_dir() { if [ "$1" = 0 ]; then echo /data/db; else echo "/data/db/member-$1"; fi; }

start_member() {
    local options=()
    [ "$members" -gt 1 ] && options=(--wiredTigerCacheSizeGB 0.25)
    gosu mongodb mongod --replSet rs0 --bind_ip_all --port $((base_port + $1)) --dbpath "$(data_dir "$1")" "${options[@]}" \
        > >(sed -u "s/^/[member $1] /") 2>&1 &
    pids[$1]=$!
}

stop_all() {
    kill -TERM "${pids[@]}" 2>/dev/null
    wait "${pids[@]}" 2>/dev/null
    exit "${1:-0}"
}
trap 'stop_all 0' TERM INT

# Members left by a larger previous configuration must join before they can be removed safely.
total=$members
while [ -d "$(data_dir "$total")" ]; do total=$((total + 1)); done

for ((i = 0; i < total; i++)); do
    mkdir -p "$(data_dir "$i")"
    chown -R mongodb:mongodb "$(data_dir "$i")"
    start_member "$i"
done

# A previous container can hold the volume briefly after a quick AppHost restart, so early exits are retried.
deadline=$((SECONDS + 60))
for ((i = 0; i < total; i++)); do
    until (exec 3<>"/dev/tcp/127.0.0.1/$((base_port + i))") 2>/dev/null; do
        if [ $SECONDS -ge $deadline ]; then
            echo "MongoDB member $i did not start in time."
            stop_all 1
        fi
        sleep 0.5
        if ! kill -0 "${pids[$i]}" 2>/dev/null; then
            echo "MongoDB member $i exited during startup; retrying."
            start_member "$i"
        fi
    done
done

mongosh --quiet --nodb "$(dirname "$0")/reconcile-members.js" &
if ! wait $!; then
    echo "Replica set configuration failed."
    stop_all 1
fi

for ((i = members; i < total; i++)); do
    kill -TERM "${pids[$i]}"
    wait "${pids[$i]}"
    unset "pids[$i]"
    rm -rf "$(data_dir "$i")"
    echo "Removed MongoDB member $i."
done

wait "${pids[@]}"
