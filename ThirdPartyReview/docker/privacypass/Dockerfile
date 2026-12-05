# curlreview/privacypass:1 - Cloudflare Privacy Pass issuer + origin Workers run locally with `wrangler dev` (workerd),
# the stack that cloudflare/privacypass-config (fbed718) orchestrates, pinned by commit instead of origin/main.
# Base is Debian (glibc): workerd does not run on Alpine/musl, so node:22.23.5-alpine cannot be used.
FROM node:22.23.5-bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends git ca-certificates curl && rm -rf /var/lib/apt/lists/*
ENV WRANGLER_SEND_METRICS=false CI=1 COREPACK_ENABLE_DOWNLOAD_PROMPT=0
RUN corepack enable
WORKDIR /pp
# privacypass-config, recorded for provenance (its examples/testE2E.config.yaml pins the issuer the same way).
RUN git clone https://github.com/cloudflare/privacypass-config config \
 && git -C config checkout -q fbed718fff56f7683473fc66100f919a138c5c45
# Issuer (BlindRSA type 2 + batched): pnpm@10.19.0 from its packageManager field, wrangler 4.59.3 from its lockfile.
RUN git clone https://github.com/cloudflare/privacypass-issuer issuer \
 && git -C issuer checkout -q f16f5d2b1c41bb420ea1ec465d11e2a0d7e0f5a5 \
 && cd issuer && pnpm install --frozen-lockfile && pnpm build && pnpm exec tsc -b ./test/e2e \
 && sed -i '/^\[build\]/,/^command/d' wrangler.toml
# Origin (PrivateToken challenge on /login): wrangler 4.156.0 from its lockfile.
RUN git clone https://github.com/cloudflare/privacypass-origin origin \
 && git -C origin checkout -q 93a1d8d1dba138b1c7f2c3d8ef5786a3341cbf6a \
 && cd origin && npm ci && npm run build \
 && sed -i '/^\[build\]/,/^command/d' wrangler.toml
# The issuer's own e2e client (test/e2e) imports node-fetch, which its package.json does not declare:
# install it one level up so ESM resolution finds it from /pp/issuer/dist.
RUN cd /pp && npm install --no-save --no-package-lock node-fetch@3.3.2
COPY start.sh /pp/
COPY redeem.mjs /pp/origin/redeem.mjs
# 8787 issuer, 8789 origin by default (ISSUER_PORT / ORIGIN_PORT)
EXPOSE 8787 8789
CMD ["/bin/sh", "/pp/start.sh"]
