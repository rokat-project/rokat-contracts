# Stable release metadata v1

The [JSON schema](release.schema.json) describes the signed payload at its root,
the GitHub asset at `#/$defs/envelope` and the HTTPS site response at `#/$defs/pointer`.
[Client](client.example.json) and [server](server.example.json) are decoded example
payloads with illustrative fingerprints and hashes. They confer no trust.

1. Fetch `https://rokat.net/updates/stable/{product}.json`. Only `rokat-client`
   and `rokat-server` are valid products. The site records when it verified the
   release in `checkedAt`. Reject pointers from more than five minutes in the
   future, expired pointers and lifetimes outside (0, 12 hours]. This freshness
   check is separate from authentication of the immutable release.
2. On any failure resolve the latest published stable via
   `https://api.github.com/repos/rokat-project/{product}/releases/latest`.
   Check its official page, tag and uploaded assets against the manifest.
   The GitHub asset `rokat-release.json` contains just the envelope.
3. Decode `payload` and `signature` as standard padded Base64. Verify the signature
   over the **exact decoded bytes** using RSA PKCS#1 v1.5 with SHA-256 and a
   pinned public key of at least 3072 bits. The key ID is lowercase SHA-256
   of DER SubjectPublicKeyInfo. Neither source can supply a key.
   The payload is UTF-8 JSON without BOM. Reject duplicate properties.
4. Require the exact tag `v{version}`, official page and download URLs under
   `https://github.com/rokat-project/{product}/releases/`. The client archive
   and native Linux package use seven lowercase revision digits. Compose uses
   twelve. The other server asset is `rokat-proxmox.sh`. Require exactly one
   asset of each expected kind and verify its byte count and SHA-256.
5. Reject downgrades, replacement of an already accepted release, publication
   more than five minutes in the future, and unsupported schema versions.
   All times are in UTC. Never cache past pointer expiry. Do not expire the
   signature of a release just because it has not changed recently.
   `databaseSchemaVersion` identifies the exact schema required by the server.
   A server release must include the complete `server` object. A client release
   omits this field or sets it to `null`, as emitted by the .NET signing tool.

## Stable file mirror

The site stores the verified Windows client ZIP before publishing its pointer.
The signed payload and GitHub URLs remain unchanged. The server has no file mirror.

Fetch the signed GitHub URL first. On network failure, timeout, HTTP unavailability
or a truncated transfer, discard partial data and try once at
`https://rokat.net/updates/stable/rokat-client/{sha256}/{name}`. Use the lowercase
SHA-256 and exact filename from the verified manifest. The mirror supports GET
and HEAD, including byte ranges, for matching published files. Unknown combinations
return 404. Never follow a mirror redirect. Require the signed length and digest
from either source. Explicit cancellation, unsafe redirects, oversized content
or a complete file with the wrong digest must stop the download.

Pointers normally last up to 12 hours. During a temporary GitHub outage the site
can reverify the local signature and ZIP digest and issue a pointer until seven
days after the original successful GitHub check. A withdrawal, invalid signature
or rollback blocks this extension until a successful check.
