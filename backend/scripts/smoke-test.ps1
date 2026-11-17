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
$script:LastRaw = $null
$script:ApiProcess = $null

$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$ApiProject = Join-Path $RepoRoot 'backend\src\Ojt.Api'

# Dữ liệu test — dùng email riêng để không đụng 5 tài khoản seed
$EmailGvTest = 'gvtest@gv.ute.udn.vn'
$EmailLockTest = 'svlock@sv.ute.udn.vn'
$EmailGhost = 'ghost-' + (Get-Random -Maximum 99999) + '@sv.ute.udn.vn'
$MkGvTest = 'Ojt@2026'
$MkGvMoi = 'GvTest@2026'

# Dữ liệu test P2 (đợt + tài khoản DN/SV riêng, dọn sau khi chạy)
$EmailDnTest = 'dnp2@gmail.com'
$MkDnTest = 'Ojt@2026'
$MkDnMoi = 'Mentor@2026'
$EmailSvP2 = 'svp2@sv.ute.udn.vn'
$MkSvP2 = 'Ojt@2026'
$MkSvP2Moi = 'SinhVienP2@2026'
$MaDoanhNghiepSeed = 'eeeeeeee-0000-0000-0000-000000000001'
$MaDotSeed = 'ffffffff-0000-0000-0000-000000000001'
$MaKyNangSeed = '90000000-0000-0000-0000-000000000001'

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

        if ($script:LastRaw) {
            $goiY = ($script:LastRaw -replace '\s+', ' ')
            if ($goiY.Length -gt 400) { $goiY = $goiY.Substring(0, 400) + '...' }
            Write-Host ("         body: {0}" -f $goiY) -ForegroundColor DarkYellow
        }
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
        $script:LastRaw = $r.Content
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

        $script:LastRaw = $raw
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
WHERE email LIKE 'svimp%' OR email LIKE 'gvtest%' OR email LIKE 'svlock%'
   OR email LIKE 'dnp2%' OR email LIKE 'svp2%' OR email LIKE 'da-xoa-%';

CREATE TEMP TABLE _test_dots ON COMMIT DROP AS
SELECT ma_dot FROM dot_ojt WHERE hoc_ky = 'HK9' AND nam_hoc = '2099-2100';

CREATE TEMP TABLE _test_bais ON COMMIT DROP AS
SELECT ma_bai FROM bai_tuyen_dung WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);

DELETE FROM nhat_ky_he_thong
WHERE ma_ban_ghi IN (SELECT ma_nguoi_dung::text FROM _test_users)
   OR ma_ban_ghi IN (SELECT ma_dot::text FROM _test_dots)
   OR ma_ban_ghi IN (SELECT ma_bai::text FROM _test_bais)
   OR ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);

DELETE FROM lan_import WHERE ten_file = 'api-import';

