<#
.SYNOPSIS
    Smoke test API P1 (Auth + Quản lý tài khoản) trên PostgreSQL thật.

.DESCRIPTION
    Script tự:
      1. Khởi động API ở cổng 5080 (nếu chưa chạy)
      2. Chạy ~20 test case (happy path + các case lỗi 401/403/404/409/422/423)
      3. Dọn dữ liệu test khỏi database
      4. Tắt API

    Yêu cầu: Docker đang chạy (container ojt_pg) + đã nạp schema.sql + seed.sql.

.PARAMETER BaseUrl
    Địa chỉ API. Mặc định http://localhost:5080

.PARAMETER SkipStartApi
    Không tự khởi động API (dùng khi bạn đã chạy `dotnet run` sẵn ở terminal khác).

.PARAMETER SkipCleanup
    Giữ lại dữ liệu test trong DB để xem bằng pgAdmin.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\smoke-test.ps1

.EXAMPLE
    # API đã chạy sẵn ở terminal khác
    powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\smoke-test.ps1 -SkipStartApi
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = 'http://localhost:5080',
    [switch]$SkipStartApi,
    [switch]$SkipCleanup
)

$ErrorActionPreference = 'Stop'
$script:Pass = 0
$script:Fail = 0
$script:Failures = @()
$script:ApiProcess = $null

$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$ApiProject = Join-Path $RepoRoot 'backend\src\Ojt.Api'

# Dữ liệu test — dùng email riêng để không đụng 5 tài khoản seed
$EmailGvTest = 'gvtest@gv.ute.udn.vn'
$EmailLockTest = 'svlock@sv.ute.udn.vn'
$EmailGhost = 'ghost-' + (Get-Random -Maximum 99999) + '@sv.ute.udn.vn'
$MkGvTest = 'Ojt@2026'
$MkGvMoi = 'GvTest@2026'

# ---------------------------------------------------------------------------
# Helper
# ---------------------------------------------------------------------------
function Write-Section([string]$Title) {
    Write-Host ''
    Write-Host "=== $Title ===" -ForegroundColor Cyan
}

function Test-Case {
    param(
        [string]$Name,
        $Expected,
        $Actual
    )

    $ok = ($Expected -eq $Actual)
    if ($ok) {
        $script:Pass++
        Write-Host ("  [PASS] {0}  (={1})" -f $Name, $Actual) -ForegroundColor Green
    }
    else {
        $script:Fail++
        $msg = "mong đợi $Expected, nhận $Actual"
        $script:Failures += "$Name : $msg"
        Write-Host ("  [FAIL] {0}  ({1})" -f $Name, $msg) -ForegroundColor Red
    }
}

function Test-Truthy {
    param([string]$Name, $Actual)

    $ok = [bool]$Actual
    if ($ok) {
        $script:Pass++
        Write-Host ("  [PASS] {0}" -f $Name) -ForegroundColor Green
    }
    else {
        $script:Fail++
        $script:Failures += "$Name : giá trị rỗng/false"
        Write-Host ("  [FAIL] {0}" -f $Name) -ForegroundColor Red
    }
}

function Invoke-Api {
    param(
        [string]$Method,
        [string]$Path,
        $Body,
        [string]$Token
    )

    $headers = @{}
    if ($Token) { $headers['Authorization'] = "Bearer $Token" }

    $request = @{
        Method      = $Method
        Uri         = "$BaseUrl$Path"
        Headers     = $headers
        UseBasicParsing = $true
        TimeoutSec  = 30
    }

    if ($null -ne $Body) {
        $request['ContentType'] = 'application/json; charset=utf-8'
        $request['Body'] = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 10))
    }

    try {
        $r = Invoke-WebRequest @request
        return [pscustomobject]@{
            Status  = [int]$r.StatusCode
            Content = ($r.Content | ConvertFrom-Json)
            Raw     = $r.Content
        }
    }
    catch {
        $response = $_.Exception.Response
        $status = 0
        $raw = $null

        if ($response) {
            $status = [int]$response.StatusCode
            $stream = $response.GetResponseStream()
            if ($stream) {
                $raw = (New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::UTF8)).ReadToEnd()
            }
        }

        $parsed = $null
        if ($raw) {
            try { $parsed = $raw | ConvertFrom-Json } catch { $parsed = $null }
        }

        return [pscustomobject]@{ Status = $status; Content = $parsed; Raw = $raw }
    }
}

