# Open Source Licenses & Usage Guide

**Project:** Veridex ADA (Auditing Platform & Embeddable Widget)  
**Location:** `veridex-ada` (Backend: `veridex_ada_server`, Client: `veridex_ada_client`, Mobile/Desktop App: `veridex_ada_app`)  
**Generated Date:** December 2026  

---

## 1. Executive Summary & Legal Overview

All external libraries and packages utilized across both the backend (`veridex_ada_server`) and frontend (`veridex_ada_client`) applications are distributed under recognized, permissive or file-level copyleft open-source licenses.

### Key Takeaways for Commercial & Proprietary Usage:
- **Commercial Use Allowed:** 100% of the libraries used permit commercial deployment, monetization, and proprietary distribution.
- **No Viral Copyleft (GPL / AGPL):** There are **no** GPL, AGPL, or strongly reciprocal licenses in this repository. You are **not** required to open-source your proprietary code or server implementation.
- **File-Level Copyleft Notice (`axe-core` / MPL-2.0):** `axe-core` is licensed under MPL-2.0. As long as `axe.min.js` is utilized as a library without modifying its internal source code files, your surrounding platform, scoring engine, and custom code remain fully proprietary.
- **Attribution Requirement:** Permissive licenses (MIT, Apache-2.0, BSD, ISC) require retaining copyright and license notices in redistributed source/binary bundles.

---

## 2. Backend Packages (`veridex_ada_server`)

### 2.1 Production Dependencies (.NET 10)

| Package Name | Version | License | Source / Publisher | Purpose in Project |
|---|---|---|---|---|
| **Microsoft.AspNetCore.Authentication.JwtBearer** | `10.*` | **MIT** | Microsoft | JWT Bearer token authentication middleware for API endpoints |
| **Microsoft.AspNetCore.OpenApi** | `10.0.14` | **MIT** | Microsoft | Native OpenAPI / Swagger document generation for REST endpoints |
| **Microsoft.Playwright** | `1.49.0` | **Apache-2.0** | Microsoft | Headless Chromium browser automation driver for running audits |
| **MongoDB.Driver** | `3.14.1` | **Apache-2.0** | MongoDB Inc. | Official MongoDB C# driver for durable audit persistence (`MongoScanRepository`) |

### 2.2 Injected Audit Engine (In-Browser Runtime)

| Dependency Name | Version | License | Source / Publisher | Purpose in Project |
|---|---|---|---|---|
| **axe-core** | `4.10.2` | **MPL-2.0** | Deque Systems | Rule-based accessibility test engine evaluated inside target page DOM |

### 2.3 Backend Test Suite Dependencies (`VeridexAda.Tests`)

| Package Name | Version | License | Source / Publisher | Purpose in Project |
|---|---|---|---|---|
| **FluentAssertions** | `6.12.0` | **Apache-2.0** | Dennis Doomen | Fluent assertion extensions for unit/integration tests |
| **xunit** | `2.9.3` | **Apache-2.0** | .NET Foundation / xUnit Team | Core xUnit testing framework |
| **xunit.runner.visualstudio** | `3.1.5` | **Apache-2.0** | .NET Foundation / xUnit Team | Test runner integration for dotnet CLI and Visual Studio |
| **coverlet.collector** | `6.0.4` | **MIT** | Toni Solarin-Sodara | Code coverage collector for xUnit tests |
| **Microsoft.AspNetCore.Mvc.Testing** | `10.0.14` | **MIT** | Microsoft | In-memory `WebApplicationFactory` for controller integration testing |
| **Microsoft.NET.Test.Sdk** | `17.14.1` | **MIT / MS-EULA** | Microsoft | MSBuild test execution targets |

---

## 3. Frontend Packages (`veridex_ada_client`)

### 3.1 Direct Production Dependencies

| Package Name | Version | License | Publisher / Maintainer | Purpose in Project |
|---|---|---|---|---|
| **vue** | `^3.5.0` | **MIT** | Evan You / Vue Core Team | Core reactive UI framework for Dashboard SPA and Widget UI |
| **vue-router** | `^4.4.0` | **MIT** | Eduardo San Martin Morote / Vue Team | Client-side routing for the dashboard SPA |
| **Google Fonts (`Cormorant Garamond`, `Plus Jakarta Sans`, `IBM Plex Mono`)** | Webfont | **OFL-1.1** | Google Fonts / Type Foundries | Editorial serif, clean sans-serif UI, and tabular monospace typography |

### 3.2 Development & Build Tooling Dependencies

| Package Name | Version | License | Publisher / Maintainer | Purpose in Project |
|---|---|---|---|---|
| **vite** | `^5.4.0` | **MIT** | VoidZero / Evan You | High-performance bundler and dev server for SPA & Widget |
| **@vitejs/plugin-vue** | `^5.0.0` | **MIT** | Vite Team | Vue 3 Single File Component (SFC) compiler plugin for Vite |
| **typescript** | `^5.3.0` | **Apache-2.0** | Microsoft | Static typing and compilation for dashboard and widget |
| **vue-tsc** | `^2.0.0` | **MIT** | Johnson Chu | Vue TypeScript type-checking CLI |
| **@types/node** | `^20.0.0` | **MIT** | DefinitelyTyped | TypeScript definitions for Node.js APIs |
| **@vue/test-utils** | `^2.4.0` | **MIT** | Vue.js Team | Official unit test utilities for Vue components |
| **vitest** | `^2.0.0` | **MIT** | Vitest Team | Unit and component testing runner |
| **happy-dom** | `^14.0.0` | **MIT** | Capnode Systems | Lightweight DOM implementation for fast headless testing |

