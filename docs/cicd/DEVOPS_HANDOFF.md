# VeriDex ADA — DevOps CI/CD Handoff Guide

This document explains how to provision CI API keys, integrate VeriDex ADA into GitHub Actions, enforce score/severity thresholds on Pull Requests, and browse the live OpenAPI/Swagger specification.

---

## 1. Server Configuration (One-Time Setup)

Set these environment variables on the VeriDex ADA API host (`.env` or container configuration — see `.env.example`):

| Variable | Required | Description |
| :--- | :---: | :--- |
| `CI_ADMIN_SECRET` | **Yes** | Strong secret passed via `X-Admin-Secret` when minting, rotating, or revoking CI API keys (`/api/ci/keys*`). |
| `MONGODB_CI_KEYS_COLLECTION` | No | MongoDB collection for CI keys (defaults to `ci_keys`). If `MONGODB_URI` is unset, keys are stored under `<DataDirectory>/ci_keys/`. |
| `CICD_EXPOSE_OPENAPI` | No | `true` by default. Exposes `/openapi/v1.json` and `/swagger` in non-Development environments so DevOps can inspect schemas directly. |

---

## 2. Authentication Model

| Header | Who Uses It | Protected Routes |
| :--- | :--- | :--- |
| `X-Admin-Secret` *(or Admin JWT)* | Platform / DevOps admins | `GET /api/ci/keys`, `POST /api/ci/keys`, `POST /api/ci/keys/{id}/rotate`, `DELETE /api/ci/keys/{id}` |
| `X-Api-Key` (`vk_ci_...`) | GitHub Actions / CI runners | `POST /api/ci/scans`, `GET /api/ci/scans/{id}`, `POST /api/ci/ingest`, plus `/api/scans`, `/api/scans/{id}/report.pdf`, `/api/scans/{id}/report.csv` |
| `Authorization: Bearer <jwt>` | Web & Flutter clients | `/api/scans/*`, `/api/auth/*`, `/api/admin/*`, and `/api/ci/keys*` (admin role) |

### Key Lifecycle (Long-Lived + Instant Rotation)
- Issued keys start with `vk_ci_` and **do not expire automatically**, preventing silent CI pipeline failures.
- Only the **SHA-256 hash** (`KeyHash`) is persisted in storage; the plaintext key is returned **once** upon creation or rotation.
- **Rotating or revoking** a key immediately marks the previous key inactive so any pipeline still using the old key receives `401 Unauthorized` right away.

---

## 3. Managing CI API Keys

### Issue a new key
```bash
curl -sS -X POST "https://wmttest.co.in/api/ci/keys" \
  -H "Content-Type: application/json" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET" \
  -d '{
    "name": "storefront-github-actions",
    "createdBy": "devops@veridexsolutions.ai"
  }'
```
Save the returned `apiKey` (`vk_ci_...`) as `VERIDEX_API_KEY` in the target GitHub repository (`Settings -> Secrets and variables -> Actions`).

### List active/revoked keys (prefixes only)
```bash
curl -sS "https://wmttest.co.in/api/ci/keys" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET"
```

### Rotate a key (immediately expires the old key and issues a replacement)
```bash
curl -sS -X POST "https://wmttest.co.in/api/ci/keys/<KEY_ID>/rotate" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET"
```

### Revoke a key
```bash
curl -sS -X DELETE "https://wmttest.co.in/api/ci/keys/<KEY_ID>" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET"
```

---

## 4. OpenAPI & Swagger Spec

- **Live OpenAPI JSON:** `GET /api/openapi/v1.json` *(or direct `/openapi/v1.json`)*
- **Interactive Swagger UI:** `GET /api/swagger` *(or direct `/swagger`)*
- **Offline Snapshot in Git:** [openapi.json](./openapi.json)

---

## 5. Integrating GitHub Actions

### Flow A — Audit a Staging / PR Preview URL (Standard API Flow)
1. **Start scan:** `POST /api/ci/scans` with `X-Api-Key: <vk_ci_...>`
   ```json
   {
     "url": "https://staging.example.com",
     "maxPages": 5,
     "standard": "wcag21aa",
     "source": "github-actions",
     "repository": "WaterMarc-Tech/target-repo",
     "branch": "feature/header",
     "prNumber": 42,
     "commitSha": "a1b2c3d"
   }
   ```
   Supported `standard` values: `wcag21aa`, `wcag22aa`, `section508`, `all`.  
   Returns `202 Accepted` with `{ id, status: "pending", pollUrl }`.

2. **Poll & evaluate pass/fail gate:** `GET /api/ci/scans/{id}?minScore=85&maxCritical=0&maxSerious=2`
   - While `scan.status` is `"pending"` or `"scanning"`, wait (e.g., 5 seconds) and re-poll.
   - Once `scan.status` is `"completed"`, the response contains:
     - `summary`: `{ critical, serious, moderate, minor, unknown, totalViolations, totalFailingNodes }`
     - `policy`: `{ passed, minScore, maxCritical, maxSerious, score, criticalCount, seriousCount, failureReasons }`
   - If `policy.passed` is `false`, fail the GitHub Actions job (`exit 1`) to block the PR merge.

3. **Download artifacts (optional):**
   - `GET /api/scans/{id}/report.pdf`
   - `GET /api/scans/{id}/report.csv`

A complete, copy-paste workflow implementing PR scorecard comments, `main`-branch GitHub Issue creation/auto-closure, and threshold gating is ready at [ada-compliance-gate.yml](./ada-compliance-gate.yml) *(and via the root `action.yml` composite runner for local builds at [ada-local-build-gate.yml](./ada-local-build-gate.yml))*.

---

### Flow B — Runner-Local (`http://localhost`) Builds via `action.yml` / `VeridexAda.Cli` & `/api/ci/ingest`
The hosted VeriDex API validates target URLs against SSRF rules and intentionally rejects private/loopback addresses (`localhost`, `127.0.0.1`, RFC1918 ranges).

If a repository tests an **unreleased PR build on `http://localhost:<port>` inside the GitHub Actions runner** before deploying anywhere, use the root composite action (`uses: WaterMarc-Tech/veridex-ada@main`, defined in `action.yml`) or run `veridex_ada_server/src/VeridexAda.Cli` inside the runner:
- Runs headless Playwright Chromium + embedded `axe-core` + VeriDex scoring directly against `http://localhost:<port>` inside the runner.
- Uploads the completed result via `POST /api/ci/ingest` (`X-Api-Key: <vk_ci_...>`) so the scan, CI metadata badges, and PDF/CSV reports persist in VeriDex DB identically.
- See [ada-local-build-gate.yml](./ada-local-build-gate.yml) for the ready-to-drop-in workflow.
