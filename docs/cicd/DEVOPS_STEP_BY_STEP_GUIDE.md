# VeriDex ADA — DevOps API & CI/CD Step-by-Step Guide

**Version:** `v1`  
**Swagger UI:** `https://<host>/api/swagger` *(local direct: `http://localhost:5000/swagger`)*  
**OpenAPI 3.1 Spec:** `https://<host>/api/openapi/v1.json` *(offline copy: `docs/cicd/openapi.json`)*

---

## Overview & Authentication Model

The Swagger interface is scoped strictly to **CI/CD, Accessibility Scanning, Report Export, Login, and Health endpoints** (portal admin/widget/internal UI endpoints are excluded).

| Auth Mechanism | Header | Who Uses It | Applies To |
| :--- | :--- | :--- | :--- |
| **Admin Secret** | `X-Admin-Secret: <CI_ADMIN_SECRET>` | Platform / DevOps admins | `GET /api/ci/keys`, `POST /api/ci/keys`, `POST /api/ci/keys/{id}/rotate`, `DELETE /api/ci/keys/{id}` |
| **Admin JWT** | `Authorization: Bearer <token>` | Signed-in Admin users | Key management (`/api/ci/keys*`) and `/api/Scans/*` |
| **CI API Key** | `X-Api-Key: vk_ci_...` | GitHub Actions & CI runners | `POST /api/ci/scans`, `GET /api/ci/scans/{id}`, `POST /api/ci/ingest`, plus `/api/Scans/*` & report exports |

### Environment Variables Required on the Backend Server

Ensure these are configured in `.env` (or container environment) on the hosted VeriDex ADA server:

```dotenv
CI_ADMIN_SECRET=replace-with-a-strong-random-admin-secret
MONGODB_CI_KEYS_COLLECTION=ci_keys
CICD_EXPOSE_OPENAPI=true
```

---

## Exposed Swagger Endpoints Summary

| Method | Path | Auth | Purpose |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/Health` | Anonymous | Verify API liveness and storage backend |
| `POST` | `/api/Auth/login` | Anonymous | Obtain an Admin JWT Bearer token |
| `GET` | `/api/ci/keys` | Admin Secret or Admin JWT | List issued CI keys (metadata & prefixes only) |
| `POST` | `/api/ci/keys` | Admin Secret or Admin JWT | Mint a new long-lived `vk_ci_...` API key |
| `POST` | `/api/ci/keys/{id}/rotate` | Admin Secret or Admin JWT | Expire old key immediately & issue replacement |
| `DELETE` | `/api/ci/keys/{id}` | Admin Secret or Admin JWT | Revoke a key permanently |
| `POST` | `/api/ci/scans` | `X-Api-Key` | Queue a single-page or site-wide scan from CI |
| `GET` | `/api/ci/scans/{id}` | `X-Api-Key` | Poll scan status & evaluate pass/fail thresholds |
| `POST` | `/api/ci/ingest` | `X-Api-Key` | Save a runner-local scan (`localhost` builds) + evaluate gate |
| `POST` | `/api/Scans` | `X-Api-Key` or JWT | Standard scan creation (supports optional CI metadata) |
| `GET` | `/api/Scans/{id}` | `X-Api-Key` or JWT | Fetch standard scan record |
| `GET` | `/api/Scans/{id}/report.pdf` | `X-Api-Key` or JWT | Download branded PDF compliance report |
| `GET` | `/api/Scans/{id}/report.csv` | `X-Api-Key` or JWT | Download CSV violation export |

---

## Step 1: Verify API Readiness

Before configuring CI pipelines, confirm the service responds cleanly:

```bash
curl -sS https://wmttest.co.in/api/Health
```

Expected response (`200 OK`):

```json
{
  "status": "healthy",
  "timestamp": "2026-12-07T09:00:00Z",
  "version": "1.0.0",
  "storage": "mongodb"
}
```

---

## Step 2: Authenticate as an Admin (Swagger UI or CLI)

To create or rotate CI keys, authenticate using **either** the server `CI_ADMIN_SECRET` or an **Admin user login**:

### Option A: Using Swagger UI (`https://<host>/api/swagger`)
1. Call `POST /api/Auth/login` with your Admin credentials:
   ```json
   {
     "email": "admin@veridexsolutions.ai",
     "password": "<your-admin-password>"
   }
   ```
