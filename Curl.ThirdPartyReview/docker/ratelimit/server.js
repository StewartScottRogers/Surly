// curlreview/ratelimit: real RateLimit / RateLimit-Policy headers (IETF httpapi-ratelimit-headers) and 429s.
const express = require('express');
const { rateLimit } = require('express-rate-limit');

const LIMIT = Number(process.env.LIMIT || 3);
const WINDOW_MS = Number(process.env.WINDOW_MS || 30000);
const app = express();
app.set('trust proxy', false);

const mk = (standardHeaders, identifier) => rateLimit({
  windowMs: WINDOW_MS,
  limit: LIMIT,
  standardHeaders,          // 'draft-8': RateLimit + RateLimit-Policy structured fields; 'draft-6': RateLimit-Limit/-Remaining/-Reset
  legacyHeaders: false,     // no X-RateLimit-*
  identifier,               // policy name in draft-8 headers
  message: { error: 'too many requests' },
});

app.get('/health', (_req, res) => res.type('text').send('ok\n'));
// Each path has its own counter (separate limiter instances).
app.all('/draft8', mk('draft-8', 'curlreview'), (req, res) => res.json({ path: '/draft8', ok: true }));
app.all('/draft7', mk('draft-7'), (req, res) => res.json({ path: '/draft7', ok: true }));
app.all('/draft6', mk('draft-6'), (req, res) => res.json({ path: '/draft6', ok: true }));

app.listen(8080, () => console.log(`ratelimit on :8080 limit=${LIMIT} window=${WINDOW_MS}ms`));
