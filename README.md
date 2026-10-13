# Veridex ADA

**Premium Website Accessibility Auditing Platform + Embeddable Accessibility Widget**

Veridex ADA is a comprehensive accessibility solution consisting of two integrated products:

1. **Veridex ADA Audit Platform**: Web application that scans websites for accessibility issues, generates detailed reports, and tracks scan history using real browser automation and axe-core accessibility testing.

2. **Veridex ADA Widget**: Lightweight, embeddable accessibility interface that website owners can add to any website using a simple copy-paste JavaScript snippet.

## Technology Stack

### Frontend
- Vue 3 with TypeScript
- Vite build system
- Vue Router
- Lucide icons
- Vitest for testing

### Backend
- .NET 11
- ASP.NET Core Web API
- Microsoft Playwright 1.49 for browser automation
- axe-core for accessibility scanning
- xUnit + FluentAssertions for testing

### Storage
- File-based JSON persistence
- No external database required

## Quick Start

### Prerequisites
- Node.js 18+ and npm
- .NET SDK 11.0+
- PowerShell (for Playwright browser installation)

### Installation

1. **Build everything**
```bash
./scripts/build-all.sh
```

2. **Install Playwright browsers** (one-time setup)
```bash
pwsh veridex_ada_server/src/VeridexAda.Api/bin/Release/net11.0/playwright.ps1 install chromium
```

3. **Start the backend**
```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run
```

The API serves both the backend (http://localhost:5000/api) and frontend (http://localhost:5000).

### Development Mode

To run frontend with hot reload:

**Terminal 1 - Backend:**
```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run
```

**Terminal 2 - Frontend:**
```bash
cd veridex_ada_client
npm run dev
```

Frontend dev server: http://localhost:5173  
Backend API: http://localhost:5000

## Key Features

### Audit Platform
- Real accessibility scanning with Playwright + axe-core
- Transparent scoring algorithm (0-100)
- Detailed violation reports with WCAG references
- Remediation guidance
- Scan history and JSON export
- Security protections (SSRF prevention)

### Embeddable Widget
- Copy-paste integration (no framework required)
- Shadow DOM isolation
- Keyboard accessible and responsive
- Real accessibility preferences:
  - Text size adjustment
  - Contrast enhancement
  - Link underlining
  - Readable font option
  - Text spacing control
  - Focus highlighting
  - Reduced animation
  - Grayscale mode
- Preference persistence
- Graceful degradation

## Widget Integration

After deploying Veridex ADA, copy the embed snippet from the dashboard's "Install Widget" section and paste it into your website's HTML:

```html
<!-- Veridex ADA Accessibility Widget -->
<script
  src="https://YOUR-VERIDEX-ADA-DOMAIN.example/widget/veridex-ada.js"
  data-api-base="https://YOUR-VERIDEX-ADA-DOMAIN.example"
  data-position="bottom-right"
  defer
></script>
<!-- End Veridex ADA Accessibility Widget -->
```

The widget works on any website (WordPress, React, plain HTML, etc.) without requiring the host site to use Vue or any specific framework.

## Documentation

- **[MANUAL.md](MANUAL.md)**: Complete deployment and installation guide for non-technical users
- Backend API: Available at `/swagger` when running in development mode

## Architecture

- **Backend**: Handles server-side scanning, SSRF protection, persistence, and API
- **Dashboard**: Vue SPA for managing scans and configuring widget deployment
- **Widget**: Independently built, framework-agnostic browser asset

## Security

- SSRF protection (loopback/private IP blocking, redirect validation)
- Browser context isolation
- Safe HTML handling
- Bounded resource usage
- CORS configuration
- CSP compatibility

## Testing

### Backend Tests
```bash
cd veridex_ada_server
dotnet test
```

27 tests covering:
- URL validation and SSRF protection
- Scan repository operations
- Health check endpoints
- Security validators

### Test Fixtures

**Scan testing:** Open `fixtures/test-site.html` in a browser, copy the `file://` URL, and create a new audit with it. This page contains intentional accessibility violations.

**Widget testing:** Open `fixtures/widget-test.html` in a browser to verify widget integration and accessibility features work correctly.

## Building for Production

Use the automated build script:
```bash
./scripts/build-all.sh
```

This builds:
- Backend (.NET Release build)
- Dashboard (to `veridex_ada_client/dist/`)
- Widget (to `veridex_ada_client/dist/widget/veridex-ada.js`)
- Copies widget assets to backend `wwwroot/widget/`

The widget bundle is approximately 50-80KB gzipped and works on any website without framework dependencies.

### Manual Build Steps

**Backend:**
```bash
cd veridex_ada_server
dotnet build --configuration Release
dotnet test --configuration Release
```

**Frontend Dashboard:**
```bash
cd veridex_ada_client
npm install --legacy-peer-deps
npm run build
```

**Widget:**
```bash
cd veridex_ada_client
npm run build:widget
cp -r dist/widget/* ../veridex_ada_server/src/VeridexAda.Api/wwwroot/widget/
```

## License

[Your License Here]

## Support

For detailed deployment instructions, troubleshooting, and widget installation guidance, see [MANUAL.md](MANUAL.md).
