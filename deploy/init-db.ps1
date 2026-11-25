# ============================================================================
# init-db.ps1 - Nap schema + seed vao PostgreSQL cloud (Neon, Supabase, Render...)
#
# Cach dung:
#   powershell -NoProfile -ExecutionPolicy Bypass -File deploy\init-db.ps1 `
#     -DatabaseUrl "postgresql://user:password@host/db?sslmode=require"
#
# Script dung Docker image postgres:15-alpine de co psql, khong can cai psql
# tren may. Chi chay LAN DAU khi database con trong.
# ============================================================================
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$DatabaseUrl
)

$ErrorActionPreference = 'Stop'
$DatabaseUrl = $DatabaseUrl.Trim().Trim('"').Trim("'")
$root = Split-Path -Parent $PSScriptRoot
$dbDir = Join-Path $root 'database'

if (-not (Test-Path (Join-Path $dbDir 'schema.sql'))) {
    throw "Khong tim thay database/schema.sql (kiem tra lai vi tri script)."
}

Write-Host 'Dang nap schema.sql...' -ForegroundColor Cyan
docker run --rm -v "${dbDir}:/db" -e "DATABASE_URL=$DatabaseUrl" postgres:15-alpine `
    sh -c 'psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f /db/schema.sql'
if ($LASTEXITCODE -ne 0) {
    throw 'Nap schema.sql that bai. Kiem tra DATABASE_URL va quyen cua database.'
}

Write-Host 'Dang nap seed.sql...' -ForegroundColor Cyan
docker run --rm -v "${dbDir}:/db" -e "DATABASE_URL=$DatabaseUrl" postgres:15-alpine `
    sh -c 'psql "$DATABASE_URL" -v ON_ERROR_STOP=1 -f /db/seed.sql'
if ($LASTEXITCODE -ne 0) {
    throw 'Nap seed.sql that bai.'
}

Write-Host ''
Write-Host 'Xong. Database da co 34 bang + du lieu mau.' -ForegroundColor Green
Write-Host 'Tai khoan admin: admin@ute.udn.vn / Admin@2026 - DOI MAT KHAU ngay sau khi deploy!' -ForegroundColor Yellow