### 3.3 Transitive Dependencies Breakdown (Installed via `npm`)

A scan of all 106 packages in `veridex_ada_client/node_modules` shows the following distribution:

| License Type | Package Count | Example Packages |
|---|:---:|---|
| **MIT** | 82 | `@babel/*`, `@esbuild/*`, `rollup`, `postcss`, `nanoid`, `picomatch`, `config-chain` |
| **ISC** | 7 | `picocolors`, `abbrev`, `nopt`, `ini`, `proto-list` |
| **BlueOak-1.0.0** | 5 | `glob`, `minimatch`, `lru-cache`, `minipass`, `path-scurry` |
| **BSD-2-Clause** | 2 | `entities`, `webidl-conversions` |
| **BSD-3-Clause** | 1 | `source-map-js` |
| **Apache-2.0** | 2 | `typescript`, `expect-type` |

---

## 4. License Permissions, Conditions & Allowed Usages Matrix

| License Type | Commercial Use | Modification | Distribution | Private Use | Patent Grant | Primary Conditions / Obligations |
|---|:---:|:---:|:---:|:---:|:---:|---|
| **MIT** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ℹ️ Implicit | Include original copyright notice and disclaimer in copies/substantial portions. |
| **Apache 2.0** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Explicit | Include copyright notice, copy of license, state changes made, and preserve `NOTICE` file if present. |
| **ISC** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ℹ️ Implicit | Include original copyright notice and permission disclaimer. Functionally equivalent to 2-Clause BSD. |
| **BSD-2-Clause** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ℹ️ Implicit | Retain copyright notice and disclaimer in source and binary formats. |
| **BSD-3-Clause** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ℹ️ Implicit | Same as BSD-2-Clause + cannot use author/contributor names for endorsement without written permission. |
| **BlueOak-1.0.0** | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Explicit | Modernized, clear permissive license. Requires preserving the copyright notice and license text. |
| **MPL 2.0** (`axe-core`) | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Yes | ✅ Explicit | **Weak/File-Level Copyleft:** If you modify `axe-core` source files, those specific files must be published under MPL 2.0. Integrating `axe-core` into a larger proprietary software application **does not** infect your application. |

---

## 5. Detailed Usage Guidelines by License

### 5.1 MIT License
- **Applies to:** `Vue`, `Vite`, `Vue Router`, `Vitest`, `Microsoft.AspNetCore.OpenApi`, `happy-dom`, and the majority of npm packages.
- **Allowed Uses:**
  - Commercial use in SaaS, on-premise, or enterprise software.
  - Sublicensing and charging fees for software containing these libraries.
  - Modifying the code without needing to contribute modifications back.
- **Obligations:**
  - Maintain the original copyright notice in your distributed binaries or JavaScript bundles (standard bundlers like Vite automatically preserve these in source comments or license files).

### 5.2 Apache License 2.0
- **Applies to:** `Microsoft.Playwright`, `MongoDB.Driver`, `TypeScript`, `xunit`, `FluentAssertions`.
- **Allowed Uses:**
  - Full commercial and proprietary distribution.
  - Includes an explicit patent grant protecting users from patent infringement claims by contributors.
- **Obligations:**
  - Must include the Apache 2.0 license text in distributions.
  - If you modify any Apache 2.0 source files directly, you must include prominent notices stating that you changed the files.

### 5.3 Mozilla Public License 2.0 (MPL 2.0)
- **Applies to:** `axe-core` (4.10.2).
- **Allowed Uses:**
  - Commercial usage in software platforms, automated audit pipelines, and consulting tools.
  - Running audits on customer websites and monetizing audit reports.
- **Obligations & Boundaries:**
  - **File-Level Boundary:** The copyleft requirement only applies to files covered by MPL 2.0 itself.
  - **No Infection of Surrounding Code:** Because Veridex ADA injects `axe.min.js` directly and reads the JSON output via Playwright's `page.evaluate()`, your C# backend, scoring formula, storage repository, and Vue dashboard remain completely independent and closed-source proprietary works.
  - **Modification Rule:** If you ever edit the code inside `axe-core` itself, those modifications must be made available under MPL 2.0. If you leave `axe-core` unmodified (standard usage), no source release is necessary.

### 5.4 ISC, BSD (2 & 3 Clause), and BlueOak 1.0.0
- **Applies to:** Transitive utilities (`picocolors`, `glob`, `minimatch`, `lru-cache`, `entities`).
- **Allowed Uses:**
  - Fully compatible with commercial closed-source software and SaaS deployments.
  - Zero restrictions on monetization or architectural reuse.

---

## 6. Compliance Checklist for Production & Commercial Release

When distributing Veridex ADA as a commercial product, SaaS, or customer-hosted solution:

1. **Keep Bundle Licenses Intact:** Ensure build steps (Vite / Rollup) do not strip standard license banners from third-party vendor chunks.
2. **Include this `licenses.md`:** Ship this document in root releases or reference it in your application's "About" or "Legal Notices" page.
3. **Widget Distribution (`veridex-ada.js`):** Customers embedding the widget snippet on their websites can do so without licensing concerns, as the widget runtime bundle contains only MIT-licensed Vue runtime code.
4. **Embedded Asset Notice:** `axe-core` (`axe.min.js`) is vendored directly as an embedded assembly resource within `VeridexAda.Api.dll` under its original MPL-2.0 license, ensuring 100% offline air-gapped readiness while keeping the host server proprietary.