function Wait-ApiReady {
    param([int]$TimeoutSeconds = 90)

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $h = Invoke-WebRequest -Uri "$BaseUrl/health" -UseBasicParsing -TimeoutSec 3
            if ($h.StatusCode -eq 200) { return $true }
        }
        catch {
            Start-Sleep -Milliseconds 800
        }
    }
    return $false
}

function Invoke-SqlFile([string]$Sql) {
    $Sql | docker exec -i ojt_pg psql -U postgres -d ojt -v ON_ERROR_STOP=1 -q 2>&1 | Out-Null
}

# Dọn sạch dữ liệu test (chạy cả trước và sau khi test để lần chạy trước bị lỗi giữa chừng không làm hỏng lần sau)
$CleanupSql = @"
BEGIN;
CREATE TEMP TABLE _test_users ON COMMIT DROP AS
SELECT ma_nguoi_dung FROM nguoi_dung
WHERE email LIKE 'svimp%' OR email LIKE 'gvtest%' OR email LIKE 'svlock%' OR email LIKE 'da-xoa-%';

DELETE FROM nhat_ky_he_thong
WHERE ma_ban_ghi IN (SELECT ma_nguoi_dung FROM _test_users)
   OR ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);

DELETE FROM lan_import WHERE ten_file = 'api-import';

DELETE FROM sinh_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM giang_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM nhan_vien_dn WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM nguoi_dung WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
COMMIT;
"@

# ---------------------------------------------------------------------------
# 0. Kiểm tra hạ tầng
# ---------------------------------------------------------------------------
Write-Section '0. Kiểm tra hạ tầng'

$container = docker ps --filter "name=ojt_pg" --filter "status=running" --format "{{.Names}}" 2>$null
if ($container -notmatch 'ojt_pg') {
    Write-Host '  [LOI] Container ojt_pg chua chay. Bat Docker Desktop roi chay: docker compose up -d' -ForegroundColor Red
    exit 1
}
Write-Host '  [OK] PostgreSQL ojt_pg dang chay' -ForegroundColor Green

if (-not $SkipCleanup) {
    Invoke-SqlFile $CleanupSql
    Write-Host '  [OK] Da don du lieu test cu (neu co)' -ForegroundColor Green
}

if (-not $SkipStartApi) {
    $existing = Get-NetTCPConnection -LocalPort 5080 -State Listen -ErrorAction SilentlyContinue
    if ($existing) {
        Write-Host '  [LOI] Cong 5080 dang bi chiem. Tat API cu hoac chay voi -SkipStartApi' -ForegroundColor Red
        exit 1
    }

    Write-Host '  Dang khoi dong API...' -ForegroundColor Yellow
    $logFile = Join-Path $env:TEMP 'ojt-smoke-api.log'
    $script:ApiProcess = Start-Process -FilePath 'dotnet' `
        -ArgumentList @('run', '--project', $ApiProject, '--urls', $BaseUrl) `
        -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput $logFile -RedirectStandardError "$logFile.err"

    if (-not (Wait-ApiReady)) {
        Write-Host "  [LOI] API khong khoi dong duoc. Xem log: $logFile" -ForegroundColor Red
        exit 1
    }
    Write-Host '  [OK] API san sang' -ForegroundColor Green
}
else {
    if (-not (Wait-ApiReady -TimeoutSeconds 10)) {
        Write-Host "  [LOI] Khong ket noi duoc $BaseUrl. Chay API truoc hoac bo -SkipStartApi" -ForegroundColor Red
        exit 1
    }
    Write-Host '  [OK] API dang chay san' -ForegroundColor Green
}

