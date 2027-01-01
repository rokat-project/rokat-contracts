# Rokat transport v1

This protocol precedes App API, Bot API, SignalR, file and SFU signaling traffic.
Invitation and API versions are independent. Use only the current protocol.
An incompatible peer is a hard error before any credentials are sent.

## Addresses

Only public IPv4, public IPv6 and fully qualified DNS names with exclusively
public answers are allowed. Resolve once per new socket and dial a checked
address. Never follow redirects or select a different scheme on failure.
A bare address uses http and port 5080 unless an explicit port is present.
An explicit HTTP(S) origin has its normal default port. Canonical origins
are ASCII (lowercase scheme and IDNA host, IPv6 in brackets, no trailing DNS
dot, default port, path, credentials, query or fragment). Map ws to http and
wss to https for identity checks. Require the exact advertised origin.

A connection invitation is `rokat://connect?v=1&server=http%3A%2F%2Ffriends.example%3A5080&name=Friends`.
Only v=1 and an explicit percent-encoded HTTP(S) server origin are required.
Optional name and ref (32 Base64URL characters) are unrelated to trust.
Reject duplicate, malformed and unknown fields, including key, before resolving.
Content links have no effect on trust. Never retry a revoked ref without it.

## Channel

* http and ws use TCP followed by Noise_NX_25519_ChaChaPoly_BLAKE2s
  (github.com/flynn/noise v1.1.0, ASCII prologue `Rokat/1`). Each message
  has an unsigned 16-bit big-endian wire length followed by exactly that
  many bytes. Both handshake payloads are empty (32 and 96 wire bytes).
  Traffic keys and counters are directional. Each subsequent record contains
  at most 16384 clear bytes and a 16-byte authentication tag. A protected
  empty record ends the direction. No nonce, padding or compression is added
  by Rokat. A partial record, authentication error or unannounced EOF aborts
  the channel. Inner HTTP, WebSockets and Tus see only clear stream offsets.
* https and wss use validated TLS and HTTP/1.1 Upgrade. Send an empty GET
  to `/.well-known/rokat-transport` with Host equal to the public authority,
  Connection: Upgrade and Upgrade: rokat/1. Require a 101 with the same
  upgrade. After this exchange the stream belongs to one client until
  closed. A terminating proxy must be explicitly trusted, forward the
  upgrade, set X-Forwarded-Proto to https and isolate the upstream port.
  An ordinary proxy keep-alive connection is never an authenticated channel.
  Ordinary third-party HTTPS webhook delivery is limited to webhook routes.
  External HTTPS bot manifest and installation endpoints use standard TLS.
  Public website, update, news and telemetry endpoints use standard HTTPS.

## Identity proof

Immediately inside either channel, before HTTP or WebSocket data, send
the following bytes in order. All integers are unsigned big-endian.

| Client field | Length |
|---|---|
| ASCII `RKT1` | 4 |
| Fresh cryptographically random challenge | 32 |
| Origin byte length | 2 |
| Canonical HTTP(S) origin | 1–512 |

Require a registered origin for this connection's mode. Respond as follows.

| Server field | Length |
|---|---|
| ASCII `RKT1` | 4 |
| Nonzero instance UUID in RFC 9562 network order | 16 |
| Independent ECDSA P-256 public key, DER SubjectPublicKeyInfo | 91 |
| ECDSA SHA-256 signature, IEEE P1363 r followed by s | 64 |

Sign the concatenation of the complete client message, the first 111 bytes
of the response and the 64-byte channel context. For Noise the context is
the 32-byte handshake hash followed by the 32-byte responder static X25519
public key as authenticated on this connection. For TLS it is 64 zero bytes.
The signed scheme separates the modes. The fresh challenge and proof must
travel on the same dedicated upgraded stream used for application traffic.
The signature key is independent of the TLS and Noise keys. Never use a
certificate or a Noise key as the durable identity. Persist the full SPKI
using canonical padded Base64.

Verify the signature, expected instance, known address and known instance
bindings before any secret. Persist a new TOFU observation only on explicit
connection or recovery. Anonymous preview may compare but cannot pin.
The first Noise connection does not protect against active substitution.
An origin change requires the same identity and instance. Commit the move
after successful login. Preserve old data on failure. Never accept missing
pins on existing credentials or automatically regenerate lost server keys.

The client then starts ordinary HTTP/1.1 on this same stream. Restrict
signaling-only origins to the signaling route. Disallow forwarding secrets
to another origin. Abort on timeout, malformed input, unknown version,
identity mismatch, unavailable trust storage or certificate failure.
A failed handshake never permits plaintext traffic or automatic TOFU reset.
