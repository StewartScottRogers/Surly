// Prints a DPoP proof JWT (RFC 9449) for: node dpop-proof.mjs <HTM> <HTU> [nonce] [access_token]
// The ES256 key pair is generated per process and never stored (test-only).
import { generateKeyPair, exportJWK, SignJWT, calculateJwkThumbprint } from 'jose';
import crypto from 'node:crypto';

const [htm, htu, nonce, ath] = process.argv.slice(2);
const { privateKey, publicKey } = await generateKeyPair('ES256', { extractable: true });
const jwk = await exportJWK(publicKey);
const payload = { htm, htu, jti: crypto.randomUUID() };
if (nonce) payload.nonce = nonce;
if (ath) payload.ath = crypto.createHash('sha256').update(ath).digest('base64url');
const proof = await new SignJWT(payload)
  .setProtectedHeader({ alg: 'ES256', typ: 'dpop+jwt', jwk })
  .setIssuedAt()
  .sign(privateKey);
console.log(proof);
console.error(`jkt=${await calculateJwkThumbprint(jwk)}`);
