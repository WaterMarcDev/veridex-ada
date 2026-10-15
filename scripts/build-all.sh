#!/bin/bash
# Build script for Veridex ADA
# Builds backend, frontend dashboard, and embeddable widget

set -e  # Exit on error

echo "============================================"
echo "Building Veridex ADA"
echo "============================================"

# Colors for output
GREEN='\033[0;32m'
BLUE='\033[0;34m'
RED='\033[0;31m'
NC='\033[0m' # No Color

# Get script directory
SCRIPT_DIR="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
ROOT_DIR="$(dirname "$SCRIPT_DIR")"

echo ""
echo -e "${BLUE}Step 1: Building .NET Backend${NC}"
cd "$ROOT_DIR/veridex_ada_server"
dotnet restore
dotnet build --configuration Release
echo -e "${GREEN}✓ Backend built successfully${NC}"

echo ""
echo -e "${BLUE}Step 2: Running Backend Tests${NC}"
dotnet test --configuration Release --no-build
echo -e "${GREEN}✓ Backend tests completed${NC}"

echo ""
echo -e "${BLUE}Step 3: Installing Frontend Dependencies${NC}"
cd "$ROOT_DIR/veridex_ada_client"
if [ ! -d "node_modules" ]; then
    echo "Installing npm packages..."
    npm install --legacy-peer-deps
else
    echo "node_modules exists, skipping install"
fi

echo ""
echo -e "${BLUE}Step 4: Building Dashboard${NC}"
npm run build
echo -e "${GREEN}✓ Dashboard built to dist/${NC}"

echo ""
echo -e "${BLUE}Step 5: Building Widget${NC}"
npm run build:widget
echo -e "${GREEN}✓ Widget built to dist/widget/${NC}"

echo ""
echo -e "${BLUE}Step 6: Copying Dashboard & Widget Assets to Backend wwwroot${NC}"
mkdir -p "$ROOT_DIR/veridex_ada_server/src/VeridexAda.Api/wwwroot"
cp -r "$ROOT_DIR/veridex_ada_client/dist/"* "$ROOT_DIR/veridex_ada_server/src/VeridexAda.Api/wwwroot/"
echo -e "${GREEN}✓ Dashboard and Widget assets copied to backend wwwroot${NC}"

echo ""
echo -e "${BLUE}Step 7: Checking File Sizes${NC}"
echo "Widget bundle:"
ls -lh "$ROOT_DIR/veridex_ada_server/src/VeridexAda.Api/wwwroot/widget/veridex-ada.js" 2>/dev/null || echo "Widget not found"
echo ""
echo "Dashboard build:"
du -sh "$ROOT_DIR/veridex_ada_client/dist" 2>/dev/null || echo "Dashboard dist not found"

echo ""
echo "============================================"
echo -e "${GREEN}Build Complete!${NC}"
echo "============================================"
echo ""
echo "Next steps:"
echo "1. Install Playwright browsers (if not already installed):"
echo "   pwsh veridex_ada_server/src/VeridexAda.Api/bin/Release/net11.0/playwright.ps1 install chromium"
echo ""
echo "2. Run the backend:"
echo "   cd veridex_ada_server/src/VeridexAda.Api"
echo "   dotnet run --configuration Release"
echo ""
echo "3. Open http://localhost:5000 in your browser"
echo ""