2. Copy `accessToken` from the response.
3. Click **Authorize** at the top right of Swagger UI:
   - Paste `<accessToken>` into **BearerAuth** *(for Admin JWT)*, **or**
   - Paste `<CI_ADMIN_SECRET>` into **AdminSecretAuth** (`X-Admin-Secret`).

### Option B: Using `curl`
```bash
ADMIN_JWT=$(curl -sS -X POST "https://wmttest.co.in/api/Auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@veridexsolutions.ai","password":"YOUR_PASSWORD"}' \
  | jq -r '.accessToken')
```

### Option C: Admin Dashboard UI (1-Click Key Management)
1. Sign in as Admin on the VeriDex ADA website (`/`).
2. Open **Admin -> CI/CD Keys**.
3. Click **Generate Key**, copy the one-time `vk_ci_...` token, or use **Rotate** / **Revoke** directly in the UI *(no `curl` or Swagger required)*.
4. Copy the pre-configured **GitHub Actions YAML** (Local PR Build or Staging URL) directly from the page.

---

## Step 3: Issue, Rotate, and Revoke CI API Keys

CI keys (`vk_ci_...`) remain valid indefinitely until rotated or revoked. Only their SHA-256 hash is stored on the server, so the plaintext key is returned **once** on creation.

### 3.1 Generate a New Key
```bash
curl -sS -X POST "https://wmttest.co.in/api/ci/keys" \
  -H "Content-Type: application/json" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET" \
  -d '{
    "name": "storefront-github-actions",
    "createdBy": "devops@veridexsolutions.ai"
  }'
```
*(You can replace `-H "X-Admin-Secret: $CI_ADMIN_SECRET"` with `-H "Authorization: Bearer $ADMIN_JWT"`.)*

Example response (`201 Created`):
```json
{
  "key": {
    "id": "6f8b3c12-4d90-4a1e-9a4b-1234567890ab",
    "name": "storefront-github-actions",
    "keyPrefix": "vk_ci_a1b2c3d4...",
    "createdBy": "devops@veridexsolutions.ai",
    "isActive": true,
    "createdAt": "2026-12-07T09:05:00Z"
  },
  "apiKey": "vk_ci_a1b2c3d4e5f60718293a4b5c6d7e8f9011223344",
  "notice": "Store this API key securely now. Plaintext keys cannot be retrieved later; rotating or revoking this key immediately invalidates it."
}
```
Copy `apiKey` into your GitHub repository:  
**Settings -> Secrets and variables -> Actions -> New repository secret -> `VERIDEX_API_KEY`**.

### 3.2 List Keys (Prefixes & Usage Audit)
```bash
curl -sS "https://wmttest.co.in/api/ci/keys" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET"
```

### 3.3 Rotate a Key (Expires Old Key Immediately)
When rotating secrets or responding to a leak, call `/rotate` with the key's `id`:
```bash
curl -sS -X POST "https://wmttest.co.in/api/ci/keys/<KEY_ID>/rotate" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET"
```
- The old `vk_ci_...` token is **immediately rejected with `401 Unauthorized`** on the next request.
- Update `VERIDEX_API_KEY` in GitHub Secrets with the new `apiKey` returned.

### 3.4 Revoke a Key Permanently
```bash
curl -sS -X DELETE "https://wmttest.co.in/api/ci/keys/<KEY_ID>" \
  -H "X-Admin-Secret: $CI_ADMIN_SECRET"
```
Returns `204 No Content`. Any subsequent pipeline call using that key returns `401 Unauthorized`.

---

## Step 4: Start a CI Accessibility Scan (`POST /api/ci/scans`)

