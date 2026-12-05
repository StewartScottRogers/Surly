# Redis-family RESP2/RESP3 smoke; run inside redis:8.8.4-alpine on the smoke network (see README.md). Names smoke-m6-* are the 2026-12-02 run.
for t in "valkey 6379 smokepw" "redis8 6379 smokepw" "dfly 6379 smokepw" "garnet 6379 -" "kvrocks 6666 smokepw"; do
 set -- $t; h=smoke-m6-$1; p=$2; pw=$3
 echo "=== $1"
 A=""; [ "$pw" != "-" ] && A="--no-auth-warning -a $pw"
 [ "$pw" != "-" ] && echo "noauth: $(redis-cli -h $h -p $p PING 2>&1)"
 [ "$pw" != "-" ] && echo "wrongpw: $(redis-cli -h $h -p $p --no-auth-warning -a bad PING 2>&1)"
 redis-cli -h $h -p $p $A INFO server 2>&1 | grep -E '^(redis_version|valkey_version|dragonfly_version|garnet_version|kvrocks_version|server_name|version)' | tr -d '\r'
 echo "set: $(redis-cli -h $h -p $p $A SET k1 hello) get: $(redis-cli -h $h -p $p $A GET k1)"
 redis-cli -h $h -p $p $A HSET hk f1 v1 f2 v2 >/dev/null; redis-cli -h $h -p $p $A SADD sk a b >/dev/null
 redis-cli -h $h -p $p $A ZADD zk 1.5 m >/dev/null
 echo "--- RESP3 (-3, raw types via --resp3 HELLO):"
 redis-cli -3 -h $h -p $p $A HELLO 3 2>&1 | head -6 | tr '\n' ' '; echo
 echo "hgetall(map): $(redis-cli -3 -h $h -p $p $A HGETALL hk 2>&1 | tr '\n' ' ')"
 echo "smembers(set): $(redis-cli -3 -h $h -p $p $A SMEMBERS sk 2>&1 | tr '\n' ' ')"
 echo "zscore(double): $(redis-cli -3 -h $h -p $p $A ZSCORE zk m 2>&1)"
 echo "null: $(redis-cli -3 -h $h -p $p $A GET nokey 2>&1)"
 echo "err: $(redis-cli -h $h -p $p $A NOSUCHCMD 2>&1)"
done
