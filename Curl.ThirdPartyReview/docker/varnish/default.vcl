vcl 4.1;
# Varnish 9.1 shared cache in front of mccutchen/go-httpbin (network alias "httpbin", port 8080).
# Builtin VCL rules apply: only GET/HEAD, no Authorization/Cookie, TTL from Cache-Control/Expires, Vary honoured.

backend default {
    .host = "httpbin";
    .port = "8080";
}

sub vcl_deliver {
    # Visibility for smoke tests: X-Cache HIT/MISS/PASS plus hit count. Age is sent by Varnish itself.
    if (obj.uncacheable) {
        set resp.http.X-Cache = "PASS";
    } else if (obj.hits > 0) {
        set resp.http.X-Cache = "HIT";
    } else {
        set resp.http.X-Cache = "MISS";
    }
    set resp.http.X-Cache-Hits = obj.hits;
}
