# Veridex ADA - Deployment and Usage Manual

This manual provides step-by-step instructions for deploying and using Veridex ADA, a complete accessibility auditing platform with an embeddable widget.

## Table of Contents

1. [Prerequisites](#prerequisites)
2. [Initial Setup](#initial-setup)
3. [Building the Application](#building-the-application)
4. [Running Veridex ADA](#running-veridex-ada)
5. [Using the Dashboard](#using-the-dashboard)
6. [Deploying the Widget](#deploying-the-widget)
7. [Installing Widget on Other Websites](#installing-widget-on-other-websites)
8. [Troubleshooting](#troubleshooting)
9. [Configuration](#configuration)

---

## Prerequisites

Before you begin, ensure you have the following installed on your computer:

### Required Software

1. **.NET SDK 10.0 or later**
   - Download from: https://dotnet.microsoft.com/download
   - Verify installation: `dotnet --version`
   - Should show: `10.0.100` or later

2. **Node.js 18.0 or later**
   - Download from: https://nodejs.org/
   - Verify installation: `node --version`
   - Should show: `v18.0.0` or later

3. **PowerShell** (for Playwright browser installation)
   - Included with Windows
   - macOS/Linux: Install PowerShell from https://github.com/PowerShell/PowerShell

### System Requirements

- **Operating System**: Windows 10/11, macOS 10.15+, or Linux
- **RAM**: 4GB minimum, 8GB recommended
- **Disk Space**: 2GB for application and dependencies
- **Internet Connection**: Required for initial setup and scanning external websites

---

## Initial Setup

### Step 1: Extract or Clone the Project

If you received Veridex ADA as a zip file:
```bash
unzip veridex-ada.zip
cd veridex_ada
```

If using git:
```bash
git clone <repository-url>
cd veridex_ada
```

### Step 2: Install Backend Dependencies

```bash
cd veridex_ada_server
dotnet restore
```

This downloads all .NET packages including Playwright for browser automation.

### Step 3: Install Playwright Browsers

Playwright needs Chromium to scan websites. Install it with:

```bash
# From the project root
pwsh veridex_ada_server/src/VeridexAda.Api/bin/Debug/net10.0/playwright.ps1 install chromium
```

**Note**: If you haven't built the project yet, the path above won't exist. You can skip this step and return to it after the first build.

### Step 4: Install Frontend Dependencies

```bash
cd ../veridex_ada_client
npm install --legacy-peer-deps
```

The `--legacy-peer-deps` flag resolves dependency conflicts in Vue 3 ecosystem.

**Troubleshooting npm permission errors**: If you see `EACCES` errors:
```bash
# Option 1: Fix npm permissions
sudo chown -R $(whoami) ~/.npm

# Option 2: Use a different cache directory
npm install --legacy-peer-deps --cache=/tmp/npm-cache
```

---

## Building the Application

### Automated Build (Recommended)

Use the provided build script:

```bash
cd scripts
./build-all.sh
```

This script:
1. Builds the .NET backend
2. Runs backend tests
3. Installs frontend dependencies (if needed)
4. Builds the dashboard
5. Builds the widget
6. Copies widget assets to backend
7. Reports bundle sizes

### Manual Build

If you prefer to build components individually:

#### Backend
```bash
cd veridex_ada_server
dotnet build --configuration Release
dotnet test --configuration Release
```

#### Dashboard
```bash
cd veridex_ada_client
npm run build
```

Output: `dist/` directory with static HTML/CSS/JS

#### Widget
```bash
cd veridex_ada_client
npm run build:widget
```

Output: `dist/widget/veridex-ada.js` (standalone bundle)

#### Copy Widget to Backend
```bash
cp -r veridex_ada_client/dist/widget/* veridex_ada_server/src/VeridexAda.Api/wwwroot/widget/
```

This makes the widget accessible at `http://your-domain/widget/veridex-ada.js`

---

## Running Veridex ADA

### Development Mode

**Start Backend** (Terminal 1):
```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run
```

The API will be available at: **http://localhost:5000**

**Start Frontend Dev Server** (Terminal 2):
```bash
cd veridex_ada_client
npm run dev
```

The dashboard will be available at: **http://localhost:5173**

### Production Mode

For production, serve the built frontend through the backend:

1. Build everything (see [Building the Application](#building-the-application))

2. Copy dashboard to backend's wwwroot:
```bash
cp -r veridex_ada_client/dist/* veridex_ada_server/src/VeridexAda.Api/wwwroot/
```

3. Run backend:
```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run --configuration Release
```

4. Access everything at: **http://localhost:5000**

The backend serves both API endpoints and static files.

---

## Using the Dashboard

### Starting Your First Audit

1. **Sign In & Open Dashboard**
   - Navigate to `http://localhost:5000` (or your deployed domain)
   - Sign in or create an account (`/login`), or sign in as the seeded administrator (`ADMIN_EMAIL` / `ADMIN_PASSWORD`) to access **Admin Governance**
   - You'll see the Overview page with summary metrics and quick actions

2. **Configure and Launch an Audit**
   - Click "New Audit" in navigation (`/audit`)
   - Enter your target URL (e.g., `https://veridexsolutions.ai` or `https://example.com`)
   - Select your **Compliance Standard** (`WCAG 2.1 AA`, `WCAG 2.2 AA`, `Section 508`, or `Comprehensive`)
   - Select your **Audit Scope & Depth**:
     - **Single Page** (~2–4s): Audits the exact target URL
     - **Full Website** (up to 50 pages): Discovers `/sitemap.xml` and internal same-origin links automatically
   - Click "Start Single Page Audit" / "Start Full Website Audit"

3. **Monitor Live Scan Progress & View Results**
   - While auditing, live progress displays stage milestones (single page) or `pagesCompleted / pagesDiscovered` counts (multi-page crawl) with elapsed time
   - When complete, review the **Accessibility Score** (0–100), **Scanned Pages Breakdown Table**, **Violation Breakdown**, and **Target Element Inspector** (`[/about] button.cta-btn`)

4. **Download Detailed PDF or CSV Report**
   - Click **"Download PDF Report"** or **"Download CSV"** in the results header or History view
   - A 2-stage progress bar tracks server report generation and streaming byte download

### Managing Scan History & Admin Governance

1. **Private Audit Archive (`/history`)**
   - Click "History" in navigation to see your account's saved audits with timestamps, scores, and direct PDF/CSV download buttons
   - Delete individual records or clear your own history

2. **Widget Deployment & Telemetry (`/install`)**
   - Copy the pre-populated snippet (automatically includes your `data-site-key`) and view **My Deployed Websites** load counts

3. **Admin Governance Panel (`/admin`, Admin role only)**
   - Inspect platform-wide totals, user accounts (suspend/restore access), active widget websites, and **block/unblock** widget rendering on any hostname or global domain

---

## Deploying the Widget

The embeddable accessibility widget allows users of other websites to customize their viewing experience. Here's how to deploy it:

### Step 1: Configure Your Public URL

Edit `veridex_ada_server/src/VeridexAda.Api/appsettings.json`:

```json
{
  "Veridex": {
    "PublicUrl": "https://your-domain.com",
    "DataDirectory": "./data"
  }
}
```

Replace `https://your-domain.com` with your actual deployed domain.

### Step 2: Build and Deploy

1. Run the build script:
```bash
./scripts/build-all.sh
```

2. Verify widget file exists:
```bash
ls -lh veridex_ada_server/src/VeridexAda.Api/wwwroot/widget/veridex-ada.js
```

3. Deploy your backend to your server (see deployment options below)

### Step 3: Generate Integration Snippet

1. Open your deployed Veridex ADA dashboard
2. Click "Install Widget" in navigation
3. The snippet is automatically generated with your `PublicUrl`
4. Example snippet:

```html
<script
  src="https://your-domain.com/widget/veridex-ada.js"
  data-api-base="https://your-domain.com"
  data-site-key="vk_live_your_site_key"
  data-position="bottom-right"
  defer
></script>
```

### Deployment Options

#### Option A: Self-Hosted Server

1. Copy built files to your server
2. Install .NET Runtime on server
3. Run with systemd/pm2/supervisord
4. Configure reverse proxy (nginx/Apache) with HTTPS

Example nginx config:
```nginx
server {
    listen 443 ssl;
    server_name your-domain.com;
    
    ssl_certificate /path/to/cert.pem;
    ssl_certificate_key /path/to/key.pem;
    
    location / {
        proxy_pass http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection keep-alive;
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

#### Option B: Cloud Platforms

**Azure App Service:**
```bash
dotnet publish -c Release
az webapp up --name veridex-ada --resource-group myResourceGroup
```

**AWS Elastic Beanstalk:**
```bash
dotnet publish -c Release -o ./publish
eb init
eb create
eb deploy
```

**Google Cloud Run:**
```bash
# Add Dockerfile to project
gcloud run deploy veridex-ada --source .
```

---

## Installing Widget on Other Websites

### For Website Owners

After deploying Veridex ADA, share this snippet with website owners:

```html
```html
<!-- VeriDex ADA Accessibility Widget -->
<script
  src="https://your-veridex-domain.com/widget/veridex-ada.js"
  data-api-base="https://your-veridex-domain.com"
  data-site-key="vk_live_your_site_key"
  data-position="bottom-right"
  defer
></script>
```

**Installation Steps:**

1. Copy the snippet above
2. Replace `your-veridex-domain.com` with your actual domain
3. Paste the snippet before the closing `</body>` tag in your HTML
4. Deploy your website
5. A floating accessibility button will appear in the bottom-right corner

### Widget Configuration Options

Customize the widget behavior with data attributes:

```html
<script
  src="https://your-domain.com/widget/veridex-ada.js"
  data-api-base="https://your-domain.com"
  data-position="bottom-left"
  defer
></script>
<!-- Positions: bottom-right, bottom-left, top-right, top-left -->
```

### Widget Features

Users can customize:
- **Assistive Reading**: Built-in Voice Screen Reader (TTS) with multi-speed controls, Reading Mask focus ruler, and High-Contrast Large Cursor.
- **5 Accessibility Profiles**: Seizure Safe, Vision Impaired, ADHD Friendly, Cognitive & Dyslexia, and Motor Skills.
- **Typography & Layout**: Scalable text (-2 to +5), Dyslexia friendly font, Heading highlighter, Left alignment, and Spacing boosters.
- **Visual & Sensory**: Contrast inversion, Monochrome / Grayscale, Animation killer, Hide images, and Focus highlighter.

Preferences persist across sessions using localStorage.

### Widget Compatibility

The widget works on:
- Plain HTML websites
- WordPress and CMS sites
- React / Next.js applications
- Vue / Nuxt applications
- Angular applications
- Any modern website with JavaScript enabled

No framework dependencies required on the host site.

---

## Troubleshooting

### Widget Not Appearing

**Problem**: The accessibility button doesn't show up on the website.

**Solutions**:

1. **Check Console for Errors**
   - Open browser DevTools (F12)
   - Look for JavaScript errors
   - Common issues: 404 (file not found), CORS errors

2. **Verify Widget URL**
   - Open `https://your-domain.com/widget/veridex-ada.js` in browser
   - Should download JavaScript file
   - If 404: Widget not copied to wwwroot (rebuild)

3. **Check data-api-base**
   - Must match your backend URL exactly
   - Include protocol: `https://`, not just `example.com`
   - No trailing slash: `https://example.com` not `https://example.com/`

4. **Content Security Policy (CSP)**
   - If your website has strict CSP headers, add:
   ```
   script-src 'self' https://your-veridex-domain.com;
   connect-src 'self' https://your-veridex-domain.com;
   ```

### CORS Errors

**Problem**: Browser console shows CORS errors when widget loads.

**Solution**: Configure CORS in `appsettings.json`:

```json
{
  "Veridex": {
    "AllowedOrigins": [
      "https://website1.com",
      "https://website2.com"
    ]
  }
}
```

For development (not production):
```json
{
  "Veridex": {
    "AllowedOrigins": ["*"]
  }
}
```

### Scans Failing

**Problem**: Scans get stuck in "scanning" status or fail immediately.

**Solutions**:

1. **Playwright Browsers Not Installed**
   ```bash
   pwsh veridex_ada_server/src/VeridexAda.Api/bin/Release/net11.0/playwright.ps1 install chromium
   ```

2. **URL Not Accessible**
   - Ensure URL is publicly accessible (not localhost)
   - Check URL format: include `https://` or `http://`
   - For local testing, use `file:///` URLs

3. **SSRF Protection Blocking**
   - Veridex blocks private IP ranges for security
   - Cannot scan: `localhost`, `192.168.x.x`, `10.x.x.x`, `172.16-31.x.x`
   - Use public domains or disable protection (not recommended)

4. **Check Backend Logs**
   ```bash
   cd veridex_ada_server/src/VeridexAda.Api
   dotnet run
   # Watch for error messages
   ```

### Build Errors

**Problem**: `npm install` fails with EACCES permissions error.

**Solution**:
```bash
sudo chown -R $(whoami) ~/.npm
npm install --legacy-peer-deps
```

**Problem**: `dotnet build` fails with package restore errors.

**Solution**:
```bash
dotnet nuget locals all --clear
dotnet restore --force
dotnet build
```

### Widget Not Persisting Preferences

**Problem**: User preferences reset on page reload.

**Solutions**:

1. **localStorage Disabled**
   - Widget requires localStorage
   - Check browser privacy settings
   - Incognito/Private mode may block localStorage

2. **Multiple Instances**
   - Only one widget instance per page
   - Check for duplicate `<script>` tags

3. **Cache Issues**
   - Hard refresh: Ctrl+Shift+R (Windows/Linux) or Cmd+Shift+R (Mac)
   - Clear browser cache

### High Memory Usage During Scans

**Problem**: Backend consumes excessive memory.

**Solutions**:

1. **Limit Concurrent Scans**
   - Currently, scans run sequentially
   - Avoid starting multiple scans simultaneously

2. **Clean Up Old Scans**
   - Delete old scan data from History page
   - Or manually delete files in `data/` directory

3. **Increase Server Resources**
   - Playwright requires ~500MB RAM per scan
   - Recommended: 2GB+ RAM for production

### HTTP vs HTTPS Issues

**Problem**: Widget works locally but not on deployed site.

**Solution**: Ensure consistent protocol:
- If your site uses HTTPS, Veridex must use HTTPS
- Mixed content (HTTPS page loading HTTP resources) is blocked by browsers
- Use SSL certificate on your Veridex deployment

---

## Configuration

### Backend Configuration

Edit `veridex_ada_server/src/VeridexAda.Api/appsettings.json` (and configure `.env` for MongoDB):

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.Playwright": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Veridex": {
    "DataDirectory": "./data",
    "PublicUrl": null,
    "Cors": {
      "Enabled": true,
      "AllowedOrigins": ["*"]
    },
    "MongoDb": {
      "ConnectionString": "",
      "DatabaseName": "ada_tool_veridex",
      "CollectionName": "scans"
    }
  }
}
```

**Configuration Options**:

- `PublicUrl`: Your deployed domain (used in widget snippet generation)
- `DataDirectory`: Local fallback / legacy JSON import directory when `MONGODB_URI` is unset
- `Cors.AllowedOrigins`: CORS whitelist (use `["*"]` for development only)
- `MongoDb` / `.env` (`MONGODB_URI`, `MONGODB_DB`, `MONGODB_COLLECTION`, `JWT_SECRET`, `ADMIN_EMAIL`, `ADMIN_PASSWORD`, `ADMIN_NAME`): Primary MongoDB and JWT authentication settings (never commit `.env` with real credentials to Git)

### Environment-Specific Settings

Configure MongoDB, JWT signing secret, and admin seed credentials via `.env` (copy `.env.example` to `.env`) or export environment variables:

```bash
export MONGODB_URI="mongodb://<username>:<password>@<host>:27017/?authSource=admin"
export MONGODB_DB="ada_tool_veridex"
export JWT_SECRET="replace-with-strong-32-char-random-secret"
export ADMIN_EMAIL="admin@veridex.ai"
export ADMIN_PASSWORD="ChangeMeToStrongPassword123!"
export ADMIN_NAME="VeriDex Administrator"
export Veridex__PublicUrl="https://veridex.example.com"
export Veridex__DataDirectory="/var/veridex/data"
export Veridex__Cors__AllowedOrigins__0="https://client1.com"
export Veridex__Cors__AllowedOrigins__1="https://client2.com"

dotnet run
```

Or use `appsettings.Production.json`:

```json
{
  "Veridex": {
    "PublicUrl": "https://veridex.example.com",
    "DataDirectory": "/var/veridex/data",
    "AllowedOrigins": [
      "https://client1.com",
      "https://client2.com"
    ]
  }
}
```

### Frontend Development Configuration

Edit `veridex_ada_client/vite.config.ts` to change API proxy:

```typescript
server: {
  proxy: {
    '/api': 'http://localhost:5000'  // Change port if needed
  }
}
```

---

## Security Considerations

### SSRF Protection

Veridex includes built-in Server-Side Request Forgery (SSRF) protection:

- Blocks scanning of private IP ranges (192.168.x.x, 10.x.x.x, 172.16-31.x.x)
- Blocks localhost and loopback addresses
- Blocks cloud metadata endpoints (169.254.169.254)
- Validates redirect destinations

**Note**: SSRF protection cannot be disabled without code changes (by design).

### CORS Configuration

For production, specify exact origins:

```json
{
  "Veridex": {
    "AllowedOrigins": [
      "https://yourwebsite.com",
      "https://www.yourwebsite.com"
    ]
  }
}
```

**Never use `["*"]` in production** - it allows any website to embed your widget and use your scanning resources.

### Data Privacy

- Scan, user, and widget telemetry records are persisted in **MongoDB** (`ada_tool_veridex`) when `MONGODB_URI` is set, or locally in fallback repositories when unset
- Credentials are loaded from `.env` or host environment variables (`MONGODB_URI`, `JWT_SECRET`, `ADMIN_PASSWORD`) and excluded from Git via `.gitignore`
- No scan data is sent to third-party analytics services
- User widget preferences stored in browser `localStorage` only
- All `/api/scans` and `/api/admin` endpoints enforce JWT Bearer authentication and user/role authorization

---

## Support and Documentation

### File Locations

- **Backend**: `veridex_ada_server/src/VeridexAda.Api/`
- **Frontend**: `veridex_ada_client/src/`
- **Widget**: `veridex_ada_client/src/widget/`
- **Test Fixtures**: `fixtures/`
- **Scan Data**: Stored in MongoDB (`ada_tool_veridex.scans`) when `MONGODB_URI` is configured, or `data/` fallback directory

### Logs

Backend logs are written to console. To save to file:

```bash
dotnet run > logs/veridex.log 2>&1
```

### Testing

Run backend tests:
```bash
cd veridex_ada_server
dotnet test
```

Test with fixture website:

1. Open `fixtures/test-site.html` in browser
2. Copy the file URL (e.g., `file:///path/to/fixtures/test-site.html`)
3. Create new audit with this URL
4. Verify violations are detected

Test widget integration:

1. Build widget: `npm run build:widget`
2. Copy to backend wwwroot
3. Open `fixtures/widget-test.html` in browser
4. Verify accessibility button appears and preferences work

---

## Version Information

- **Veridex ADA**: 1.0.0
- **.NET**: 10.0
- **Vue**: 3.5
- **TypeScript**: 5.7
- **Playwright**: 1.49
- **axe-core**: Embedded offline resource (`axe.min.js`) with dynamic fallback

---

## Quick Reference

### Common Commands

```bash
# Build everything
./scripts/build-all.sh

# Run backend
cd veridex_ada_server/src/VeridexAda.Api && dotnet run

# Run frontend dev server
cd veridex_ada_client && npm run dev

# Run tests
cd veridex_ada_server && dotnet test

# Build widget only
cd veridex_ada_client && npm run build:widget

# Install Playwright browsers
pwsh veridex_ada_server/src/VeridexAda.Api/bin/Debug/net10.0/playwright.ps1 install chromium
```

### Default URLs

- **Backend API**: http://localhost:5000
- **Frontend Dev**: http://localhost:5173
- **Widget**: http://localhost:5000/widget/veridex-ada.js
- **Health Check**: http://localhost:5000/api/health

---

## Getting Help

If you encounter issues not covered in this manual:

1. Check browser console for error messages (F12)
2. Check backend terminal for error logs
3. Verify all prerequisites are installed correctly
4. Review the [Troubleshooting](#troubleshooting) section
5. Check `README.md` for quick start guide

---

**End of Manual**
