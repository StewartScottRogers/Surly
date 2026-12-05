ip1=$(getent hosts smoke-m6-gc1 | cut -d' ' -f1); ip2=$(getent hosts smoke-m6-gc2 | cut -d' ' -f1)
R(){ h=$1; shift; redis-cli -h $h "$@"; }
R smoke-m6-gc1 CLUSTER ADDSLOTSRANGE 0 8191; R smoke-m6-gc2 CLUSTER ADDSLOTSRANGE 8192 16383
R smoke-m6-gc1 CLUSTER MEET $ip2 6379; sleep 4
R smoke-m6-gc1 CLUSTER INFO | head -3 | tr -d '\r' | tr '\n' ' '; echo
echo "slot foo: $(R smoke-m6-gc1 CLUSTER KEYSLOT foo)  slot bar: $(R smoke-m6-gc1 CLUSTER KEYSLOT bar)"
echo "gc1 SET foo (slot 12182): $(R smoke-m6-gc1 SET foo x 2>&1)"
echo "-c follow: $(R smoke-m6-gc1 -c SET foo x 2>&1) / $(R smoke-m6-gc1 -c GET foo)"
# ASK: migrate slot 5061 (bar) gc1 -> gc2
id1=$(R smoke-m6-gc1 CLUSTER MYID); id2=$(R smoke-m6-gc2 CLUSTER MYID)
R smoke-m6-gc2 CLUSTER SETSLOT 5061 IMPORTING $id1; R smoke-m6-gc1 CLUSTER SETSLOT 5061 MIGRATING $id2
echo "gc1 GET bar (migrating, absent): $(R smoke-m6-gc1 GET bar 2>&1)"
echo "gc2 GET bar without ASKING: $(R smoke-m6-gc2 GET bar 2>&1)"
echo "gc2 ASKING+GET: $(printf 'ASKING\r\nGET bar\r\n' | nc -w 1 smoke-m6-gc2 6379 | tr -d '\r' | tr '\n' ' ')"