try {
    # -----------------------------------------------------------------------
    # 1. Đăng nhập
    # -----------------------------------------------------------------------
    Write-Section '1. Dang nhap (P1.1)'

    $admin = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'admin@ute.udn.vn'; matKhau = 'Admin@2026' }
    Test-Case -Name 'Dang nhap admin' -Expected 200 -Actual $admin.Status
    Test-Case -Name 'Admin khong phai doi mat khau' -Expected $false -Actual $admin.Content.data.phaiDoiMatKhau
    $adminToken = $admin.Content.data.accessToken

    $sv = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'sv001@sv.ute.udn.vn'; matKhau = 'SinhVien@2026' }
    Test-Case -Name 'Dang nhap sinh vien' -Expected 200 -Actual $sv.Status
    Test-Case -Name 'SV phai doi mat khau lan dau' -Expected $true -Actual $sv.Content.data.phaiDoiMatKhau
    $svToken = $sv.Content.data.accessToken

    $sai = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'admin@ute.udn.vn'; matKhau = 'sai-mat-khau' }
    Test-Case -Name 'Sai mat khau' -Expected 401 -Actual $sai.Status

    $khongTonTai = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'khongton@sv.ute.udn.vn'; matKhau = 'abc12345' }
    Test-Case -Name 'Email khong ton tai (khong lo thong tin)' -Expected 401 -Actual $khongTonTai.Status

    $thieuField = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'khong-phai-email'; matKhau = 'x' }
    Test-Case -Name 'Validation email/mat khau' -Expected 422 -Actual $thieuField.Status

    # -----------------------------------------------------------------------
    # 2. JWT / phân quyền / envelope
    # -----------------------------------------------------------------------
    Write-Section '2. JWT, phan quyen, response envelope (P1.1)'

    $me = Invoke-Api -Method GET -Path '/api/v1/auth/me' -Token $adminToken
    Test-Case -Name 'GET /auth/me' -Expected 200 -Actual $me.Status
    Test-Case -Name 'Response co envelope success' -Expected $true -Actual $me.Content.success
    Test-Truthy -Name 'Response co traceId' -Actual $me.Content.traceId

    $khongToken = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung'
    Test-Case -Name 'Khong token -> 401' -Expected 401 -Actual $khongToken.Status

    $tokenRac = Invoke-Api -Method GET -Path '/api/v1/auth/me' -Token 'token-khong-hop-le'
    Test-Case -Name 'Token rac -> 401' -Expected 401 -Actual $tokenRac.Status

    $svGoiQuanLy = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung' -Token $svToken
    Test-Case -Name 'SV goi API quan ly -> 403' -Expected 403 -Actual $svGoiQuanLy.Status

    # -----------------------------------------------------------------------
    # 3. Middleware bắt buộc đổi mật khẩu
    # -----------------------------------------------------------------------
    Write-Section '3. Bat buoc doi mat khau (P1.2, P1.3)'

    $taoGv = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen    = 'Giang Vien Test'
        email    = $EmailGvTest
        vaiTro   = 'GiangVien'
        hoSo     = @{ maSoGiangVien = 'GVTEST01'; hocVi = 'Thac si'; boMon = 'CNPM'; soSinhVienToiDa = 5 }
    }
    Test-Case -Name 'Tao tai khoan giang vien' -Expected 201 -Actual $taoGv.Status
    $gvId = $taoGv.Content.data.maNguoiDung
    Test-Case -Name 'Mat khau ban dau tra ve 1 lan' -Expected $MkGvTest -Actual $taoGv.Content.data.matKhauBanDau

    $gvLogin = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvTest; matKhau = $MkGvTest }
    Test-Case -Name 'GV dang nhap bang mat khau mac dinh' -Expected 200 -Actual $gvLogin.Status
    $gvToken = $gvLogin.Content.data.accessToken

    $biChan = Invoke-Api -Method GET -Path '/api/v1/auth/me' -Token $gvToken
    Test-Case -Name 'Chua doi mat khau: /me van duoc phep' -Expected 200 -Actual $biChan.Status

    $biChan2 = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung' -Token $gvToken
    Test-Case -Name 'Chua doi mat khau: API khac bi chan' -Expected 403 -Actual $biChan2.Status

    $doiMkSaiCu = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvToken -Body @{
        matKhauCu = 'sai-mat-khau'; matKhauMoi = $MkGvMoi
    }
    Test-Case -Name 'Doi mat khau sai mat khau cu -> 401' -Expected 401 -Actual $doiMkSaiCu.Status

    $doiMkTrung = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvToken -Body @{
        matKhauCu = $MkGvTest; matKhauMoi = $MkGvTest
    }
    Test-Case -Name 'Mat khau moi trung cu -> 422' -Expected 422 -Actual $doiMkTrung.Status

    $doiMkYeu = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvToken -Body @{
        matKhauCu = $MkGvTest; matKhauMoi = 'abc'
    }
    Test-Case -Name 'Mat khau moi qua yeu -> 422' -Expected 422 -Actual $doiMkYeu.Status

    $doiMk = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvToken -Body @{
        matKhauCu = $MkGvTest; matKhauMoi = $MkGvMoi
    }
    Test-Case -Name 'Doi mat khau thanh cong' -Expected 200 -Actual $doiMk.Status

    $gvLogin2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvTest; matKhau = $MkGvMoi }
    Test-Case -Name 'Dang nhap lai bang mat khau moi' -Expected 200 -Actual $gvLogin2.Status
    Test-Case -Name 'Da bo co phai doi mat khau' -Expected $false -Actual $gvLogin2.Content.data.phaiDoiMatKhau
    $gvToken2 = $gvLogin2.Content.data.accessToken

    $sauKhiDoi = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung' -Token $gvToken2
    Test-Case -Name 'GV da doi MK goi API quan ly -> 403 (sai vai tro)' -Expected 403 -Actual $sauKhiDoi.Status

    # -----------------------------------------------------------------------
    # 4. Refresh token
    # -----------------------------------------------------------------------
    Write-Section '4. Refresh token (P1.1)'

    $refresh = Invoke-Api -Method POST -Path '/api/v1/auth/refresh' -Body @{ refreshToken = $gvLogin2.Content.data.refreshToken }
    Test-Case -Name 'Refresh token hop le' -Expected 200 -Actual $refresh.Status
    Test-Truthy -Name 'Refresh tra access token moi' -Actual $refresh.Content.data.accessToken

    $refreshRac = Invoke-Api -Method POST -Path '/api/v1/auth/refresh' -Body @{ refreshToken = 'token-rac' }
    Test-Case -Name 'Refresh token rac -> 401' -Expected 401 -Actual $refreshRac.Status

    $refreshBangAccess = Invoke-Api -Method POST -Path '/api/v1/auth/refresh' -Body @{ refreshToken = $refresh.Content.data.accessToken }
    Test-Case -Name 'Dung access token lam refresh -> 401' -Expected 401 -Actual $refreshBangAccess.Status

    # -----------------------------------------------------------------------
    # 5. Quản lý tài khoản
    # -----------------------------------------------------------------------
    Write-Section '5. Quan ly tai khoan (P1.4, P1.5)'

    $danhSach = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung?page=1&pageSize=10' -Token $adminToken
    Test-Case -Name 'Danh sach nguoi dung' -Expected 200 -Actual $danhSach.Status
    Test-Truthy -Name 'Danh sach co du lieu' -Actual ($danhSach.Content.data.totalItems -gt 0)

    $locGv = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung?vaiTro=GiangVien&page=1&pageSize=50' -Token $adminToken
    Test-Case -Name 'Loc theo vai tro' -Expected 200 -Actual $locGv.Status
    $saiVaiTro = @($locGv.Content.data.items | Where-Object { $_.vaiTro -ne 'GiangVien' })
    Test-Case -Name 'Loc tra ve dung vai tro' -Expected 0 -Actual $saiVaiTro.Count

    $timKiem = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung?tuKhoa=sv001' -Token $adminToken
    Test-Truthy -Name 'Tim kiem theo tu khoa' -Actual ($timKiem.Content.data.totalItems -ge 1)

    $chiTiet = Invoke-Api -Method GET -Path "/api/v1/nguoi-dung/$gvId" -Token $adminToken
    Test-Case -Name 'Chi tiet nguoi dung' -Expected 200 -Actual $chiTiet.Status
    Test-Case -Name 'Ho so ke thua co ma so GV' -Expected 'GVTEST01' -Actual $chiTiet.Content.data.hoSo.maSoGiangVien

    $sua = Invoke-Api -Method PUT -Path "/api/v1/nguoi-dung/$gvId" -Token $adminToken -Body @{
        hoTen = 'Giang Vien Test (da sua)'; soDienThoai = '0905123456'
        hoSo  = @{ hocVi = 'Tien si' }
    }
    Test-Case -Name 'Cap nhat nguoi dung' -Expected 200 -Actual $sua.Status
    Test-Case -Name 'Ho so duoc cap nhat' -Expected 'Tien si' -Actual $sua.Content.data.hoSo.hocVi

    $trungEmail = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'Trung Email'; email = $EmailGvTest; vaiTro = 'GiangVien'
        hoSo  = @{ maSoGiangVien = 'GVTEST02' }
    }
    Test-Case -Name 'Tao trung email -> 409' -Expected 409 -Actual $trungEmail.Status

    $thieuHoSo = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'SV Thieu Ho So'; email = 'svthieuhoso@sv.ute.udn.vn'; vaiTro = 'SinhVien'
    }
    Test-Case -Name 'Tao SV thieu ho so -> 422' -Expected 422 -Actual $thieuHoSo.Status

    $saiDomain = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'SV Gmail'; email = 'svgmail@gmail.com'; vaiTro = 'SinhVien'
        hoSo  = @{ maSoSinhVien = '2199999' }
    }
    Test-Case -Name 'Email SV sai domain -> 422' -Expected 422 -Actual $saiDomain.Status

    $saiVaiTroTao = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'Vai Tro La'; email = 'vaitrola@ute.udn.vn'; vaiTro = 'KhôngTồnTại'
    }
    Test-Case -Name 'Vai tro khong hop le -> 422' -Expected 422 -Actual $saiVaiTroTao.Status

    $khongTonTai = Invoke-Api -Method GET -Path '/api/v1/nguoi-dung/00000000-0000-0000-0000-000000000000' -Token $adminToken
    Test-Case -Name 'Chi tiet khong ton tai -> 404' -Expected 404 -Actual $khongTonTai.Status

    # -----------------------------------------------------------------------
    # 6. Khóa / mở khóa
    # -----------------------------------------------------------------------
    Write-Section '6. Khoa / mo khoa tai khoan (P1.4)'

    $khoa = Invoke-Api -Method PATCH -Path "/api/v1/nguoi-dung/$gvId/khoa" -Token $adminToken -Body @{ lyDo = 'Kiem thu khoa tai khoan' }
    Test-Case -Name 'Khoa tai khoan' -Expected 200 -Actual $khoa.Status

    $loginKhiKhoa = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvTest; matKhau = $MkGvMoi }
    Test-Case -Name 'Dang nhap khi bi khoa -> 403' -Expected 403 -Actual $loginKhiKhoa.Status

    $khoaLan2 = Invoke-Api -Method PATCH -Path "/api/v1/nguoi-dung/$gvId/khoa" -Token $adminToken -Body @{ lyDo = 'Khoa lan 2' }
    Test-Case -Name 'Khoa 2 lan -> 409' -Expected 409 -Actual $khoaLan2.Status

    $khoaThieuLyDo = Invoke-Api -Method PATCH -Path "/api/v1/nguoi-dung/$gvId/khoa" -Token $adminToken -Body @{ lyDo = '' }
    Test-Case -Name 'Khoa thieu ly do -> 422' -Expected 422 -Actual $khoaThieuLyDo.Status

    $moKhoa = Invoke-Api -Method PATCH -Path "/api/v1/nguoi-dung/$gvId/mo-khoa" -Token $adminToken
    Test-Case -Name 'Mo khoa tai khoan' -Expected 200 -Actual $moKhoa.Status

    $loginSauMo = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvTest; matKhau = $MkGvMoi }
    Test-Case -Name 'Dang nhap sau khi mo khoa' -Expected 200 -Actual $loginSauMo.Status

    $tuKhoa = Invoke-Api -Method PATCH -Path "/api/v1/nguoi-dung/$($admin.Content.data.maNguoiDung)/khoa" -Token $adminToken -Body @{ lyDo = 'Tu khoa chinh minh' }
    Test-Case -Name 'Tu khoa tai khoan minh -> 422' -Expected 422 -Actual $tuKhoa.Status

    # -----------------------------------------------------------------------
    # 7. Sai mật khẩu quá số lần
    # -----------------------------------------------------------------------
    Write-Section '7. Sai mat khau qua so lan (P1.8)'

    $taoSvLock = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'SV Test Khoa'; email = $EmailLockTest; vaiTro = 'SinhVien'
        hoSo  = @{ maSoSinhVien = 'SVLOCK01' }
    }
    Test-Case -Name 'Tao SV de test khoa' -Expected 201 -Actual $taoSvLock.Status

    $codes = @()
    for ($i = 1; $i -le 5; $i++) {
        $r = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailLockTest; matKhau = 'sai-mat-khau' }
        $codes += $r.Status
    }
    Test-Case -Name 'Sai lan 1-4 -> 401' -Expected '401,401,401,401' -Actual ($codes[0..3] -join ',')
    Test-Case -Name 'Sai lan 5 -> 423 (khoa 15 phut)' -Expected 423 -Actual $codes[4]

    $saiLan6 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailLockTest; matKhau = 'sai-mat-khau' }
    Test-Case -Name 'Sai lan 6 van bi khoa -> 423' -Expected 423 -Actual $saiLan6.Status

    $dungMatKhauVanKhoa = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailLockTest; matKhau = 'Ojt@2026' }
    Test-Case -Name 'Dung mat khau nhung dang bi khoa tam -> 423' -Expected 423 -Actual $dungMatKhauVanKhoa.Status

    $ghostSai = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGhost; matKhau = 'sai-mat-khau' }
    Test-Case -Name 'Email la sai mat khau -> 401' -Expected 401 -Actual $ghostSai.Status

    # -----------------------------------------------------------------------
    # 8. Xóa mềm + import
    # -----------------------------------------------------------------------
    Write-Section '8. Xoa mem va import hang loat (P1.6)'

    $xoa = Invoke-Api -Method DELETE -Path "/api/v1/nguoi-dung/$gvId" -Token $adminToken
    Test-Case -Name 'Xoa mem tai khoan' -Expected 200 -Actual $xoa.Status

    $sauXoa = Invoke-Api -Method GET -Path "/api/v1/nguoi-dung/$gvId" -Token $adminToken
    Test-Case -Name 'Chi tiet sau khi xoa -> 404' -Expected 404 -Actual $sauXoa.Status

    $loginSauXoa = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvTest; matKhau = $MkGvMoi }
    Test-Case -Name 'Dang nhap tai khoan da xoa -> 401' -Expected 401 -Actual $loginSauXoa.Status

    $import = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung/import' -Token $adminToken -Body @{
        danhSach = @(
            @{ hoTen = 'SV Import 1'; email = 'svimp1@sv.ute.udn.vn'; vaiTro = 'SinhVien'; hoSo = @{ maSoSinhVien = 'IMP0001' } },
            @{ hoTen = 'SV Import 2'; email = 'svimp2@sv.ute.udn.vn'; vaiTro = 'SinhVien'; hoSo = @{ maSoSinhVien = 'IMP0002' } },
            @{ hoTen = 'SV Trung Email'; email = 'sv001@sv.ute.udn.vn'; vaiTro = 'SinhVien'; hoSo = @{ maSoSinhVien = 'IMP0003' } }
        )
    }
    Test-Case -Name 'Import hang loat' -Expected 200 -Actual $import.Status
    Test-Case -Name 'Import: tong so dong' -Expected 3 -Actual $import.Content.data.tongSoDong
    Test-Case -Name 'Import: thanh cong' -Expected 2 -Actual $import.Content.data.thanhCong
    Test-Case -Name 'Import: that bai' -Expected 1 -Actual $import.Content.data.thatBai
    Test-Truthy -Name 'Import: co ma lan import' -Actual $import.Content.data.maLanImport

    $importRong = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung/import' -Token $adminToken -Body @{ danhSach = @() }
    Test-Case -Name 'Import danh sach rong -> 422' -Expected 422 -Actual $importRong.Status
}
finally {
    # -----------------------------------------------------------------------
    # 9. Dọn dẹp
    # -----------------------------------------------------------------------
    if (-not $SkipCleanup) {
        Write-Section '9. Don du lieu test'

        try {
            Invoke-SqlFile $CleanupSql
            Write-Host '  [OK] Da don du lieu test' -ForegroundColor Green
        }
        catch {
            Write-Host "  [CANH BAO] Khong don duoc du lieu test: $($_.Exception.Message)" -ForegroundColor Yellow
        }
    }
    else {
        Write-Host ''
        Write-Host '  [BO QUA] Giu lai du lieu test trong DB (-SkipCleanup)' -ForegroundColor Yellow
    }

    if ($script:ApiProcess) {
        Write-Host '  Dang tat API...' -ForegroundColor Yellow
        & taskkill /PID $script:ApiProcess.Id /T /F 2>&1 | Out-Null
        $script:ApiProcess = $null
        Start-Sleep -Seconds 1
        Write-Host '  [OK] Da tat API' -ForegroundColor Green
    }

    # -----------------------------------------------------------------------
    # Tổng kết
    # -----------------------------------------------------------------------
    Write-Host ''
    Write-Host ('=' * 60) -ForegroundColor Cyan
    $total = $script:Pass + $script:Fail
    if ($script:Fail -eq 0) {
        Write-Host ("KET QUA: {0}/{1} PASS" -f $script:Pass, $total) -ForegroundColor Green
        Write-Host 'Tat ca test case deu dat.' -ForegroundColor Green
    }
    else {
        Write-Host ("KET QUA: {0}/{1} PASS, {2} FAIL" -f $script:Pass, $total, $script:Fail) -ForegroundColor Red
        Write-Host ''
        Write-Host 'Cac case that bai:' -ForegroundColor Red
        $script:Failures | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    }
    Write-Host ('=' * 60) -ForegroundColor Cyan

    if ($script:Fail -gt 0) { exit 1 }
}
