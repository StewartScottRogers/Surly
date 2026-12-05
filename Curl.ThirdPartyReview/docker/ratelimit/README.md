# curlreview/ratelimit:1

Real rate-limit headers and 429s for the port's `--ratelimit-pace` and `--structured-fields` extension options.
Node `express` 5.3.0 + `express-rate-limit` 8.7.5 on `node:22.23.5-alpine` (lockfile committed).

| Path | `standardHeaders` | Headers sent |
|---|---|---|
| `/draft8` | `draft-8` (current IETF draft, structured fields) | `RateLimit: "curlreview"; r=2; t=30`, `RateLimit-Policy: "curlreview"; q=3; w=30; pk=:...:` |
| `/draft7` | `draft-7` | `RateLimit: limit=3, remaining=2, reset=30`, `RateLimit-Policy: 3;w=30` |
| `/draft6` | `draft-6` (old, negative case) | `RateLimit-Limit`, `RateLimit-Remaining`, `RateLimit-Reset`, `RateLimit-Policy: 3;w=30` |

Each path has its own counter. Quota `LIMIT=3` requests per `WINDOW_MS=30000` per client IP (both env-overridable).
The 4th request in a window gets `429 Too Many Requests` with `Retry-After: 30` and `{"error":"too many requests"}`.
`GET /health` is not limited. Any method is accepted on the limited paths.

Build: `docker build -t curlreview/ratelimit:1 .`

Run: `docker run -d --name rl -p 127.0.0.1:<PORT>:8080 curlreview/ratelimit:1`

Smoke: `for i in 1 2 3 4; do curl -si http://127.0.0.1:<PORT>/draft8 | grep -iE '^HTTP/|^ratelimit|^retry-after'; done`

Result (2026-12-02): requests 1-3 give 200 with `r=2`, `r=1`, `r=0`; request 4 gives 429 with `Retry-After: 30`.
Same pattern on `/draft7` and `/draft6` with their header shapes.

Gotchas:
- `t` / `reset` count down from the first request of the window; wait `WINDOW_MS` (or restart the container) to reset.
- The `pk` (partition key) parameter is a hash of the client IP, so it differs between host and WSL clients.
- Counters live in memory, so a restart resets them.