DELETE FROM ho_so_ung_tuyen WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM yeu_cau_ky_nang WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM yeu_cau_ngoai_ngu WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM bai_tuyen_dung WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM dot_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);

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

    # -----------------------------------------------------------------------
    # 9. P2 — đợt thực tập, bài tuyển dụng, ứng tuyển, trừ slot
    # -----------------------------------------------------------------------
    Write-Section '9. P2 - dot thuc tap, tuyen dung, ung tuyen (P2.1 - P2.6)'

    # Tài khoản doanh nghiệp test (phải đổi mật khẩu lần đầu)
    $taoDn = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Nhan Vien DN Test'
        email  = $EmailDnTest
        vaiTro = 'NhanVienDN'
        hoSo   = @{ maDoanhNghiep = $MaDoanhNghiepSeed; chucDanh = 'Mentor'; soSinhVienHuongDanToiDa = 5 }
    }
    Test-Case -Name 'P2: tao tai khoan doanh nghiep' -Expected 201 -Actual $taoDn.Status

    $dnLogin1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailDnTest; matKhau = $MkDnTest }
    $dnDoiMk = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $dnLogin1.Content.data.accessToken -Body @{
        matKhauCu  = $MkDnTest
        matKhauMoi = $MkDnMoi
    }
    Test-Case -Name 'P2: DN doi mat khau lan dau' -Expected 200 -Actual $dnDoiMk.Status

    $dnLogin2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailDnTest; matKhau = $MkDnMoi }
    $dnToken = $dnLogin2.Content.data.accessToken
    Test-Case -Name 'P2: DN het phai doi mat khau' -Expected $false -Actual $dnLogin2.Content.data.phaiDoiMatKhau

    # Tài khoản sinh viên test
    $taoSv = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Sinh Vien P2'
        email  = $EmailSvP2
        vaiTro = 'SinhVien'
        hoSo   = @{ maSoSinhVien = 'SVP2001'; lop = '20TCLC1'; nganhHoc = 'Cong nghe phan mem' }
    }
    Test-Case -Name 'P2: tao tai khoan sinh vien' -Expected 201 -Actual $taoSv.Status

    $svLogin1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailSvP2; matKhau = $MkSvP2 }
    $svDoiMk = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $svLogin1.Content.data.accessToken -Body @{
        matKhauCu  = $MkSvP2
        matKhauMoi = $MkSvP2Moi
    }
    Test-Case -Name 'P2: SV doi mat khau lan dau' -Expected 200 -Actual $svDoiMk.Status

    $svLogin2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailSvP2; matKhau = $MkSvP2Moi }
    $svP2Token = $svLogin2.Content.data.accessToken

    # --- P2.1 đợt thực tập ---
    $dsDot = Invoke-Api -Method GET -Path '/api/v1/dot-ojt?page=1&pageSize=20' -Token $adminToken
    Test-Case -Name 'P2: danh sach dot' -Expected 200 -Actual $dsDot.Status
    Test-Truthy -Name 'P2: co it nhat 1 dot (seed)' -Actual ($dsDot.Content.data.totalItems -ge 1)

    $chiTietDot = Invoke-Api -Method GET -Path "/api/v1/dot-ojt/$MaDotSeed" -Token $adminToken
    Test-Case -Name 'P2: chi tiet dot seed' -Expected 200 -Actual $chiTietDot.Status

    $dotTrung = Invoke-Api -Method POST -Path '/api/v1/dot-ojt' -Token $adminToken -Body @{
        tenDot       = 'Dot trung hoc ky'
        hocKy        = 'HK1'
        namHoc       = '2026-2027'
        ngayBatDau   = '2026-09-01'
        ngayKetThuc  = '2026-12-31'
    }
    Test-Case -Name 'P2: tao dot trung HK + nam hoc -> 409' -Expected 409 -Actual $dotTrung.Status

    $dotSaiTrongSo = Invoke-Api -Method POST -Path '/api/v1/dot-ojt' -Token $adminToken -Body @{
        tenDot       = 'Dot sai trong so'
        hocKy        = 'HK8'
        namHoc       = '2098-2099'
        ngayBatDau   = '2098-09-01'
        ngayKetThuc  = '2098-12-31'
        trongSoDiemDoanhNghiep = 40
        trongSoGiangVien       = 40
    }
    Test-Case -Name 'P2: tong trong so != 100 -> 422' -Expected 422 -Actual $dotSaiTrongSo.Status

    $dotMoi = Invoke-Api -Method POST -Path '/api/v1/dot-ojt' -Token $adminToken -Body @{
        tenDot      = 'Dot test P2'
        hocKy       = 'HK9'
        namHoc      = '2099-2100'
        ngayBatDau  = '2099-09-01'
        ngayKetThuc = '2099-12-31'
    }
    Test-Case -Name 'P2: tao dot moi' -Expected 201 -Actual $dotMoi.Status
    $maDotTest = $dotMoi.Content.data.maDot
    Test-Case -Name 'P2: dot moi o trang thai ChuanBi' -Expected 'ChuanBi' -Actual $dotMoi.Content.data.trangThai

    $doiTrangThai = Invoke-Api -Method PATCH -Path "/api/v1/dot-ojt/$maDotTest/trang-thai" -Token $adminToken -Body @{ trangThai = 'DangDienRa' }
    Test-Case -Name 'P2: doi trang thai dot -> DangDienRa' -Expected 200 -Actual $doiTrangThai.Status

    $doiLai = Invoke-Api -Method PATCH -Path "/api/v1/dot-ojt/$maDotTest/trang-thai" -Token $adminToken -Body @{ trangThai = 'DangDienRa' }
    Test-Case -Name 'P2: doi trung trang thai -> 409' -Expected 409 -Actual $doiLai.Status

    $xoaDotDangDienRa = Invoke-Api -Method DELETE -Path "/api/v1/dot-ojt/$maDotTest" -Token $adminToken
    Test-Case -Name 'P2: xoa dot dang dien ra -> 409' -Expected 409 -Actual $xoaDotDangDienRa.Status

    # --- P2.2 / P2.3 bài tuyển dụng ---
    $kyNang = Invoke-Api -Method GET -Path '/api/v1/bai-tuyen-dung/ky-nang' -Token $dnToken
    Test-Case -Name 'P2: danh muc ky nang' -Expected 200 -Actual $kyNang.Status
    Test-Truthy -Name 'P2: co it nhat 5 ky nang seed' -Actual ($kyNang.Content.data.Count -ge 5)

    $svTaoBai = Invoke-Api -Method POST -Path '/api/v1/bai-tuyen-dung' -Token $svP2Token -Body @{
        maDot    = $maDotTest
        tenViTri = 'SV khong duoc dang bai'
        soLuong  = 1
    }
    Test-Case -Name 'P2: SV dang bai tuyen dung -> 403' -Expected 403 -Actual $svTaoBai.Status

    $taoBai = Invoke-Api -Method POST -Path '/api/v1/bai-tuyen-dung' -Token $dnToken -Body @{
        maDot              = $maDotTest
        tenViTri           = 'Thuc tap Backend .NET'
        moTaCongViec       = 'Lam API ASP.NET Core'
        soLuong            = 2
        diaDiem            = 'Da Nang'
        loaiHinhLamViec    = 'FullTime'
        mucHoTro           = '3.000.000'
        yeuCauKyNangs      = @(
            @{ maDanhMucKyNang = $MaKyNangSeed; mucDoToiThieu = 3; batBuoc = $true }
        )
        yeuCauNgoaiNgus    = @(
            @{ ngonNgu = 'Tieng Anh'; diemToiThieu = 90; capDoToiThieu = 'B1'; batBuoc = $false }
        )
    }
    Test-Case -Name 'P2: DN dang bai tuyen dung' -Expected 201 -Actual $taoBai.Status
    $maBai = $taoBai.Content.data.maBai
    Test-Case -Name 'P2: bai moi o trang thai ChoDuyet' -Expected 'ChoDuyet' -Actual $taoBai.Content.data.trangThaiDuyet
    Test-Case -Name 'P2: so slot con lai = so luong' -Expected 2 -Actual $taoBai.Content.data.soLuongConLai

    $svXemBai = Invoke-Api -Method GET -Path '/api/v1/bai-tuyen-dung?page=1&pageSize=50' -Token $svP2Token
    Test-Case -Name 'P2: SV khong thay bai chua duyet' -Expected 0 -Actual $svXemBai.Content.data.totalItems

    $duyet = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/duyet" -Token $adminToken
    Test-Case -Name 'P2: giao vu duyet bai' -Expected 200 -Actual $duyet.Status
    Test-Case -Name 'P2: bai da duyet' -Expected 'DaDuyet' -Actual $duyet.Content.data.trangThaiDuyet

    $duyetLai = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/duyet" -Token $adminToken
    Test-Case -Name 'P2: duyet lan 2 -> 409' -Expected 409 -Actual $duyetLai.Status

    $svXemBai2 = Invoke-Api -Method GET -Path '/api/v1/bai-tuyen-dung?page=1&pageSize=50' -Token $svP2Token
    Test-Case -Name 'P2: SV thay bai da duyet' -Expected 1 -Actual $svXemBai2.Content.data.totalItems

    # --- P2.4 ứng tuyển ---
    $nopHoSo = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{ maBai = $maBai }
    Test-Case -Name 'P2: SV nop ho so' -Expected 201 -Actual $nopHoSo.Status
    $maHoSo = $nopHoSo.Content.data.maHoSo
    Test-Case -Name 'P2: ho so o trang thai ChoDuyet' -Expected 'ChoDuyet' -Actual $nopHoSo.Content.data.trangThai

    $nopLai = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{ maBai = $maBai }
    Test-Case -Name 'P2: nop lai cung bai -> 409' -Expected 409 -Actual $nopLai.Status

    $nopKhongToken = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Body @{ maBai = $maBai }
    Test-Case -Name 'P2: nop ho so khong token -> 401' -Expected 401 -Actual $nopKhongToken.Status

    # --- P2.6 phỏng vấn online ---
    $moiTrucTiep = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSo/moi-phong-van" -Token $dnToken -Body @{
        ngayPhongVan = (Get-Date).AddDays(3).ToString('yyyy-MM-ddTHH:mm:ss')
        hinhThuc     = 'TRUC_TIEP'
    }
    Test-Case -Name 'P2: hinh thuc TRUC_TIEP -> 422' -Expected 422 -Actual $moiTrucTiep.Status

    $moiOnline = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSo/moi-phong-van" -Token $dnToken -Body @{
        ngayPhongVan = (Get-Date).AddDays(3).ToString('yyyy-MM-ddTHH:mm:ss')
        hinhThuc     = 'ONLINE'
        ghiChu       = 'Phong van qua Google Meet'
    }
    Test-Case -Name 'P2: moi phong van online' -Expected 200 -Actual $moiOnline.Status
    Test-Case -Name 'P2: ho so -> MoiPV' -Expected 'MoiPV' -Actual $moiOnline.Content.data.trangThai

    # --- P2.5 trừ slot ---
    $tiepNhan = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSo/ket-qua" -Token $dnToken -Body @{
        tiepNhan        = $true
        ketQuaPhongVan  = 'Dat yeu cau'
    }
    Test-Case -Name 'P2: tiep nhan sinh vien' -Expected 200 -Actual $tiepNhan.Status
    Test-Case -Name 'P2: trang thai ho so TiepNhan' -Expected 'TiepNhan' -Actual $tiepNhan.Content.data.trangThai
    Test-Case -Name 'P2: tru 1 slot (2 -> 1)' -Expected 1 -Actual $tiepNhan.Content.data.soLuongConLai
    Test-Case -Name 'P2: phien ban tang len 1' -Expected 1 -Actual $tiepNhan.Content.data.phienBan

    $ketQuaLai = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSo/ket-qua" -Token $dnToken -Body @{ tiepNhan = $true }
    Test-Case -Name 'P2: nhap ket qua lan 2 -> 409' -Expected 409 -Actual $ketQuaLai.Status

    $baiSauTiepNhan = Invoke-Api -Method GET -Path "/api/v1/bai-tuyen-dung/$maBai" -Token $dnToken
    Test-Case -Name 'P2: slot con lai trong DB = 1' -Expected 1 -Actual $baiSauTiepNhan.Content.data.soLuongConLai

    $svXemHoSo = Invoke-Api -Method GET -Path '/api/v1/ung-tuyen?page=1&pageSize=20' -Token $svP2Token
    Test-Case -Name 'P2: SV thay ho so cua minh' -Expected 1 -Actual $svXemHoSo.Content.data.totalItems

    # --- trả bài về + sửa lại + xoá ---
    $taoBai2 = Invoke-Api -Method POST -Path '/api/v1/bai-tuyen-dung' -Token $dnToken -Body @{
        maDot    = $maDotTest
        tenViTri = 'Thuc tap Frontend React'
        soLuong  = 1
    }
    Test-Case -Name 'P2: DN dang bai thu 2' -Expected 201 -Actual $taoBai2.Status
    $maBai2 = $taoBai2.Content.data.maBai

    $nopBaiChuaDuyet = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{ maBai = $maBai2 }
    Test-Case -Name 'P2: ung tuyen bai chua duyet -> 409' -Expected 409 -Actual $nopBaiChuaDuyet.Status

    $traVeThieuLyDo = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai2/tra-ve" -Token $adminToken -Body @{ lyDo = '' }
    Test-Case -Name 'P2: tra bai thieu ly do -> 422' -Expected 422 -Actual $traVeThieuLyDo.Status

    $traVe = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai2/tra-ve" -Token $adminToken -Body @{ lyDo = 'Thieu mo ta cong viec' }
    Test-Case -Name 'P2: tra bai ve doanh nghiep' -Expected 200 -Actual $traVe.Status
    Test-Case -Name 'P2: bai o trang thai TraVe' -Expected 'TraVe' -Actual $traVe.Content.data.trangThaiDuyet

    $suaLai = Invoke-Api -Method PUT -Path "/api/v1/bai-tuyen-dung/$maBai2" -Token $dnToken -Body @{
        maDot           = $maDotTest
        tenViTri        = 'Thuc tap Frontend React (da sua)'
        moTaCongViec    = 'Xay dung UI voi React 18 + Ant Design'
        soLuong         = 1
    }
    Test-Case -Name 'P2: DN sua bai bi tra ve' -Expected 200 -Actual $suaLai.Status
    Test-Case -Name 'P2: sua xong quay lai ChoDuyet' -Expected 'ChoDuyet' -Actual $suaLai.Content.data.trangThaiDuyet

    $xoaBai2 = Invoke-Api -Method DELETE -Path "/api/v1/bai-tuyen-dung/$maBai2" -Token $dnToken
    Test-Case -Name 'P2: xoa bai chua duyet' -Expected 200 -Actual $xoaBai2.Status

    $xoaBaiDaDuyet = Invoke-Api -Method DELETE -Path "/api/v1/bai-tuyen-dung/$maBai" -Token $dnToken
    Test-Case -Name 'P2: xoa bai da duyet -> 409' -Expected 409 -Actual $xoaBaiDaDuyet.Status

    $dsDotKhongToken = Invoke-Api -Method GET -Path '/api/v1/dot-ojt'
    Test-Case -Name 'P2: danh sach dot khong token -> 401' -Expected 401 -Actual $dsDotKhongToken.Status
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
