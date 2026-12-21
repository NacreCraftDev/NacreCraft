# Mod repository

The NCWS repository is an index, not a host. It stores metadata in SQLite and
answers downloads with a redirect; the file bytes live somewhere else.

## Storage model

A version points at exactly one file, in one of two ways:

| Mode | Bytes live in | When it is used |
| ---- | ------------- | --------------- |
| Hosted | NCWS staging disk, then an S3-compatible bucket (Cloudflare R2) after approval | Official or curated uploads |
| External | The linked host, e.g. a GitHub release asset | Third-party authors keep their own files |

Every file row keeps a SHA-512, a size and a content type. Hosted uploads are
received by NCWS and sealed while still local: the service verifies that the
bytes are a managed C# assembly, computes SHA-256/SHA-512 and renames the file
to `<sha256>.dll`. It remains under `Repository:Staging:Directory` until the
audit approves it; approval uploads it to the bucket and removes the local
copy. External files are fetched once in the background for the same checks.
The published hash always matches the bytes actually served.

## File rules

- A mod is uploaded as `.dll` only and must be a valid C# assembly.
- The original file name may only contain letters, numbers, punctuation,
  symbols, spaces and marks; it is stored as metadata and never used as a path.
- The default size cap is 0.5 GB (`Repository:Upload:ModFileMaxBytes`); the
  service clamps every value to a hard maximum of 1 GB.
- Version numbers are unique per project.
- Re-uploading a file for an existing version replaces it; the audit result
  returns to `pending`.
- A project can only be published when it has at least one approved version
  with a file.

## Audit flow

Uploads and external registrations move through:

```
draft -> processing -> pending -> approved / rejected / failed
```

`processing` covers validation and sealing. `pending` is the automatic audit
queue; a pending, failed or rejected version is not downloadable. Staged bytes
are readable only through the audit engine channel (`GET /file/{versionId}`
with the engine key). Existing versions created before the audit flow are
stored as `legacy` and stay downloadable.

Administrators can monitor `GET /admin/api/repo/audits?status=pending` and
re-queue an unpublished version with
`POST /admin/api/repo/versions/{versionId}/audit/requeue`. Audit decisions are
produced only by NCAE stage five (`approved` or `rejected`); an incomplete
engine run is stored as `failed` and never becomes an automatic approval or a
human-review decision.

## Audit engine channel

NCAE never touches the public, admin or API ports. NCWS opens a separate
listener (`AuditEngine:Port`, default `5089`, loopback only) whose entire HTTP
surface is:

- `GET /ws` with `Authorization: Bearer ncae_<id>.<secret>` for the audit
  protocol;
- `404` for every other path and `401` for a missing or wrong key.

Keys are created in the admin panel (NCAE → 引擎密钥) or with
`POST /admin/api/audit/keys`. The token is shown once; only its SHA-256 is
stored, and revoking a key immediately rejects new connections. The port will
later receive its own subdomain, so do not add unrelated routes to it.

The protocol is JSON over WebSocket. The server sends `hello` and
`audit.tasks`; the engine answers `audit.event` progress messages and
`audit.result` with `approved`, `rejected` or `failed`. Pending tasks are
replayed whenever an engine connects, so a restart does not lose the queue.
An incomplete five-stage run is reported as `failed`; it never auto-approves
and never asks a human to make the content decision.

Progress events cover task/cache/static_analysis/version_compare/evidence/risk,
the five AI stages, tool calls and package generation. NCWS stores them in
`audit_engine_events` and shows the latest rows in the admin NCAE tab.

The admin `NCAE 主机` tab lists every connected engine (name, hostname, OS,
architecture, version, last activity and assigned task count) plus the NCWS
server itself. A newly pending version is dispatched to one random connected
engine; if no engine is online it stays queued until the next connection. If the
chosen engine drops mid-audit, the task is immediately reassigned to another
online engine, and a late result from the old owner is rejected as stale.

The completed audit data is a `.7z` archive (`manifest.json`,
`databases/history.db`, `resources/audits/*.json`). The engine returns it in the
`audit.result` base64 fields; NCWS verifies the 7z signature and SHA-256, stores
it under `AuditEngine:PackageDirectory` and serves it at
`/admin/api/audit/packages/{versionId}`.

Pending hosted versions are staged on the NCWS disk and only uploaded to the
bucket when an audit approves them. Deleting a version or project removes its
staging directory; a rejected version keeps its file locally for inspection
until it is re-uploaded or deleted.

Uploads relay through NCWS by design: the bytes must be checked and staged
locally before any bucket write. Hosted uploads use one `PUT` to the staging
URL; there is no multipart branch for mods any more. Downloads still answer
`302` to a presigned URL (or the external link), so download traffic does not
relay through NCWS.

## Publishing

Authors publish through the business port:

- `POST /api/mods/{projectId}/versions` creates a version with a unique number.
- `POST /api/mods/versions/{versionId}/file` starts a hosted upload; the body
  carries `size`, `extension` (`.dll`), `fileName` and an optional content type.
  It returns a single staging URL.
- `PUT` that URL streams the bytes into the local staging area; the URL token is
  the credential and expires with the upload session.
- `POST /api/mods/versions/{versionId}/file/external` registers an external
  link instead; the body is `{"url": "https://..."}`. Only absolute https URLs
  are accepted (loopback http is allowed for local testing), the link must
  answer a `HEAD` request and end in `.dll` before the version is recorded.
- `POST /api/mods/versions/{versionId}/file/complete` verifies the staged size
  and starts the seal/audit step.

The admin panel can do everything authors can, plus review and publish gates:
`POST /admin/api/repo/versions/{versionId}/file/external` registers an
external link on behalf of a third-party author.

## Download

`GET /api/mods/versions/{versionId}/file` checks visibility, the audit status,
counts the download and answers `302` with the final URL. Pending and rejected
versions return `403`; pending bytes are served only to the audit engine on its
own port. Clients follow redirects; the redirect target serves the bytes with
full bandwidth of its own network (Cloudflare edge for R2, GitHub for release
assets).

Dead external links are reported at startup so their authors can move the
files.

## Configuration

`Repository:Storage:Endpoint` selects the backend. Leaving it empty disables
hosted uploads entirely: the repository then accepts external links only,
which is a valid zero-storage deployment. For Cloudflare R2:

```yaml
Repository:
  Storage:
    # From the R2 dashboard, S3 API endpoint
    Endpoint: https://<account-id>.r2.cloudflarestorage.com
    # The public address the browser uses; sign urls for the custom domain
    # bound to the bucket (cdn.example.org) so downloads ride the CF edge
    PublicEndpoint: https://cdn.example.org
    AccessKey: <r2 api token access key>
    SecretKey: <r2 api token secret>
    Region: auto
  External:
    # Optional proxy used when verifying external links from this network
    Proxy: ''
  Upload:
    # Default mod DLL cap (0.5 GB); values above 1 GB are clamped in code
    ModFileMaxBytes: 536870912
  Staging:
    # Pending uploads stay here until approval; relative to the program directory
    Directory: staging```

When the bucket is reachable through Cloudflare, set `Endpoints:Cdn:Enabled`
to `false`: the dedicated cdn port only exists to relay signed requests to a
self-hosted backend, which an R2 deployment does not have.
