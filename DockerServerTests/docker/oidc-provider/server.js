// curlreview/oidc-provider: node-oidc-provider 9.16.0 for --oauth2-* device flow and --dpop smoke tests.
// Test-only: dev interactions, an in-memory adapter, and signing keys generated at start-up (nothing is persisted).
import crypto from 'node:crypto';
import Provider, { errors } from 'oidc-provider';

const PORT = Number(process.env.PORT || 3000);
const ISSUER = process.env.ISSUER || `http://127.0.0.1:${PORT}`;
const SHORT_TTL = Number(process.env.SHORT_TTL || 15);   // device code lifetime for client "device-short"
const INTERVAL = 5;                                     // polling interval (seconds) advertised by the provider

// In-memory adapter that keeps expired entries, so an expired device code gives `expired_token`
// (the built-in LRU adapter evicts it and the client would see `invalid_grant`).
const stores = new Map();
class KeepAdapter {
  constructor(name) { this.name = name; if (!stores.has(name)) stores.set(name, new Map()); this.s = stores.get(name); }
  static index(kind, v) { return `${kind}:${v}`; }
  async upsert(id, payload) {
    this.s.set(id, payload);
    if (payload.userCode) this.s.set(KeepAdapter.index('uc', payload.userCode), id);
    if (payload.uid) this.s.set(KeepAdapter.index('uid', payload.uid), id);
  }
  async find(id) { return this.s.get(id); }
  async findByUserCode(uc) { const id = this.s.get(KeepAdapter.index('uc', uc)); return id && this.s.get(id); }
  async findByUid(uid) { const id = this.s.get(KeepAdapter.index('uid', uid)); return id && this.s.get(id); }
  async consume(id) { const p = this.s.get(id); if (p) p.consumed = Math.floor(Date.now() / 1000); }
  async destroy(id) { this.s.delete(id); }
  async revokeByGrantId(grantId) { for (const [k, v] of this.s) if (v && v.grantId === grantId) this.s.delete(k); }
}

const clients = [
  { // public device-flow client
    client_id: 'device-client', token_endpoint_auth_method: 'none',
    grant_types: ['urn:ietf:params:oauth:grant-type:device_code', 'refresh_token'], response_types: [], redirect_uris: [],
  },
  { // same, but its device codes expire after SHORT_TTL seconds
    client_id: 'device-short', token_endpoint_auth_method: 'none',
    grant_types: ['urn:ietf:params:oauth:grant-type:device_code'], response_types: [], redirect_uris: [],
  },
  { // confidential client for DPoP via client_credentials
    client_id: 'dpop-client', client_secret: 'dpop-secret', token_endpoint_auth_method: 'client_secret_basic',
    grant_types: ['client_credentials'], response_types: [], redirect_uris: [], dpop_bound_access_tokens: true,
  },
];

const provider = new Provider(ISSUER, {
  adapter: KeepAdapter,
  clients,
  scopes: ['openid', 'offline_access', 'api'],
  features: {
    devInteractions: { enabled: true },
    deviceFlow: { enabled: true },
    clientCredentials: { enabled: true },
    dPoP: { enabled: true, nonceSecret: crypto.randomBytes(32), requireNonce: () => true },
    revocation: { enabled: true },
    introspection: { enabled: true },
  },
  ttl: {
    DeviceCode: (ctx, token, client) => (client && client.clientId === 'device-short' ? SHORT_TTL : 600),
  },
  findAccount: async (ctx, sub) => ({ accountId: sub, claims: async () => ({ sub }) }),
  loadExistingGrant: async () => undefined,
});
provider.proxy = false;

const lastPoll = new Map(); // device_code -> ms of previous poll

provider.use(async (ctx, next) => {
  // Scripted approval (no browser): POST /approve or /deny with user_code=XXXX-XXXX.
  if (ctx.method === 'POST' && (ctx.path === '/approve' || ctx.path === '/deny')) {
    const raw = await new Promise((res) => { let b = ''; ctx.req.on('data', (c) => { b += c; }); ctx.req.on('end', () => res(b)); });
    const userCode = (new URLSearchParams(raw).get('user_code') || '').replace(/[^A-Za-z]/g, '').toUpperCase();
    const code = await provider.DeviceCode.findByUserCode(userCode, { ignoreExpiration: true });
    if (!code) { ctx.status = 404; ctx.body = { error: 'unknown user_code' }; return; }
    if (ctx.path === '/deny') {
      code.error = 'access_denied'; code.errorDescription = 'end-user denied the request';
    } else {
      const grant = new provider.Grant({ accountId: 'test-user', clientId: code.clientId });
      grant.addOIDCScope(code.scope || 'openid');
      code.grantId = await grant.save();
      code.accountId = 'test-user';
      code.authTime = Math.floor(Date.now() / 1000);
    }
    await code.save();
    ctx.body = { ok: true, action: ctx.path.slice(1), user_code: userCode, client_id: code.clientId };
    return;
  }

  await next();

  // RFC 8628 slow_down: a device_code poll that comes back sooner than INTERVAL seconds after the previous poll
  // turns the `authorization_pending` answer into `slow_down`.
  const params = ctx.oidc && ctx.oidc.params;
  if (ctx.path === '/token' && params && params.grant_type === 'urn:ietf:params:oauth:grant-type:device_code' && params.device_code) {
    const now = Date.now();
    const prev = lastPoll.get(params.device_code);
    lastPoll.set(params.device_code, now);
    if (ctx.status === 400 && ctx.body && ctx.body.error === 'authorization_pending' && prev && now - prev < INTERVAL * 1000) {
      ctx.body = { error: 'slow_down', error_description: new errors.SlowDown().error_description };
    }
  }
});

provider.listen(PORT, () => console.log(`oidc-provider 9.16.0 issuer ${ISSUER} on :${PORT}`));
