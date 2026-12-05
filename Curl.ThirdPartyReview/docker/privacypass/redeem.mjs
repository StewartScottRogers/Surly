// Full Privacy Pass round trip with the project's own library (@cloudflare/privacypass-ts, from the origin's lockfile):
// GET origin -> 401 PrivateToken challenge -> TokenRequest to the issuer -> finalize -> GET origin with Authorization.
// Usage (inside the container): node /pp/origin/redeem.mjs [originURL] [issuerURL]
import { WWWAuthenticateHeader, AuthorizationHeader, MediaType, PRIVATE_TOKEN_ISSUER_DIRECTORY, publicVerif }
  from '@cloudflare/privacypass-ts';
const { BlindRSAMode, Client, TokenResponse } = publicVerif;
const originURL = process.argv[2] ?? 'http://localhost:8789/login';
const issuerURL = process.argv[3] ?? 'http://localhost:8787';

const r1 = await fetch(originURL);
const wa = r1.headers.get('www-authenticate');
console.log(`1. GET ${originURL} -> ${r1.status}`);
console.log(`   WWW-Authenticate: ${wa?.slice(0, 120)}...`);
const [{ challenge, tokenKey }] = WWWAuthenticateHeader.parse(wa);

const dir = await (await fetch(issuerURL + PRIVATE_TOKEN_ISSUER_DIRECTORY)).json();
console.log(`2. issuer directory: issuer-request-uri=${dir['issuer-request-uri']}, ${dir['token-keys'].length} key(s)`);

const client = new Client(BlindRSAMode.PSS);
const tokReq = await client.createTokenRequest(challenge, tokenKey);
const r2 = await fetch(issuerURL + dir['issuer-request-uri'], {
  method: 'POST',
  headers: { 'content-type': MediaType.PRIVATE_TOKEN_REQUEST, accept: MediaType.PRIVATE_TOKEN_RESPONSE },
  body: tokReq.serialize(),
});
console.log(`3. POST token-request -> ${r2.status} ${r2.headers.get('content-type')}`);
const token = await client.finalize(TokenResponse.deserialize(new Uint8Array(await r2.arrayBuffer())));

const auth = new AuthorizationHeader(token).toString();
const r3 = await fetch(originURL, { headers: { authorization: auth } });
console.log(`4. GET ${originURL} with Authorization: ${auth.slice(0, 40)}... -> ${r3.status}`);
const i = auth.length - 30, bad = auth.slice(0, i) + (auth[i] === 'A' ? 'B' : 'A') + auth.slice(i + 1);
const r4 = await fetch(originURL, { headers: { authorization: bad } });
console.log(`5. tampered token -> ${r4.status} ${(await r4.text()).slice(0, 40)}`);
process.exit(r3.status === 200 ? 0 : 1);
