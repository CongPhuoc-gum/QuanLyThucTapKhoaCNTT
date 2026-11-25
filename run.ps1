<#
.SYNOPSIS
    Chay nhanh he thong OJT bang Docker (PostgreSQL + Redis + MailHog + API + Web).

.EXAMPLE
    .\run.ps1
    Build lai image, chay full stack, cho API/Web san sang roi mo trinh duyet.

.EXAMPLE
    .\run.ps1 -NoBuild
    Chay lai nhanh, khong build lai image.

.EXAMPLE
    .\run.ps1 -Status
    Xem trang thai container va dia chi truy cap.

.EXAMPLE
    .\run.ps1 -Demo
    Chay full stack + nap du lieu demo qua API that (can Docker dang chay).

.EXAMPLE
    .\run.ps1 -Stop
    Dung toan bo container (giu nguyen du lieu).

.EXAMPLE
    .\run.ps1 -ResetDb
    Xoa volume database va nap lai schema + seed (MAT TOAN BO DU LIEU).
#>
[CmdletBinding()]
param(
    [switch]$NoBuild,
    [switch]$Demo,
    [switch]$Stop,
    [switch]$ResetDb,
    [switch]$Status,
    [switch]$NoOpen
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

function Test-DockerDaemon {
    docker info *> $null
    return ($LASTEXITCODE -eq 0)
}

function Wait-DockerDaemon {
    if (Test-DockerDaemon) { return $true }

    $dockerDesktop = 'C:\Program Files\Docker\Docker\Docker Desktop.exe'
    if (Test-Path $dockerDesktop) {
        Write-Host 'Docker chua chay - dang mo Docker Desktop...' -ForegroundColor Yellow
        Start-Process $dockerDesktop | Out-Null
        for ($i = 0; $i -lt 60; $i++) {
            Start-Sleep -Seconds 3
            if (Test-DockerDaemon) { return $true }
        }
    }
    return $false
}

function Test-Url([string]$Url, [int]$TimeoutSec = 3) {
    try {
        $res = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec $TimeoutSec
        return ($res.StatusCode -ge 200 -and $res.StatusCode -lt 400)
    }
    catch {
        return $false
    }
}

function Show-Status {
    Write-Host ''
    Write-Host '=== Trang thai container ===' -ForegroundColor Cyan
    docker compose ps

    Write-Host ''
    Write-Host '=== Dia chi truy cap ===' -ForegroundColor Cyan
    $api = if (Test-Url 'http://localhost:5080/health') { 'OK' } else { 'chua san sang' }
    $web = if (Test-Url 'http://localhost:5081') { 'OK' } else { 'chua san sang' }
    Write-Host ("  Web          : http://localhost:5081        [{0}]" -f $web)
    Write-Host ("  API          : http://localhost:5080        [{0}]" -f $api)
    Write-Host '  Swagger      : http://localhost:5080/swagger'
    Write-Host '  Test Console : http://localhost:5080/test'
    Write-Host '  MailHog      : http://localhost:8025'
    Write-Host '  pgAdmin      : http://localhost:5050  (admin@ute.udn.vn / admin)'
    Write-Host '  PostgreSQL   : localhost:5433  (postgres / postgres, db ojt)'
    Write-Host ''
}

if (-not (Wait-DockerDaemon)) {
    throw 'Docker chua chay. Hay mo Docker Desktop roi chay lai script.'
}

if ($Stop) {
    Write-Host 'Dang dung container...' -ForegroundColor Yellow
    docker compose down
    Write-Host 'Da dung. Du lieu trong volume van duoc giu lai.' -ForegroundColor Green
    exit 0
}

if ($Status) {
    Show-Status
    exit 0
}

if ($ResetDb) {
    $answer = Read-Host 'Xoa volume database (mat toan bo du lieu) va nap lai schema + seed? (y/N)'
    if ($answer -notmatch '^(y|yes|co|c)$') {
        Write-Host 'Da bo qua ResetDb.' -ForegroundColor Yellow
        exit 0
    }
    docker compose down -v
}

Write-Host ''
Write-Host '=== 1/3 Khoi dong he thong ===' -ForegroundColor Cyan
$composeArgs = @('up', '-d')
if (-not $NoBuild) { $composeArgs += '--build' }
docker compose @composeArgs
if ($LASTEXITCODE -ne 0) {
    Write-Host 'docker compose tra ve ma loi - van tiep tuc cho API/Web san sang...' -ForegroundColor Yellow
}

Write-Host ''
Write-Host '=== 2/3 Cho API va Web san sang ===' -ForegroundColor Cyan
$deadline = (Get-Date).AddMinutes(5)
$apiReady = $false
$webReady = $false
while ((Get-Date) -lt $deadline) {
    if (-not $apiReady) { $apiReady = Test-Url 'http://localhost:5080/health' }
    if (-not $webReady) { $webReady = Test-Url 'http://localhost:5081' }
    if ($apiReady -and $webReady) { break }
    Start-Sleep -Seconds 2
}

if (-not $apiReady) {
    Write-Host 'API chua san sang. Xem log: docker compose logs --tail 80 api' -ForegroundColor Red
    exit 1
}
if (-not $webReady) {
    Write-Host 'Web chua san sang. Xem log: docker compose logs --tail 80 frontend' -ForegroundColor Red
    exit 1
}

Write-Host 'API va Web da san sang.' -ForegroundColor Green

if ($Demo) {
    Write-Host ''
    Write-Host '=== 3/3 Nap du lieu demo ===' -ForegroundColor Cyan
    Write-Host 'Tam tat bat buoc doi mat khau de script dang nhap duoc...' -ForegroundColor Yellow
    docker exec -i ojt_pg psql -U postgres -d ojt -c "UPDATE nguoi_dung SET phai_doi_mat_khau = false;" | Out-Null
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'backend\scripts\demo-seed.ps1')
}

Show-Status

Write-Host '=== Tai khoan mau ===' -ForegroundColor Cyan
Write-Host '  admin@ute.udn.vn        / Admin@2026      (Admin)'
Write-Host '  giaovu01@ute.udn.vn     / GiaoVu@2026     (Giao vu)'
Write-Host '  gv001@gv.ute.udn.vn     / GiangVien@2026  (Giang vien)'
Write-Host '  sv001@sv.ute.udn.vn     / SinhVien@2026   (Sinh vien)'
Write-Host '  mentor01@gmail.com      / Mentor@2026     (Nhan vien DN - Mentor)'
Write-Host '  hr01@gmail.com          / Ojt@2026        (Nhan vien DN - HR)'
Write-Host '  lanhdaokhoa@ute.udn.vn  / Ojt@2026        (Lanh dao khoa - chi xem)'
Write-Host ''

if (-not $NoOpen) {
    Start-Process 'http://localhost:5081' | Out-Null
}

Write-Host 'Xong. Chuc ban demo vui ve!' -ForegroundColor Green