Use `X-Api-Key` (`vk_ci_...`) from your pipeline step to audit a publicly reachable staging or PR preview URL.

### Scan Options
- **Single-page vs. full website:** set `maxPages: 1` for homepage/landing page checks, or `2` to `50` to crawl internal links and `sitemap.xml`.
- **Supported `standard` values:**
  - `wcag21aa` — WCAG 2.1 Level A & AA
  - `wcag22aa` — WCAG 2.2 Level A & AA
  - `section508` — U.S. Federal Section 508
  - `all` — Combined rule set *(default)*

### Request
```bash
curl -sS -X POST "https://wmttest.co.in/api/ci/scans" \
  -H "Content-Type: application/json" \
  -H "X-Api-Key: $VERIDEX_API_KEY" \
  -d '{
    "url": "https://staging.example.com",
    "maxPages": 5,
    "standard": "wcag21aa",
    "source": "github-actions",
    "repository": "WaterMarc-Tech/storefront",
    "branch": "feature/checkout",
    "prNumber": 42,
    "commitSha": "e8d41a2"
  }'
```

Response (`202 Accepted`):
```json
{
  "id": "9a7c2b10-1234-4abc-9def-001122334455",
  "status": "pending",
  "url": "https://staging.example.com/",
  "createdAt": "2026-12-07T09:10:00Z",
  "pollUrl": "/api/ci/scans/9a7c2b10-1234-4abc-9def-001122334455",
  "ciMetadata": {
    "source": "github-actions",
    "repository": "WaterMarc-Tech/storefront",
    "branch": "feature/checkout",
    "prNumber": 42,
    "commitSha": "e8d41a2",
    "ciKeyId": "6f8b3c12-4d90-4a1e-9a4b-1234567890ab",
    "ciKeyName": "storefront-github-actions"
  }
}
```

---

## Step 5: Poll & Enforce the Pass/Fail Gate (`GET /api/ci/scans/{id}`)

Poll the returned `id` every 5 seconds with query thresholds (`minScore`, `maxCritical`, `maxSerious`):

```bash
curl -sS \
  -H "X-Api-Key: $VERIDEX_API_KEY" \
  "https://wmttest.co.in/api/ci/scans/$SCAN_ID?minScore=85&maxCritical=0&maxSerious=2"
```

### Status Progression
- While `scan.status` is `"pending"` or `"scanning"`, `policy` is `null` — continue polling.
- When `scan.status` becomes `"completed"`, inspect `summary` and `policy`:

```json
{
  "scan": {
    "id": "9a7c2b10-1234-4abc-9def-001122334455",
    "status": "completed",
    "url": "https://staging.example.com/",
    "result": {
      "score": 78,
      "standard": "wcag21aa",
      "violationCount": 4,
      "passCount": 42
    }
  },
  "summary": {
    "critical": 1,
    "serious": 2,
    "moderate": 1,
    "minor": 0,
    "unknown": 0,
    "totalViolations": 4,
    "totalFailingNodes": 7
  },
  "policy": {
    "passed": false,
    "minScore": 85,
    "maxCritical": 0,
    "maxSerious": 2,
    "score": 78,
    "criticalCount": 1,
    "seriousCount": 2,
    "failureReasons": [
      "Score 78 is below required minimum 85.",
      "Critical violation rules (1) exceed maximum allowed (0)."
    ]
  }
}
```

In your CI job:
- If `scan.status == "failed"` -> exit `1`.
- If `policy.passed == false` -> print `policy.failureReasons[]` and exit `1` to block the Pull Request merge.
- If `policy.passed == true` -> exit `0`.

---

## Step 6: Download PDF & CSV Compliance Artifacts

Attach executive PDF or raw CSV violation exports directly to GitHub Actions artifacts or PR links:

```bash
# PDF report
curl -fL -H "X-Api-Key: $VERIDEX_API_KEY" \
  "https://wmttest.co.in/api/Scans/$SCAN_ID/report.pdf" \
  -o "veridex-ada-report.pdf"

# CSV violation table
curl -fL -H "X-Api-Key: $VERIDEX_API_KEY" \
  "https://wmttest.co.in/api/Scans/$SCAN_ID/report.csv" \
  -o "veridex-ada-report.csv"
```

---

## Step 7: Runner-Local (`http://localhost`) Builds via VeriDex GitHub Action & `/api/ci/ingest`

The hosted VeriDex server enforces SSRF protection and blocks `localhost`, `127.0.0.1`, and private network ranges.

For unreleased PR builds served on `http://localhost:3000` inside a GitHub Actions runner:
1. Use the repository's composite GitHub Action (`uses: WaterMarc-Tech/veridex-ada@main` defined in `action.yml`) **or** run headless `VeridexAda.Cli` inside the runner:
   ```bash
   dotnet run --project veridex_ada_server/src/VeridexAda.Cli/VeridexAda.Cli.csproj -c Release -- \
     --url http://localhost:3000 \
     --mode local \
     --standard wcag21aa \
     --max-pages 5 \
     --min-score 85 \
     --max-critical 0 \
     --api-url https://wmttest.co.in \
     --api-key "$VERIDEX_API_KEY"
   ```
2. Locally inside the runner, `VeridexAda.Cli` executes Playwright + `axe-core` with your exact scoring weights, evaluates policy thresholds, writes `veridex-scan-result.json`, and uploads the completed result via `POST /api/ci/ingest` so PR metadata badges (`GitHub Actions`, repo, branch, `PR #`), History, Admin Dashboard, and PDF/CSV reports are persisted automatically.

Look at `docs/cicd/ada-local-build-gate.yml` for a complete copy-paste workflow for runner-local PR builds.

---

## Step 8: Drop-In GitHub Actions Workflow & Branch Protection

1. Copy `docs/cicd/ada-compliance-gate.yml` into the target repository at `.github/workflows/ada-compliance.yml`.
2. In the target repository's GitHub settings:
   - **Secret:** `VERIDEX_API_KEY` (`vk_ci_...`)
   - **Variable:** `ADA_TARGET_URL` (e.g. `https://staging.example.com`)
   - **Variable (optional):** `VERIDEX_API_BASE_URL` (defaults to `https://wmttest.co.in`)
3. Under **Settings -> Branches -> Branch protection rules (`main`)**, enable **Require status checks to pass before merging** and select **`VeriDex ADA Compliance Audit`**.

What the workflow automates on every run:
- Starts the scan, polls with `minScore` and `maxCritical`, and fails the check (`exit 1`) if non-compliant.
- Posts or updates a sticky **PR Scorecard Comment** with violation tables and PDF/CSV links.
- On `main` branch pushes, opens (or updates) an `ada-compliance` GitHub Issue when thresholds fail and **auto-closes** it once compliance is restored.

---

## Troubleshooting & Status Codes

| Status | Meaning | Resolution |
| :--- | :--- | :--- |
| `400 Bad Request` | Missing/invalid URL, disallowed private IP on `/api/ci/scans`, or report requested before scan finished | Use a public HTTPS URL (or `/api/ci/ingest` for `localhost`), and wait until `status == "completed"`. |
| `401 Unauthorized` | Missing/invalid `X-Admin-Secret`, `Authorization` JWT, or revoked/rotated `X-Api-Key` | Rotate/issue a new key and update the `VERIDEX_API_KEY` secret in GitHub Actions. |
| `403 Forbidden` | Key or user attempted to read a scan/report created by a different key/user | Poll and export reports using the same `X-Api-Key` (or an Admin account). |
| `404 Not Found` | Scan ID or Key ID does not exist | Verify the UUID returned by `POST /api/ci/scans` or `POST /api/ci/keys`. |
| `503 Service Unavailable` | `CI_ADMIN_SECRET` is not set when calling `/api/ci/keys*` without an Admin JWT | Set `CI_ADMIN_SECRET` in `.env` / environment, or authenticate via `POST /api/Auth/login`. |
