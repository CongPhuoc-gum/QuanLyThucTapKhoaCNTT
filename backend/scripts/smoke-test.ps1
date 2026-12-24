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
$MkGvTest = 'Abc123456@'
$MkGvMoi = 'GvTest@2026'

# Dữ liệu test P2 (đợt + tài khoản DN/SV riêng, dọn sau khi chạy)
$EmailDnTest = 'dnp2@gmail.com'
$MkDnTest = 'Abc123456@'
$MkDnMoi = 'Mentor@2026'
$EmailSvP2 = 'svp2@sv.ute.udn.vn'
$MkSvP2 = 'Abc123456@'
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
        # 90s: mot so endpoint lan dau (JIT) hoac gui mail SMTP cham co the vuot 30s -> status 0 gia.
        TimeoutSec  = 90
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

function Get-SqlScalar([string]$Sql) {
    $raw = $Sql | docker exec -i ojt_pg psql -U postgres -d ojt -t -A -v ON_ERROR_STOP=1 2>&1
    return (($raw | Out-String).Trim() -split "`r?`n")[0]
}

# Dọn sạch dữ liệu test (chạy cả trước và sau khi test để lần chạy trước bị lỗi giữa chừng không làm hỏng lần sau)
$CleanupSql = @"
BEGIN;
CREATE TEMP TABLE _test_users ON COMMIT DROP AS
SELECT ma_nguoi_dung FROM nguoi_dung
WHERE email LIKE 'svimp%' OR email LIKE 'gvtest%' OR email LIKE 'svlock%'
   OR email LIKE 'dnp2%' OR email LIKE 'svp2%' OR email LIKE 'gvp3%'
   OR email LIKE 'gvp4%' OR email LIKE 'giaovup5%' OR email LIKE 'ldtest%' OR email LIKE 'da-xoa-%'
   OR email LIKE 'hrtest%' OR email LIKE 'mentortest%' OR email LIKE 'svp6%';

CREATE TEMP TABLE _test_dots ON COMMIT DROP AS
SELECT ma_dot FROM dot_ojt WHERE hoc_ky = 'HK9' AND nam_hoc = '2099-2100';

CREATE TEMP TABLE _test_bais ON COMMIT DROP AS
SELECT ma_bai FROM bai_tuyen_dung WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);

-- Mọi bản ghi sẽ bị xoá (kể cả bản ghi con) để dọn nhat_ky_he_thong tương ứng
CREATE TEMP TABLE _audit_ids ON COMMIT DROP AS
SELECT ma_nguoi_dung::text AS id FROM _test_users
UNION SELECT ma_dot::text FROM _test_dots
UNION SELECT ma_bai::text FROM _test_bais
UNION SELECT ma_phien::text FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots)
UNION SELECT ma_lich::text FROM lich_bao_cao WHERE ma_dot IN (SELECT ma_dot FROM _test_dots)
UNION SELECT ma_to_trinh::text FROM to_trinh_doanh_nghiep_ngoai WHERE ma_dot IN (SELECT ma_dot FROM _test_dots)
UNION SELECT ma_ho_so::text FROM ho_so_ung_tuyen WHERE ma_bai IN (SELECT ma_bai FROM _test_bais)
UNION SELECT ma_bai_nop::text FROM bai_nop WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots))
UNION SELECT ma_doanh_nghiep::text FROM doanh_nghiep WHERE ma_so_thue = '0399999999'
UNION SELECT ma_chung_chi::text FROM chung_chi_ngoai_ngu WHERE ma_sinh_vien IN
    (SELECT ma_sinh_vien FROM sinh_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users))
UNION SELECT ma_ky_nang::text FROM ky_nang WHERE ma_sinh_vien IN
    (SELECT ma_sinh_vien FROM sinh_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users))
UNION SELECT ma_kinh_nghiem::text FROM kinh_nghiem WHERE ma_sinh_vien IN
    (SELECT ma_sinh_vien FROM sinh_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users))
UNION SELECT ma_ho_so_ca_nhan::text FROM ho_so_ca_nhan WHERE ma_sinh_vien IN
    (SELECT ma_sinh_vien FROM sinh_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users))
UNION SELECT ma_danh_gia::text FROM danh_gia_thuc_tap WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots))
UNION SELECT ma_danh_gia::text FROM danh_gia_san_pham WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots))
UNION SELECT ma_diem::text FROM diem_tong_ket WHERE ma_dot IN (SELECT ma_dot FROM _test_dots)
UNION SELECT ma_bo_rubric::text FROM bo_rubric WHERE ma_dot IN (SELECT ma_dot FROM _test_dots)
UNION SELECT ma_tieu_chi::text FROM tieu_chi_rubric WHERE ma_bo_rubric IN
    (SELECT ma_bo_rubric FROM bo_rubric WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));

DELETE FROM nhat_ky_he_thong
WHERE ma_ban_ghi IN (SELECT ma_nguoi_dung::text FROM _test_users)
   OR ma_ban_ghi IN (SELECT ma_dot::text FROM _test_dots)
   OR ma_ban_ghi IN (SELECT ma_bai::text FROM _test_bais)
   OR ma_ban_ghi IN (SELECT id FROM _audit_ids)
   OR ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);

DELETE FROM lan_import WHERE ten_file = 'api-import';

-- P3: xoá con trước cha theo đúng thứ tự khoá ngoại
-- (bai_nop.ma_lich -> lich_bao_cao KHÔNG cascade, phien_ojt.ma_ho_so_ung_tuyen KHÔNG cascade)
-- P4: phiếu chấm & điểm tổng kết tham chiếu phien_ojt / dot_ojt
DELETE FROM danh_gia_thuc_tap WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM danh_gia_san_pham WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM diem_tong_ket WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);
DELETE FROM tieu_chi_rubric WHERE ma_bo_rubric IN
    (SELECT ma_bo_rubric FROM bo_rubric WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM bo_rubric WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);

DELETE FROM bai_nop WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM nhat_ky_tuan WHERE ma_phien IN
    (SELECT ma_phien FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM phien_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);
DELETE FROM to_trinh_doanh_nghiep_ngoai WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);
DELETE FROM lich_bao_cao WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);

DELETE FROM ho_so_ung_tuyen WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM yeu_cau_ky_nang WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM yeu_cau_ngoai_ngu WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM bai_tuyen_dung WHERE ma_bai IN (SELECT ma_bai FROM _test_bais);
DELETE FROM dot_ojt WHERE ma_dot IN (SELECT ma_dot FROM _test_dots);

DELETE FROM sinh_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM giang_vien WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM nhan_vien_dn WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM thong_bao WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);
DELETE FROM thong_bao WHERE tieu_de LIKE 'Thong bao chung P5%';
DELETE FROM thong_bao WHERE url_di_den IN
    (SELECT '/lich-bao-cao/' || ma_lich::text FROM lich_bao_cao WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM thong_bao WHERE url_di_den IN
    (SELECT '/bai-tuyen-dung/' || ma_bai::text FROM bai_tuyen_dung WHERE ma_dot IN (SELECT ma_dot FROM _test_dots));
DELETE FROM nguoi_dung WHERE ma_nguoi_dung IN (SELECT ma_nguoi_dung FROM _test_users);

-- Doanh nghiệp tự tạo khi duyệt tờ trình P3 (mã số thuế dành riêng cho smoke test)
DELETE FROM doanh_nghiep WHERE ma_so_thue = '0399999999';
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

    # Cau hinh dev cho API con (khong phu thuoc appsettings.Development.json dang bi gitignore)
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:Smtp__Enabled = 'true'
    $env:Smtp__Host = 'localhost'
    $env:Smtp__Port = '1025'
    $env:Smtp__UseSsl = 'false'
    $env:Smtp__FromEmail = 'no-reply@ojt.local'
    $env:Smtp__FromName = 'He thong OJT (MailHog)'
    $env:Redis__Enabled = 'true'
    $env:Redis__ConnectionString = 'localhost:6379'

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

    $admin = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'admin@ute.udn.vn'; matKhau = 'Abc123456@' }
    Test-Case -Name 'Dang nhap admin' -Expected 200 -Actual $admin.Status
    Test-Case -Name 'Admin khong phai doi mat khau' -Expected $false -Actual $admin.Content.data.phaiDoiMatKhau
    $adminToken = $admin.Content.data.accessToken

    $sv = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'sv001@sv.ute.udn.vn'; matKhau = 'Abc123456@' }
    Test-Case -Name 'Dang nhap sinh vien' -Expected 200 -Actual $sv.Status
    Test-Case -Name 'SV dung vai tro' -Expected 'SinhVien' -Actual $sv.Content.data.vaiTro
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
    # Chinh sach hien tai: tai khoan moi dung ngay mat khau mac dinh, KHONG bat doi lan dau.
    Test-Case -Name 'Tai khoan moi khong phai doi mat khau' -Expected $false -Actual $taoGv.Content.data.phaiDoiMatKhau

    # Bat co thu cong de van kiem thu middleware (co nay chi con dung khi duoc bat rieng).
    Invoke-SqlFile "UPDATE nguoi_dung SET phai_doi_mat_khau = TRUE WHERE email = '$EmailGvTest';"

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
    # 3b. Hạn đổi mật khẩu lần đầu (7 ngày — chỉ cảnh báo, không khoá)
    # -----------------------------------------------------------------------
    Write-Section '3b. Han doi mat khau lan dau (P1.6)'

    Test-Case -Name 'Admin (khong phai doi MK) khong co han' -Expected $null -Actual $admin.Content.data.hanDoiMatKhau
    Test-Case -Name 'Admin khong co canh bao mat khau' -Expected $null -Actual $admin.Content.data.canhBao

    $taoHan1 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'GV Qua Han'; email = 'gvtesthan1@gv.ute.udn.vn'; vaiTro = 'GiangVien'
        hoSo  = @{ maSoGiangVien = 'GVHAN01'; hocVi = 'Thac si'; boMon = 'CNPM'; soSinhVienToiDa = 5 }
    }
    Test-Case -Name 'Tao GV test qua han' -Expected 201 -Actual $taoHan1.Status

    $taoHan2 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'GV Sap Het Han'; email = 'gvtesthan2@gv.ute.udn.vn'; vaiTro = 'GiangVien'
        hoSo  = @{ maSoGiangVien = 'GVHAN02'; hocVi = 'Thac si'; boMon = 'CNPM'; soSinhVienToiDa = 5 }
    }
    Test-Case -Name 'Tao GV test sap het han' -Expected 201 -Actual $taoHan2.Status

    $taoHan3 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'GV Con Han'; email = 'gvtesthan3@gv.ute.udn.vn'; vaiTro = 'GiangVien'
        hoSo  = @{ maSoGiangVien = 'GVHAN03'; hocVi = 'Thac si'; boMon = 'CNPM'; soSinhVienToiDa = 5 }
    }
    Test-Case -Name 'Tao GV test con han' -Expected 201 -Actual $taoHan3.Status

    Invoke-SqlFile @"
UPDATE nguoi_dung SET phai_doi_mat_khau = TRUE, ngay_cap_tai_khoan = CURRENT_DATE - 10 WHERE email = 'gvtesthan1@gv.ute.udn.vn';
UPDATE nguoi_dung SET phai_doi_mat_khau = TRUE, ngay_cap_tai_khoan = CURRENT_DATE - 6  WHERE email = 'gvtesthan2@gv.ute.udn.vn';
UPDATE nguoi_dung SET phai_doi_mat_khau = TRUE, ngay_cap_tai_khoan = CURRENT_DATE      WHERE email = 'gvtesthan3@gv.ute.udn.vn';
"@

    $loginQuaHan = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'gvtesthan1@gv.ute.udn.vn'; matKhau = $MkGvTest }
    Test-Case -Name 'Qua han van dang nhap duoc (khong khoa)' -Expected 200 -Actual $loginQuaHan.Status
    Test-Case -Name 'Qua han: co co quaHanDoiMatKhau' -Expected $true -Actual $loginQuaHan.Content.data.quaHanDoiMatKhau
    Test-Truthy -Name 'Qua han: soNgayConLai am' -Actual ($loginQuaHan.Content.data.soNgayConLaiDoiMatKhau -lt 0)
    $hanQuaHan = $loginQuaHan.Content.data.hanDoiMatKhau.Split('-')
    $hanQuaHanText = "$($hanQuaHan[2])/$($hanQuaHan[1])/$($hanQuaHan[0])"
    Test-Truthy -Name 'Qua han: canhBao chua ngay han' -Actual ($loginQuaHan.Content.data.canhBao -like "*$hanQuaHanText*")
    $hanMongDoi = Get-SqlScalar "SELECT (ngay_cap_tai_khoan + 7)::text FROM nguoi_dung WHERE email = 'gvtesthan1@gv.ute.udn.vn';"
    Test-Case -Name 'Qua han: hanDoiMatKhau = ngayCap + 7' -Expected $hanMongDoi -Actual $loginQuaHan.Content.data.hanDoiMatKhau
    $trangThaiQuaHan = Get-SqlScalar "SELECT trang_thai FROM nguoi_dung WHERE email = 'gvtesthan1@gv.ute.udn.vn';"
    Test-Case -Name 'Qua han: tai khoan van HoatDong' -Expected 'HoatDong' -Actual $trangThaiQuaHan

    $tokenQuaHan = $loginQuaHan.Content.data.accessToken
    $meQuaHan = Invoke-Api -Method GET -Path '/api/v1/auth/me' -Token $tokenQuaHan
    Test-Case -Name 'Qua han: /me tra co quaHan' -Expected $true -Actual $meQuaHan.Content.data.quaHanDoiMatKhau
    Test-Truthy -Name 'Qua han: /me tra canhBao' -Actual $meQuaHan.Content.data.canhBao

    $loginSapHet = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'gvtesthan2@gv.ute.udn.vn'; matKhau = $MkGvTest }
    Test-Case -Name 'Sap het han: dang nhap 200' -Expected 200 -Actual $loginSapHet.Status
    Test-Case -Name 'Sap het han: co co sapHetHanDoiMatKhau' -Expected $true -Actual $loginSapHet.Content.data.sapHetHanDoiMatKhau
    Test-Case -Name 'Sap het han: chua qua han' -Expected $false -Actual $loginSapHet.Content.data.quaHanDoiMatKhau
    $hanSapHet = $loginSapHet.Content.data.hanDoiMatKhau.Split('-')
    $hanSapHetText = "$($hanSapHet[2])/$($hanSapHet[1])/$($hanSapHet[0])"
    Test-Truthy -Name 'Sap het han: canhBao chua ngay han' -Actual ($loginSapHet.Content.data.canhBao -like "*$hanSapHetText*")
    Test-Truthy -Name 'Sap het han: canhBao khac qua han' -Actual ($loginSapHet.Content.data.canhBao -ne $loginQuaHan.Content.data.canhBao)

    $loginConHan = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'gvtesthan3@gv.ute.udn.vn'; matKhau = $MkGvTest }
    Test-Case -Name 'Con han: dang nhap 200' -Expected 200 -Actual $loginConHan.Status
    Test-Case -Name 'Con han: khong qua han' -Expected $false -Actual $loginConHan.Content.data.quaHanDoiMatKhau
    Test-Case -Name 'Con han: khong sap het han' -Expected $false -Actual $loginConHan.Content.data.sapHetHanDoiMatKhau
    Test-Case -Name 'Con han: khong co canh bao' -Expected $null -Actual $loginConHan.Content.data.canhBao
    Test-Truthy -Name 'Con han: soNgayConLai > 0' -Actual ($loginConHan.Content.data.soNgayConLaiDoiMatKhau -gt 0)

    $doiMkSapHet = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $loginSapHet.Content.data.accessToken -Body @{
        matKhauCu = $MkGvTest; matKhauMoi = 'GvHanMoi@2026'
    }
    Test-Case -Name 'Sap het han: doi mat khau thanh cong' -Expected 200 -Actual $doiMkSapHet.Status

    $loginSauKhiDoi = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'gvtesthan2@gv.ute.udn.vn'; matKhau = 'GvHanMoi@2026' }
    Test-Case -Name 'Da doi MK: khong con han' -Expected $null -Actual $loginSauKhiDoi.Content.data.hanDoiMatKhau
    Test-Case -Name 'Da doi MK: khong con canh bao' -Expected $null -Actual $loginSauKhiDoi.Content.data.canhBao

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

    $dungMatKhauVanKhoa = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailLockTest; matKhau = 'Abc123456@' }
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

    # Tài khoản doanh nghiệp test (dùng mật khẩu mặc định, tự đổi nếu muốn)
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
    Test-Case -Name 'P2: SV moi khong phai doi mat khau lan dau' -Expected $false -Actual $svLogin1.Content.data.phaiDoiMatKhau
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
        # Bat buoc hoc phan co ma QLDT (seed 5505333) ke tu quy tac tao dot 24/12/2026.
        maHocPhan   = 'abababab-0000-0000-0000-000000000001'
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

    $svXemBai = Invoke-Api -Method GET -Path "/api/v1/bai-tuyen-dung?page=1&pageSize=50&maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P2: SV khong thay bai chua duyet' -Expected 0 -Actual $svXemBai.Content.data.totalItems

    $duyet = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/duyet" -Token $adminToken
    Test-Case -Name 'P2: giao vu duyet bai' -Expected 200 -Actual $duyet.Status
    Test-Case -Name 'P2: bai da duyet' -Expected 'DaDuyet' -Actual $duyet.Content.data.trangThaiDuyet

    $duyetLai = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/duyet" -Token $adminToken
    Test-Case -Name 'P2: duyet lan 2 -> 409' -Expected 409 -Actual $duyetLai.Status

    $svXemBai2 = Invoke-Api -Method GET -Path "/api/v1/bai-tuyen-dung?page=1&pageSize=50&maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P2: SV thay bai da duyet' -Expected 1 -Actual $svXemBai2.Content.data.totalItems

    # --- P2.4 ứng tuyển (bắt buộc chọn hồ sơ cá nhân - CV) ---
    $taoCv = Invoke-Api -Method POST -Path '/api/v1/ho-so-ca-nhan' -Token $svP2Token -Body @{
        tieuDe         = 'CV ung tuyen smoke test'
        viTriMongMuon  = 'Backend Intern'
        thuGioiThieu   = 'Em muon thuc tap Backend .NET'
        maKyNangs      = @()
        maKinhNghiems  = @()
        maChungChis    = @()
    }
    Test-Case -Name 'P2: SV tao ho so ca nhan (CV)' -Expected 201 -Actual $taoCv.Status
    $maCv = $taoCv.Content.data.maHoSoCaNhan
    Test-Truthy -Name 'P2: CV co ma ho so' -Actual (-not [string]::IsNullOrWhiteSpace($maCv))

    $nopThieuCv = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{ maBai = $maBai }
    Test-Case -Name 'P2: nop ho so thieu CV -> 422' -Expected 422 -Actual $nopThieuCv.Status

    $nopHoSo = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{
        maBai         = $maBai
        maHoSoCaNhan  = $maCv
    }
    Test-Case -Name 'P2: SV nop ho so' -Expected 201 -Actual $nopHoSo.Status
    $maHoSo = $nopHoSo.Content.data.maHoSo
    Test-Case -Name 'P2: ho so o trang thai ChoDuyet' -Expected 'ChoDuyet' -Actual $nopHoSo.Content.data.trangThai
    Test-Case -Name 'P2: ho so luu dung CV' -Expected $maCv -Actual $nopHoSo.Content.data.maHoSoCaNhan

    $nopLai = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{
        maBai         = $maBai
        maHoSoCaNhan  = $maCv
    }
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

    $nopBaiChuaDuyet = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP2Token -Body @{ maBai = $maBai2; maHoSoCaNhan = $maCv }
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

    # --- P2.7 đóng bài tuyển dụng ---
    $dnDongConChiTieu = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/dong" -Token $dnToken -Body @{}
    Test-Case -Name 'P2: DN dong bai khi con chi tieu -> 409' -Expected 409 -Actual $dnDongConChiTieu.Status

    $giaoVuDong = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/dong" -Token $adminToken -Body @{}
    Test-Case -Name 'P2: admin dong bai da duyet' -Expected 200 -Actual $giaoVuDong.Status
    Test-Case -Name 'P2: bai chuyen DaDong' -Expected 'DaDong' -Actual $giaoVuDong.Content.data.trangThaiTuyen

    $dongLan2 = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBai/dong" -Token $adminToken -Body @{}
    Test-Case -Name 'P2: dong bai lan 2 -> 409' -Expected 409 -Actual $dongLan2.Status

    $dsDotKhongToken = Invoke-Api -Method GET -Path '/api/v1/dot-ojt'
    Test-Case -Name 'P2: danh sach dot khong token -> 401' -Expected 401 -Actual $dsDotKhongToken.Status

    # -----------------------------------------------------------------------
    # 10. P3 — phiên thực tập, nhật ký, lịch & bài nộp, DN ngoài, hồ sơ SV
    # -----------------------------------------------------------------------
    Write-Section '10. P3 - phien OJT, nhat ky, lich/bai nop, DN ngoai, ho so SV'

    $maSinhVienTest = Get-SqlScalar "SELECT ma_sinh_vien FROM sinh_vien WHERE ma_so_sinh_vien = 'SVP2001';"
    $maNhanVienTest = Get-SqlScalar "SELECT ma_nhan_vien FROM nhan_vien_dn WHERE ma_nguoi_dung = '$($taoDn.Content.data.maNguoiDung)';"
    Test-Truthy -Name 'P3: tim duoc ma sinh vien test' -Actual $maSinhVienTest
    Test-Truthy -Name 'P3: tim duoc ma nhan vien DN test' -Actual $maNhanVienTest

    # Tài khoản giảng viên riêng cho P3
    $EmailGvP3 = 'gvp3@gv.ute.udn.vn'
    $taoGvP3 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Giang Vien P3'
        email  = $EmailGvP3
        vaiTro = 'GiangVien'
        hoSo   = @{ maSoGiangVien = 'GVP3001'; boMon = 'CNPM'; soSinhVienToiDa = 15 }
    }
    Test-Case -Name 'P3: tao tai khoan giang vien P3' -Expected 201 -Actual $taoGvP3.Status

    $gvP3Login1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvP3; matKhau = 'Abc123456@' }
    $gvP3DoiMk = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvP3Login1.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'GiangVienP3@2026'
    }
    Test-Case -Name 'P3: GV P3 doi mat khau lan dau' -Expected 200 -Actual $gvP3DoiMk.Status

    $gvP3Login2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvP3; matKhau = 'GiangVienP3@2026' }
    $gvP3Token = $gvP3Login2.Content.data.accessToken
    $maGiangVienP3 = Get-SqlScalar "SELECT ma_giang_vien FROM giang_vien WHERE ma_so_giang_vien = 'GVP3001';"
    Test-Truthy -Name 'P3: tim duoc ma giang vien P3' -Actual $maGiangVienP3

    # --- P3.1 phiên thực tập ---
    $phienSaiQuyen = Invoke-Api -Method POST -Path '/api/v1/phien-ojt' -Token $svP2Token -Body @{
        maDot = $maDotTest; maSinhVien = $maSinhVienTest; maDoanhNghiep = $MaDoanhNghiepSeed
    }
    Test-Case -Name 'P3: SV tao phien OJT -> 403' -Expected 403 -Actual $phienSaiQuyen.Status

    $taoPhien = Invoke-Api -Method POST -Path '/api/v1/phien-ojt' -Token $adminToken -Body @{
        maDot          = $maDotTest
        maSinhVien     = $maSinhVienTest
        maDoanhNghiep  = $MaDoanhNghiepSeed
        maNhanVien     = $maNhanVienTest
        maGiangVien    = $maGiangVienP3
        viTriThucTap   = 'Thuc tap Backend .NET'
    }
    Test-Case -Name 'P3: tao phien thuc tap' -Expected 201 -Actual $taoPhien.Status
    $maPhien = $taoPhien.Content.data.maPhien
    Test-Case -Name 'P3: phien o trang thai DangThucTap' -Expected 'DangThucTap' -Actual $taoPhien.Content.data.trangThai
    Test-Case -Name 'P3: phien gan dung giang vien' -Expected $maGiangVienP3 -Actual $taoPhien.Content.data.maGiangVien

    $phienTrung = Invoke-Api -Method POST -Path '/api/v1/phien-ojt' -Token $adminToken -Body @{
        maDot = $maDotTest; maSinhVien = $maSinhVienTest; maDoanhNghiep = $MaDoanhNghiepSeed
    }
    Test-Case -Name 'P3: tao phien trung SV trong dot -> 409' -Expected 409 -Actual $phienTrung.Status

    $phienSaiNhanVien = Invoke-Api -Method POST -Path '/api/v1/phien-ojt' -Token $adminToken -Body @{
        maDot = $maDotTest; maSinhVien = $maSinhVienTest; maDoanhNghiep = $MaDoanhNghiepSeed
        maNhanVien = '11111111-0000-0000-0000-000000000000'
    }
    Test-Case -Name 'P3: nhan vien khong ton tai -> 404' -Expected 404 -Actual $phienSaiNhanVien.Status

    $xemPhienSv = Invoke-Api -Method GET -Path "/api/v1/phien-ojt/$maPhien" -Token $svP2Token
    Test-Case -Name 'P3: SV xem phien cua minh' -Expected 200 -Actual $xemPhienSv.Status

    $phienKhongTonTai = Invoke-Api -Method GET -Path '/api/v1/phien-ojt/11111111-0000-0000-0000-000000000000' -Token $adminToken
    Test-Case -Name 'P3: phien khong ton tai -> 404' -Expected 404 -Actual $phienKhongTonTai.Status

    # --- P3.2 / P3.3 nhật ký tuần ---
    $nopNhatKy = Invoke-Api -Method POST -Path '/api/v1/nhat-ky-tuan' -Token $svP2Token -Body @{
        maPhien = $maPhien; tuan = 1
        noiDungCongViec = 'Tim hieu quy trinh du an'
        thanhTichDuoc   = 'Doc xong tai lieu kien truc'
        keHoachTuanSau  = 'Bat dau viet API'
    }
    Test-Case -Name 'P3: SV nop nhat ky tuan 1' -Expected 201 -Actual $nopNhatKy.Status
    $maNhatKy = $nopNhatKy.Content.data.maNhatKy
    Test-Case -Name 'P3: nhat ky cho duyet' -Expected 'ChoDuyet' -Actual $nopNhatKy.Content.data.trangThaiDuyet

    $nhatKyTrung = Invoke-Api -Method POST -Path '/api/v1/nhat-ky-tuan' -Token $svP2Token -Body @{
        maPhien = $maPhien; tuan = 1; noiDungCongViec = 'Trung tuan'
    }
    Test-Case -Name 'P3: nop trung tuan -> 409' -Expected 409 -Actual $nhatKyTrung.Status

    $nhatKyTuan21 = Invoke-Api -Method POST -Path '/api/v1/nhat-ky-tuan' -Token $svP2Token -Body @{
        maPhien = $maPhien; tuan = 21; noiDungCongViec = 'Tuan khong hop le'
    }
    Test-Case -Name 'P3: tuan 21 -> 422' -Expected 422 -Actual $nhatKyTuan21.Status

    $nhatKySaiRole = Invoke-Api -Method POST -Path '/api/v1/nhat-ky-tuan' -Token $adminToken -Body @{
        maPhien = $maPhien; tuan = 2; noiDungCongViec = 'Admin khong duoc nop'
    }
    Test-Case -Name 'P3: admin nop nhat ky -> 403' -Expected 403 -Actual $nhatKySaiRole.Status

    $duyetThieuDiem = Invoke-Api -Method PATCH -Path "/api/v1/nhat-ky-tuan/$maNhatKy/duyet" -Token $dnToken -Body @{
        duyet = $true
    }
    Test-Case -Name 'P3: mentor duyet thieu diem -> 422' -Expected 422 -Actual $duyetThieuDiem.Status

    $duyetNhatKy = Invoke-Api -Method PATCH -Path "/api/v1/nhat-ky-tuan/$maNhatKy/duyet" -Token $dnToken -Body @{
        duyet = $true; danhGia = 9; nhanXet = 'Tich cuc'
    }
    Test-Case -Name 'P3: mentor duyet nhat ky' -Expected 200 -Actual $duyetNhatKy.Status
    Test-Case -Name 'P3: nhat ky DaDuyet' -Expected 'DaDuyet' -Actual $duyetNhatKy.Content.data.trangThaiDuyet

    $danhGiaGv = Invoke-Api -Method PATCH -Path "/api/v1/nhat-ky-tuan/$maNhatKy/danh-gia" -Token $gvP3Token -Body @{
        danhGia = 8; nhanXet = 'Dat yeu cau'
    }
    Test-Case -Name 'P3: GV danh gia nhat ky' -Expected 200 -Actual $danhGiaGv.Status
    Test-Case -Name 'P3: diem GV = 8' -Expected 8 -Actual $danhGiaGv.Content.data.danhGiaGiangVien

    $nopNhatKy2 = Invoke-Api -Method POST -Path '/api/v1/nhat-ky-tuan' -Token $svP2Token -Body @{
        maPhien = $maPhien; tuan = 2; noiDungCongViec = 'Viet API'
    }
    Test-Case -Name 'P3: nop nhat ky tuan 2' -Expected 201 -Actual $nopNhatKy2.Status
    $maNhatKy2 = $nopNhatKy2.Content.data.maNhatKy

    $duyetThaySom = Invoke-Api -Method PATCH -Path "/api/v1/nhat-ky-tuan/$maNhatKy2/duyet-thay" -Token $gvP3Token -Body @{
        danhGia = 7; lyDo = 'Mentor ban'
    }
    Test-Case -Name 'P3: duyet thay trong 7 ngay -> 409' -Expected 409 -Actual $duyetThaySom.Status

    $suaNhatKy = Invoke-Api -Method PUT -Path "/api/v1/nhat-ky-tuan/$maNhatKy2" -Token $svP2Token -Body @{
        noiDungCongViec = 'Viet API (bo sung)'
    }
    Test-Case -Name 'P3: SV sua nhat ky chua duyet' -Expected 200 -Actual $suaNhatKy.Status

    # --- P3.4 lịch nộp báo cáo ---
    $taoLich = Invoke-Api -Method POST -Path '/api/v1/lich-bao-cao' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'DeCuong'; tieuDe = 'Nop de cuong'
        hanNop = (Get-Date).AddDays(7).ToString('yyyy-MM-ddTHH:mm:ss')
        batBuoc = $true
    }
    Test-Case -Name 'P3: tao lich nop de cuong' -Expected 201 -Actual $taoLich.Status
    $maLichDeCuong = $taoLich.Content.data.maLich
    Test-Case -Name 'P3: lich chua khoa' -Expected $false -Actual $taoLich.Content.data.daKhoa

    $lichTrung = Invoke-Api -Method POST -Path '/api/v1/lich-bao-cao' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'DeCuong'; tieuDe = 'Trung loai'
        hanNop = (Get-Date).AddDays(9).ToString('yyyy-MM-ddTHH:mm:ss')
    }
    Test-Case -Name 'P3: trung loai lich trong dot -> 409' -Expected 409 -Actual $lichTrung.Status

    $taoLichCu = Invoke-Api -Method POST -Path '/api/v1/lich-bao-cao' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'BaoCao'; tieuDe = 'Bao cao (da qua han)'
        hanNop = (Get-Date).AddDays(-2).ToString('yyyy-MM-ddTHH:mm:ss')
    }
    Test-Case -Name 'P3: tao lich da qua han' -Expected 201 -Actual $taoLichCu.Status
    $maLichCu = $taoLichCu.Content.data.maLich
    Test-Case -Name 'P3: lich qua han co co QuaHan' -Expected $true -Actual $taoLichCu.Content.data.quaHan

    $svTaoLich = Invoke-Api -Method POST -Path '/api/v1/lich-bao-cao' -Token $svP2Token -Body @{
        maDot = $maDotTest; loai = 'NhatKy'; tieuDe = 'SV tao lich'
        hanNop = (Get-Date).AddDays(5).ToString('yyyy-MM-ddTHH:mm:ss')
    }
    Test-Case -Name 'P3: SV tao lich -> 403' -Expected 403 -Actual $svTaoLich.Status

    # --- P3.5 bài nộp nhiều phiên bản ---
    $nopMuon = Invoke-Api -Method POST -Path '/api/v1/bai-nop' -Token $svP2Token -Body @{
        maPhien = $maPhien; maLich = $maLichCu
        tenGocFile = 'bao-cao.pdf'; urlFile = '/files/bao-cao.pdf'
    }
    Test-Case -Name 'P3: nop bai qua han' -Expected 201 -Actual $nopMuon.Status
    $maBaiMuon = $nopMuon.Content.data.maBaiNop
    Test-Case -Name 'P3: bai nop trang thai Muon' -Expected 'Muon' -Actual $nopMuon.Content.data.trangThaiNop

    $khoaLichCu = Invoke-Api -Method PATCH -Path "/api/v1/lich-bao-cao/$maLichCu/khoa" -Token $adminToken -Body @{
        daKhoa = $true; ghiChu = 'Het han nop'
    }
    Test-Case -Name 'P3: khoa lich nop' -Expected 200 -Actual $khoaLichCu.Status

    $baiSauKhoa = Invoke-Api -Method GET -Path "/api/v1/bai-nop/$maBaiMuon" -Token $adminToken
    Test-Case -Name 'P3: bai muon chuyen sang Khoa' -Expected 'Khoa' -Actual $baiSauKhoa.Content.data.trangThaiNop

    $nopSauKhoa = Invoke-Api -Method POST -Path '/api/v1/bai-nop' -Token $svP2Token -Body @{
        maPhien = $maPhien; maLich = $maLichCu
        tenGocFile = 'lan-2.pdf'; urlFile = '/files/lan-2.pdf'
    }
    Test-Case -Name 'P3: nop khi lich da khoa -> 409' -Expected 409 -Actual $nopSauKhoa.Status

    $nopLan1 = Invoke-Api -Method POST -Path '/api/v1/bai-nop' -Token $svP2Token -Body @{
        maPhien = $maPhien; maLich = $maLichDeCuong
        tenGocFile = 'de-cuong.pdf'; urlFile = '/files/de-cuong.pdf'
    }
    Test-Case -Name 'P3: nop de cuong dung han' -Expected 201 -Actual $nopLan1.Status
    $maBai1 = $nopLan1.Content.data.maBaiNop
    Test-Case -Name 'P3: bai nop trang thai DungHan' -Expected 'DungHan' -Actual $nopLan1.Content.data.trangThaiNop
    Test-Case -Name 'P3: phien ban 1' -Expected 1 -Actual $nopLan1.Content.data.phienBan

    $nopLan2 = Invoke-Api -Method POST -Path '/api/v1/bai-nop' -Token $svP2Token -Body @{
        maPhien = $maPhien; maLich = $maLichDeCuong
        tenGocFile = 'de-cuong-v2.pdf'; urlFile = '/files/de-cuong-v2.pdf'
    }
    Test-Case -Name 'P3: nop lai tao phien ban 2' -Expected 2 -Actual $nopLan2.Content.data.phienBan
    $maBai2 = $nopLan2.Content.data.maBaiNop

    $xoaBan2 = Invoke-Api -Method DELETE -Path "/api/v1/bai-nop/$maBai2" -Token $svP2Token
    Test-Case -Name 'P3: xoa phien ban hien tai' -Expected 200 -Actual $xoaBan2.Status

    $bai1KhoiPhuc = Invoke-Api -Method GET -Path "/api/v1/bai-nop/$maBai1" -Token $adminToken
    Test-Case -Name 'P3: khoi phuc ban 1 lam hien tai' -Expected $true -Actual $bai1KhoiPhuc.Content.data.laPhienBanHienTai

    $chamBai = Invoke-Api -Method PATCH -Path "/api/v1/bai-nop/$maBai1/cham" -Token $gvP3Token -Body @{
        diem = 8.5; nhanXet = 'Dat'
    }
    Test-Case -Name 'P3: GV cham diem bai nop' -Expected 200 -Actual $chamBai.Status
    Test-Case -Name 'P3: bai nop co diem' -Expected 8.5 -Actual $chamBai.Content.data.diem

    $xoaBaiDaCham = Invoke-Api -Method DELETE -Path "/api/v1/bai-nop/$maBai1" -Token $svP2Token
    Test-Case -Name 'P3: xoa bai da cham -> 409' -Expected 409 -Actual $xoaBaiDaCham.Status

    # --- Lãnh đạo không xem bài nộp / phiếu chấm ---
    $EmailLdTest = 'ldtest@ute.udn.vn'
    Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen = 'Lanh Dao Test'; email = $EmailLdTest; vaiTro = 'LanhDaoKhoa'
    } | Out-Null
    $ldLogin1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailLdTest; matKhau = 'Abc123456@' }
    Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $ldLogin1.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'LanhDaoTest@2026'
    } | Out-Null
    $ldLogin2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailLdTest; matKhau = 'LanhDaoTest@2026' }
    $ldToken = $ldLogin2.Content.data.accessToken

    $ldBaiNop = Invoke-Api -Method GET -Path '/api/v1/bai-nop' -Token $ldToken
    Test-Case -Name 'P3: lanh dao xem bai nop -> 403' -Expected 403 -Actual $ldBaiNop.Status
    $ldChiTietBaiNop = Invoke-Api -Method GET -Path "/api/v1/bai-nop/$maBai1" -Token $ldToken
    Test-Case -Name 'P3: lanh dao xem chi tiet bai nop -> 403' -Expected 403 -Actual $ldChiTietBaiNop.Status

    # --- P3.6 tờ trình doanh nghiệp ngoài ---
    $toTrinhBody = @{
        maDot = $maDotTest; tenDoanhNghiep = 'Cong ty Ngoai Test'
        maSoThue = '0399999999'; diaChi = '123 Nguyen Van Linh, Da Nang'
        linhVuc = 'Phan mem'; viTriThucTap = 'Backend Intern'
        nguoiHuongDan = 'Tran Van A'; emailNguoiHuongDan = 'hr@congtyngoai.vn'
        lyDoChon = 'Moi truong phu hop'
    }
    $taoToTrinh = Invoke-Api -Method POST -Path '/api/v1/to-trinh-dn-ngoai' -Token $svP2Token -Body $toTrinhBody
    Test-Case -Name 'P3: SV nop to trinh DN ngoai' -Expected 201 -Actual $taoToTrinh.Status
    $maToTrinh = $taoToTrinh.Content.data.maToTrinh
    Test-Case -Name 'P3: to trinh cho duyet' -Expected 'ChoDuyet' -Actual $taoToTrinh.Content.data.trangThaiDuyet

    $toTrinhTrung = Invoke-Api -Method POST -Path '/api/v1/to-trinh-dn-ngoai' -Token $svP2Token -Body $toTrinhBody
    Test-Case -Name 'P3: nop to trinh trung dot -> 409' -Expected 409 -Actual $toTrinhTrung.Status

    $tuChoiThieuLyDo = Invoke-Api -Method PATCH -Path "/api/v1/to-trinh-dn-ngoai/$maToTrinh/duyet" -Token $adminToken -Body @{
        duyet = $false; ghiChuKiemTra = ''
    }
    Test-Case -Name 'P3: tu choi to trinh thieu ly do -> 422' -Expected 422 -Actual $tuChoiThieuLyDo.Status

    $duyetToTrinh = Invoke-Api -Method PATCH -Path "/api/v1/to-trinh-dn-ngoai/$maToTrinh/duyet" -Token $adminToken -Body @{
        duyet = $true; ghiChuKiemTra = 'Da xac minh doanh nghiep'
    }
    Test-Case -Name 'P3: duyet to trinh' -Expected 200 -Actual $duyetToTrinh.Status
    Test-Case -Name 'P3: to trinh DaDuyet' -Expected 'DaDuyet' -Actual $duyetToTrinh.Content.data.trangThaiDuyet
    Test-Truthy -Name 'P3: to trinh da gan doanh nghiep' -Actual $duyetToTrinh.Content.data.maDoanhNghiep

    $loaiDnTuTao = Get-SqlScalar "SELECT loai_doanh_nghiep FROM doanh_nghiep WHERE ma_so_thue = '0399999999';"
    Test-Case -Name 'P3: doanh nghiep tu tao la NgoaiLienKet' -Expected 'NgoaiLienKet' -Actual $loaiDnTuTao

    # --- P3.7 hồ sơ sinh viên ---
    $taoChungChi = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/chung-chi' -Token $svP2Token -Body @{
        tenChungChi = 'IELTS'; ngonNgu = 'Tieng Anh'; soDiem = 7.5; capDo = 'B2'
        ngayCap = '2025-06-01'; noiCap = 'BC'
    }
    Test-Case -Name 'P3: SV them chung chi' -Expected 201 -Actual $taoChungChi.Status
    $maChungChi = $taoChungChi.Content.data.maChungChi
    Test-Case -Name 'P3: chung chi ChoXacMinh' -Expected 'ChoXacMinh' -Actual $taoChungChi.Content.data.trangThaiXacMinh

    $chungChiSaiDiem = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/chung-chi' -Token $svP2Token -Body @{
        tenChungChi = 'IELTS'; soDiem = 100
    }
    Test-Case -Name 'P3: diem chung chi vuot 99.99 -> 422' -Expected 422 -Actual $chungChiSaiDiem.Status

    $xacMinh = Invoke-Api -Method PATCH -Path "/api/v1/ho-so-sinh-vien/chung-chi/$maChungChi/xac-minh" -Token $adminToken -Body @{
        duyet = $true; ghiChu = 'Da doi chieu ban goc'
    }
    Test-Case -Name 'P3: giao vu xac minh chung chi' -Expected 200 -Actual $xacMinh.Status
    Test-Case -Name 'P3: chung chi DaXacMinh' -Expected 'DaXacMinh' -Actual $xacMinh.Content.data.trangThaiXacMinh

    $suaSauXacMinh = Invoke-Api -Method PUT -Path "/api/v1/ho-so-sinh-vien/chung-chi/$maChungChi" -Token $svP2Token -Body @{
        tenChungChi = 'IELTS'; soDiem = 8
    }
    Test-Case -Name 'P3: sua chung chi da xac minh -> 409' -Expected 409 -Actual $suaSauXacMinh.Status

    $taoKyNang = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/ky-nang' -Token $svP2Token -Body @{
        maDanhMucKyNang = $MaKyNangSeed; mucDo = 7; soNamKinhNghiem = 1.5
    }
    Test-Case -Name 'P3: SV them ky nang' -Expected 201 -Actual $taoKyNang.Status
    $maKyNangCuaSv = $taoKyNang.Content.data.maKyNang
    Test-Case -Name 'P3: ky nang tra kem ten danh muc' -Expected 'C# / .NET' -Actual $taoKyNang.Content.data.tenKyNang

    $kyNangTrung = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/ky-nang' -Token $svP2Token -Body @{
        maDanhMucKyNang = $MaKyNangSeed; mucDo = 8
    }
    Test-Case -Name 'P3: trung danh muc ky nang -> 409' -Expected 409 -Actual $kyNangTrung.Status

    $xoaKyNang = Invoke-Api -Method DELETE -Path "/api/v1/ho-so-sinh-vien/ky-nang/$maKyNangCuaSv" -Token $svP2Token
    Test-Case -Name 'P3: xoa mem ky nang' -Expected 200 -Actual $xoaKyNang.Status

    $taoLaiKyNang = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/ky-nang' -Token $svP2Token -Body @{
        maDanhMucKyNang = $MaKyNangSeed; mucDo = 9
    }
    Test-Case -Name 'P3: khai lai ky nang da xoa' -Expected 201 -Actual $taoLaiKyNang.Status
    Test-Case -Name 'P3: khoi phuc dung ban ghi cu' -Expected $maKyNangCuaSv -Actual $taoLaiKyNang.Content.data.maKyNang

    $taoKinhNghiem = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/kinh-nghiem' -Token $svP2Token -Body @{
        tenCongTy = 'Cong ty ABC'; viTriLamViec = 'Thuc tap sinh'
        tuNgay = '2025-06-01'; denNgay = '2025-08-31'
    }
    Test-Case -Name 'P3: SV them kinh nghiem' -Expected 201 -Actual $taoKinhNghiem.Status
    $maKinhNghiem = $taoKinhNghiem.Content.data.maKinhNghiem

    $suaKinhNghiem = Invoke-Api -Method PUT -Path "/api/v1/ho-so-sinh-vien/kinh-nghiem/$maKinhNghiem" -Token $svP2Token -Body @{
        tenCongTy = 'Cong ty ABC'; viTriLamViec = 'Junior Developer'
    }
    Test-Case -Name 'P3: sua kinh nghiem' -Expected 200 -Actual $suaKinhNghiem.Status

    $saiNgayKinhNghiem = Invoke-Api -Method POST -Path '/api/v1/ho-so-sinh-vien/kinh-nghiem' -Token $svP2Token -Body @{
        tenCongTy = 'Cong ty XYZ'; tuNgay = '2026-01-01'; denNgay = '2025-01-01'
    }
    Test-Case -Name 'P3: ngay ket thuc truoc bat dau -> 422' -Expected 422 -Actual $saiNgayKinhNghiem.Status

    $xoaKinhNghiem = Invoke-Api -Method DELETE -Path "/api/v1/ho-so-sinh-vien/kinh-nghiem/$maKinhNghiem" -Token $svP2Token
    Test-Case -Name 'P3: xoa mem kinh nghiem' -Expected 200 -Actual $xoaKinhNghiem.Status

    # -----------------------------------------------------------------------
    # 11. P4 — rubric & chấm điểm
    # -----------------------------------------------------------------------
    Write-Section '11. P4 - rubric, cham diem, chot/khoa diem, dashboard & CSV'

    # Tài khoản giảng viên thứ 2 (không phụ trách phiên) để kiểm tra DataScope
    $EmailGvP4 = 'gvp4@gv.ute.udn.vn'
    $taoGvP4 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Giang Vien P4'
        email  = $EmailGvP4
        vaiTro = 'GiangVien'
        hoSo   = @{ maSoGiangVien = 'GVP4001'; boMon = 'CNPM'; soSinhVienToiDa = 10 }
    }
    Test-Case -Name 'P4: tao tai khoan giang vien P4' -Expected 201 -Actual $taoGvP4.Status

    $gvP4Login1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvP4; matKhau = 'Abc123456@' }
    $gvP4DoiMk = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvP4Login1.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'GiangVienP4@2026'
    }
    Test-Case -Name 'P4: GV P4 doi mat khau lan dau' -Expected 200 -Actual $gvP4DoiMk.Status

    $gvP4Login2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $EmailGvP4; matKhau = 'GiangVienP4@2026' }
    $gvP4Token = $gvP4Login2.Content.data.accessToken
    $maGiangVienP4 = Get-SqlScalar "SELECT ma_giang_vien FROM giang_vien WHERE ma_so_giang_vien = 'GVP4001';"
    Test-Truthy -Name 'P4: tim duoc ma giang vien P4' -Actual $maGiangVienP4

    # --- P4.1 bộ rubric ---
    $dsRubric = Invoke-Api -Method GET -Path "/api/v1/rubrics?maDot=$maDotTest" -Token $adminToken
    Test-Case -Name 'P4: danh sach rubric cua dot' -Expected 200 -Actual $dsRubric.Status

    $rubricSaiTong = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'DN'; tenBo = 'Rubric sai tong'
        tieuChis = @(
            @{ tenTieuChi = 'A'; trongSo = 50 },
            @{ tenTieuChi = 'B'; trongSo = 40 }
        )
    }
    Test-Case -Name 'P4: tong trong so 90 -> 422' -Expected 422 -Actual $rubricSaiTong.Status

    $rubricSaiLoai = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'XYZ'; tenBo = 'Rubric sai loai'
        tieuChis = @(@{ tenTieuChi = 'A'; trongSo = 100 })
    }
    Test-Case -Name 'P4: loai rubric khong hop le -> 422' -Expected 422 -Actual $rubricSaiLoai.Status

    $rubricTrungTen = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'DN'; tenBo = 'Rubric trung ten'
        tieuChis = @(
            @{ tenTieuChi = 'Thai do'; trongSo = 50 },
            @{ tenTieuChi = ' thai do '; trongSo = 50 }
        )
    }
    Test-Case -Name 'P4: ten tieu chi trung -> 422' -Expected 422 -Actual $rubricTrungTen.Status

    $rubricBangSv = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $svP2Token -Body @{
        maDot = $maDotTest; loai = 'DN'; tenBo = 'SV tao rubric'
        tieuChis = @(@{ tenTieuChi = 'A'; trongSo = 100 })
    }
    Test-Case -Name 'P4: SV tao rubric -> 403' -Expected 403 -Actual $rubricBangSv.Status

    $rubricBangGv = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $gvP3Token -Body @{
        maDot = $maDotTest; loai = 'GV'; tenBo = 'GV tao rubric'
        tieuChis = @(@{ tenTieuChi = 'A'; trongSo = 100 })
    }
    Test-Case -Name 'P4: GV tao rubric -> 403' -Expected 403 -Actual $rubricBangGv.Status

    $taoRubricDn = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'DN'; tenBo = 'Rubric doanh nghiep P4'
        tieuChis = @(
            @{ tenTieuChi = 'Thai do'; trongSo = 30 },
            @{ tenTieuChi = 'Ky nang'; trongSo = 40 },
            @{ tenTieuChi = 'Ket qua'; trongSo = 30 }
        )
    }
    Test-Case -Name 'P4: tao rubric DN' -Expected 201 -Actual $taoRubricDn.Status
    $maBoDn = $taoRubricDn.Content.data.maBoRubric
    $tcDn = $taoRubricDn.Content.data.tieuChis
    Test-Case -Name 'P4: rubric DN tong trong so 100' -Expected 100 -Actual $taoRubricDn.Content.data.tongTrongSo
    Test-Case -Name 'P4: rubric DN co 3 tieu chi' -Expected 3 -Actual $taoRubricDn.Content.data.soTieuChi
    Test-Case -Name 'P4: rubric DN chua duoc dung' -Expected $false -Actual $taoRubricDn.Content.data.daSuDung

    $chiTietRubric = Invoke-Api -Method GET -Path "/api/v1/rubrics/$maBoDn" -Token $adminToken
    Test-Case -Name 'P4: chi tiet rubric' -Expected 200 -Actual $chiTietRubric.Status
    Test-Case -Name 'P4: chi tiet tra du 3 tieu chi' -Expected 3 -Actual $chiTietRubric.Content.data.tieuChis.Count

    $tieuChiVuot = Invoke-Api -Method POST -Path "/api/v1/rubrics/$maBoDn/tieu-chi" -Token $adminToken -Body @{
        tenTieuChi = 'Tieu chi vuot'; trongSo = 10
    }
    Test-Case -Name 'P4: them tieu chi vuot 100 -> 422' -Expected 422 -Actual $tieuChiVuot.Status

    $suaTieuChi = Invoke-Api -Method PUT -Path "/api/v1/rubrics/$maBoDn/tieu-chi/$($tcDn[0].maTieuChi)" -Token $adminToken -Body @{
        tenTieuChi = 'Thai do (sua)'; trongSo = 30; thuTu = 1
    }
    Test-Case -Name 'P4: sua ten tieu chi' -Expected 200 -Actual $suaTieuChi.Status

    $taoRubricGv = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'GV'; tenBo = 'Rubric giang vien P4'
        tieuChis = @(
            @{ tenTieuChi = 'Bao cao'; trongSo = 50 },
            @{ tenTieuChi = 'Bao ve'; trongSo = 50 }
        )
    }
    Test-Case -Name 'P4: tao rubric GV' -Expected 201 -Actual $taoRubricGv.Status
    $maBoGv = $taoRubricGv.Content.data.maBoRubric
    $tcGv = $taoRubricGv.Content.data.tieuChis

    $rubricTam = Invoke-Api -Method POST -Path '/api/v1/rubrics' -Token $adminToken -Body @{
        maDot = $maDotTest; loai = 'DN'; tenBo = 'Rubric tam de xoa'
        tieuChis = @(@{ tenTieuChi = 'Duy nhat'; trongSo = 100 })
    }
    Test-Case -Name 'P4: tao rubric tam' -Expected 201 -Actual $rubricTam.Status
    $xoaRubricTam = Invoke-Api -Method DELETE -Path "/api/v1/rubrics/$($rubricTam.Content.data.maBoRubric)" -Token $adminToken
    Test-Case -Name 'P4: xoa rubric chua dung' -Expected 200 -Actual $xoaRubricTam.Status

    # Ngung hoat dong -> khong cham duoc; bat lai -> cham duoc
    $ngungRubricGv = Invoke-Api -Method PATCH -Path "/api/v1/rubrics/$maBoGv/trang-thai" -Token $adminToken -Body @{ trangThai = 'NgungHoatDong' }
    Test-Case -Name 'P4: ngung hoat dong rubric GV' -Expected 200 -Actual $ngungRubricGv.Status

    $diemGv50 = @(
        @{ maTieuChi = $tcGv[0].maTieuChi; diem = 9 },
        @{ maTieuChi = $tcGv[1].maTieuChi; diem = 9 }
    )
    $chamKhiNgung = Invoke-Api -Method POST -Path '/api/v1/danh-gia-san-pham' -Token $gvP3Token -Body @{
        maPhien = $maPhien; maBoRubric = $maBoGv; diemChiTiet = $diemGv50
    }
    Test-Case -Name 'P4: cham bang rubric da ngung -> 409' -Expected 409 -Actual $chamKhiNgung.Status

    $batLaiRubricGv = Invoke-Api -Method PATCH -Path "/api/v1/rubrics/$maBoGv/trang-thai" -Token $adminToken -Body @{ trangThai = 'DangHoatDong' }
    Test-Case -Name 'P4: bat lai rubric GV' -Expected 200 -Actual $batLaiRubricGv.Status

    # --- P4.2 doanh nghiệp chấm quá trình ---
    $diemDn79 = @(
        @{ maTieuChi = $tcDn[0].maTieuChi; diem = 8 },
        @{ maTieuChi = $tcDn[1].maTieuChi; diem = 7 },
        @{ maTieuChi = $tcDn[2].maTieuChi; diem = 9 }
    )
    $diemDn80 = @(
        @{ maTieuChi = $tcDn[0].maTieuChi; diem = 8 },
        @{ maTieuChi = $tcDn[1].maTieuChi; diem = 8 },
        @{ maTieuChi = $tcDn[2].maTieuChi; diem = 8 }
    )

    $chamThieu = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $dnToken -Body @{
        maPhien = $maPhien; maBoRubric = $maBoDn; diemChiTiet = @(@{ maTieuChi = $tcDn[0].maTieuChi; diem = 8 })
    }
    Test-Case -Name 'P4: cham thieu tieu chi -> 422' -Expected 422 -Actual $chamThieu.Status

    $chamVuotDiem = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $dnToken -Body @{
        maPhien = $maPhien; maBoRubric = $maBoDn
        diemChiTiet = @(
            @{ maTieuChi = $tcDn[0].maTieuChi; diem = 11 },
            @{ maTieuChi = $tcDn[1].maTieuChi; diem = 8 },
            @{ maTieuChi = $tcDn[2].maTieuChi; diem = 8 }
        )
    }
    Test-Case -Name 'P4: diem tieu chi > 10 -> 422' -Expected 422 -Actual $chamVuotDiem.Status

    $chamSaiLoai = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $dnToken -Body @{
        maPhien = $maPhien; maBoRubric = $maBoGv; diemChiTiet = $diemGv50
    }
    Test-Case -Name 'P4: cham DN bang rubric GV -> 422' -Expected 422 -Actual $chamSaiLoai.Status

    $chamBangGv = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $gvP3Token -Body @{
        maPhien = $maPhien; maBoRubric = $maBoDn; diemChiTiet = $diemDn79
    }
    Test-Case -Name 'P4: GV cham phieu DN -> 403' -Expected 403 -Actual $chamBangGv.Status

    $chamBangSv = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $svP2Token -Body @{
        maPhien = $maPhien; maBoRubric = $maBoDn; diemChiTiet = $diemDn79
    }
    Test-Case -Name 'P4: SV cham phieu DN -> 403' -Expected 403 -Actual $chamBangSv.Status

    $chamPhienSai = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $dnToken -Body @{
        maPhien = '11111111-0000-0000-0000-000000000000'; maBoRubric = $maBoDn; diemChiTiet = $diemDn79
    }
    Test-Case -Name 'P4: cham phien khong ton tai -> 404' -Expected 404 -Actual $chamPhienSai.Status

    $chamDn = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $dnToken -Body @{
        maPhien = $maPhien; maBoRubric = $maBoDn; diemChiTiet = $diemDn79; nhanXet = 'Sinh vien tich cuc'
    }
    Test-Case -Name 'P4: DN cham diem thuc tap' -Expected 201 -Actual $chamDn.Status
    $maDanhGiaDn = $chamDn.Content.data.maDanhGia
    Test-Case -Name 'P4: diem DN = 79' -Expected 79 -Actual $chamDn.Content.data.diemTong
    Test-Case -Name 'P4: phieu DN DaCham' -Expected 'DaCham' -Actual $chamDn.Content.data.trangThai
    Test-Case -Name 'P4: phieu DN luu chi tiet 3 tieu chi' -Expected 3 -Actual $chamDn.Content.data.diemChiTiet.Count

    $chamDnLan2 = Invoke-Api -Method POST -Path '/api/v1/danh-gia-thuc-tap' -Token $dnToken -Body @{
        maPhien = $maPhien; maBoRubric = $maBoDn; diemChiTiet = $diemDn79
    }
    Test-Case -Name 'P4: cham DN lan 2 -> 409' -Expected 409 -Actual $chamDnLan2.Status

    $suaDn = Invoke-Api -Method PUT -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn" -Token $dnToken -Body @{
        maBoRubric = $maBoDn; diemChiTiet = $diemDn80; nhanXet = 'Cap nhat diem'
    }
    Test-Case -Name 'P4: DN sua diem truoc xac nhan' -Expected 200 -Actual $suaDn.Status
    Test-Case -Name 'P4: diem DN sau sua = 80' -Expected 80 -Actual $suaDn.Content.data.diemTong

    $xemPhieuBangGvKhac = Invoke-Api -Method GET -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn" -Token $gvP4Token
    Test-Case -Name 'P4: GV khac xem phieu DN -> 404' -Expected 404 -Actual $xemPhieuBangGvKhac.Status

    $dsPhieuGvKhac = Invoke-Api -Method GET -Path '/api/v1/danh-gia-thuc-tap' -Token $gvP4Token
    Test-Case -Name 'P4: DataScope GV khac thay 0 phieu' -Expected 0 -Actual $dsPhieuGvKhac.Content.data.totalItems

    $xacNhanBangGv = Invoke-Api -Method PATCH -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn/xac-nhan" -Token $gvP3Token -Body @{ xacNhan = $true }
    Test-Case -Name 'P4: GV xac nhan phieu DN -> 403' -Expected 403 -Actual $xacNhanBangGv.Status

    $xacNhanDn = Invoke-Api -Method PATCH -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn/xac-nhan" -Token $adminToken -Body @{
        xacNhan = $true; ghiChu = 'Da kiem tra'
    }
    Test-Case -Name 'P4: giao vu xac nhan phieu DN' -Expected 200 -Actual $xacNhanDn.Status
    Test-Case -Name 'P4: phieu DN DaXacNhan' -Expected 'DaXacNhan' -Actual $xacNhanDn.Content.data.trangThai

    $suaSauXacNhan = Invoke-Api -Method PUT -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn" -Token $dnToken -Body @{
        maBoRubric = $maBoDn; diemChiTiet = $diemDn79
    }
    Test-Case -Name 'P4: sua phieu da xac nhan -> 409' -Expected 409 -Actual $suaSauXacNhan.Status

    $xoaPhieuDaXacNhan = Invoke-Api -Method DELETE -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn" -Token $adminToken
    Test-Case -Name 'P4: xoa phieu da xac nhan -> 409' -Expected 409 -Actual $xoaPhieuDaXacNhan.Status

    $boXacNhan = Invoke-Api -Method PATCH -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn/xac-nhan" -Token $adminToken -Body @{
        xacNhan = $false; ghiChu = 'Cho sua lai'
    }
    Test-Case -Name 'P4: bo xac nhan phieu DN' -Expected 200 -Actual $boXacNhan.Status
    Test-Case -Name 'P4: phieu DN quay lai DaCham' -Expected 'DaCham' -Actual $boXacNhan.Content.data.trangThai

    $xacNhanLaiDn = Invoke-Api -Method PATCH -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn/xac-nhan" -Token $adminToken -Body @{ xacNhan = $true }
    Test-Case -Name 'P4: xac nhan lai phieu DN' -Expected 200 -Actual $xacNhanLaiDn.Status

    # --- P4.3 giảng viên chấm sản phẩm ---
    $chamSpGvKhac = Invoke-Api -Method POST -Path '/api/v1/danh-gia-san-pham' -Token $gvP4Token -Body @{
        maPhien = $maPhien; maBoRubric = $maBoGv; diemChiTiet = $diemGv50
    }
    Test-Case -Name 'P4: GV khong phu trach cham san pham -> 404' -Expected 404 -Actual $chamSpGvKhac.Status

    $chamSpMentor = Invoke-Api -Method POST -Path '/api/v1/danh-gia-san-pham' -Token $dnToken -Body @{
        maPhien = $maPhien; maBoRubric = $maBoGv; diemChiTiet = $diemGv50
    }
    Test-Case -Name 'P4: mentor cham san pham -> 403' -Expected 403 -Actual $chamSpMentor.Status

    $chamSp = Invoke-Api -Method POST -Path '/api/v1/danh-gia-san-pham' -Token $gvP3Token -Body @{
        maPhien = $maPhien; maBoRubric = $maBoGv; diemChiTiet = $diemGv50; nhanXet = 'San pham tot'
    }
    Test-Case -Name 'P4: GV cham diem san pham' -Expected 201 -Actual $chamSp.Status
    $maDanhGiaSp = $chamSp.Content.data.maDanhGia
    Test-Case -Name 'P4: diem san pham = 90' -Expected 90 -Actual $chamSp.Content.data.diemTong
    Test-Case -Name 'P4: phieu GV DaCham' -Expected 'DaCham' -Actual $chamSp.Content.data.trangThai

    $chamSpLan2 = Invoke-Api -Method POST -Path '/api/v1/danh-gia-san-pham' -Token $gvP3Token -Body @{
        maPhien = $maPhien; maBoRubric = $maBoGv; diemChiTiet = $diemGv50
    }
    Test-Case -Name 'P4: cham san pham lan 2 -> 409' -Expected 409 -Actual $chamSpLan2.Status

    $suaRubricDaDung = Invoke-Api -Method PUT -Path "/api/v1/rubrics/$maBoDn" -Token $adminToken -Body @{ tenBo = 'Doi ten rubric da dung' }
    Test-Case -Name 'P4: sua rubric da dung -> 409' -Expected 409 -Actual $suaRubricDaDung.Status

    $xoaRubricDaDung = Invoke-Api -Method DELETE -Path "/api/v1/rubrics/$maBoDn" -Token $adminToken
    Test-Case -Name 'P4: xoa rubric da dung -> 409' -Expected 409 -Actual $xoaRubricDaDung.Status

    # --- P4.4 chốt điểm tổng kết ---
    $phienChuaCham = Invoke-Api -Method POST -Path '/api/v1/phien-ojt' -Token $adminToken -Body @{
        maDot = $maDotTest
        maSinhVien = 'aaaaaaaa-0000-0000-0000-000000000001'
        maDoanhNghiep = $MaDoanhNghiepSeed
        maGiangVien = $maGiangVienP3
        viTriThucTap = 'Chua cham diem'
    }
    Test-Case -Name 'P4: tao phien thu 2 chua cham' -Expected 201 -Actual $phienChuaCham.Status
    $maPhien2 = $phienChuaCham.Content.data.maPhien

    $chotThieu = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $gvP3Token -Body @{ maPhien = $maPhien2 }
    Test-Case -Name 'P4: chot khi thieu phieu cham -> 409' -Expected 409 -Actual $chotThieu.Status

    $chotBangSv = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $svP2Token -Body @{ maPhien = $maPhien }
    Test-Case -Name 'P4: SV chot diem -> 403' -Expected 403 -Actual $chotBangSv.Status

    $chotBangMentor = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $dnToken -Body @{ maPhien = $maPhien }
    Test-Case -Name 'P4: mentor chot diem -> 403' -Expected 403 -Actual $chotBangMentor.Status

    $chotBangGvKhac = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $gvP4Token -Body @{ maPhien = $maPhien }
    Test-Case -Name 'P4: GV khong phu trach chot -> 404' -Expected 404 -Actual $chotBangGvKhac.Status

    $chot = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $gvP3Token -Body @{ maPhien = $maPhien }
    Test-Case -Name 'P4: GV phu trach chot diem' -Expected 201 -Actual $chot.Status
    $maDiem = $chot.Content.data.maDiem
    Test-Case -Name 'P4: diem tu dong 30/70 = 87' -Expected 87 -Actual $chot.Content.data.diemTongTuDong
    Test-Case -Name 'P4: diem cuoi cung = 87' -Expected 87 -Actual $chot.Content.data.diemCuoiCung
    Test-Case -Name 'P4: xep loai A' -Expected 'A' -Actual $chot.Content.data.xepLoai
    Test-Case -Name 'P4: diem chua khoa' -Expected 'ChuaKhoa' -Actual $chot.Content.data.trangThaiKhoa

    $chotLai = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $gvP3Token -Body @{ maPhien = $maPhien }
    Test-Case -Name 'P4: chot lai khi chua khoa' -Expected 201 -Actual $chotLai.Status
    Test-Case -Name 'P4: chot lai van 87 diem' -Expected 87 -Actual $chotLai.Content.data.diemCuoiCung

    # --- P4.5 giảng viên ghi đè điểm ---
    $dieuChinhThieuLyDo = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/dieu-chinh" -Token $gvP3Token -Body @{
        diemTongDieuChinh = 65
    }
    Test-Case -Name 'P4: dieu chinh thieu ly do -> 422' -Expected 422 -Actual $dieuChinhThieuLyDo.Status

    $dieuChinhVuot = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/dieu-chinh" -Token $gvP3Token -Body @{
        diemTongDieuChinh = 120; lyDoSuaDiem = 'Vuot thang'
    }
    Test-Case -Name 'P4: dieu chinh > 100 -> 422' -Expected 422 -Actual $dieuChinhVuot.Status

    $dieuChinh = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/dieu-chinh" -Token $gvP3Token -Body @{
        diemTongDieuChinh = 65; lyDoSuaDiem = 'Sinh vien vi pham noi quy'
    }
    Test-Case -Name 'P4: GV ghi de diem' -Expected 200 -Actual $dieuChinh.Status
    Test-Case -Name 'P4: diem cuoi cung theo ghi de = 65' -Expected 65 -Actual $dieuChinh.Content.data.diemCuoiCung
    Test-Case -Name 'P4: xep loai C sau ghi de' -Expected 'C' -Actual $dieuChinh.Content.data.xepLoai

    $boDieuChinh = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/dieu-chinh" -Token $gvP3Token -Body @{}
    Test-Case -Name 'P4: bo dieu chinh diem' -Expected 200 -Actual $boDieuChinh.Status
    Test-Case -Name 'P4: bo dieu chinh quay ve 87' -Expected 87 -Actual $boDieuChinh.Content.data.diemCuoiCung

    # --- P4.6 công bố: SV chỉ thấy điểm sau khi khóa ---
    $svXemTruocKhoa = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/cua-toi?maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P4: SV xem diem truoc khi khoa -> 404' -Expected 404 -Actual $svXemTruocKhoa.Status

    $xemDiemBangGvKhac = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/$maDiem" -Token $gvP4Token
    Test-Case -Name 'P4: GV khac xem diem -> 404' -Expected 404 -Actual $xemDiemBangGvKhac.Status

    $khoaBangGv = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/khoa" -Token $gvP3Token -Body @{ ghiChu = 'GV tu khoa' }
    Test-Case -Name 'P4: GV khoa diem -> 403' -Expected 403 -Actual $khoaBangGv.Status

    $khoa = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/khoa" -Token $adminToken -Body @{ ghiChu = 'Cong bo dot test' }
    Test-Case -Name 'P4: giao vu khoa/cong bo diem' -Expected 200 -Actual $khoa.Status
    Test-Case -Name 'P4: diem DaKhoa' -Expected 'DaKhoa' -Actual $khoa.Content.data.trangThaiKhoa
    Test-Truthy -Name 'P4: co ngay khoa' -Actual $khoa.Content.data.ngayKhoa

    $khoaLan2 = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/khoa" -Token $adminToken -Body @{}
    Test-Case -Name 'P4: khoa lan 2 -> 409' -Expected 409 -Actual $khoaLan2.Status

    $svXemSauKhoa = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/cua-toi?maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P4: SV xem diem sau khi khoa' -Expected 200 -Actual $svXemSauKhoa.Status
    Test-Case -Name 'P4: SV thay diem 87' -Expected 87 -Actual $svXemSauKhoa.Content.data.diemCuoiCung
    Test-Case -Name 'P4: SV thay xep loai A' -Expected 'A' -Actual $svXemSauKhoa.Content.data.xepLoai

    $svDsDiem = Invoke-Api -Method GET -Path '/api/v1/diem-tong-ket' -Token $svP2Token
    Test-Case -Name 'P4: SV chi thay 1 diem da khoa' -Expected 1 -Actual $svDsDiem.Content.data.totalItems

    $suaDnSauKhoa = Invoke-Api -Method PUT -Path "/api/v1/danh-gia-thuc-tap/$maDanhGiaDn" -Token $dnToken -Body @{
        maBoRubric = $maBoDn; diemChiTiet = $diemDn79
    }
    Test-Case -Name 'P4: sua phieu DN sau khi khoa -> 409' -Expected 409 -Actual $suaDnSauKhoa.Status

    $dieuChinhSauKhoa = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/dieu-chinh" -Token $gvP3Token -Body @{
        diemTongDieuChinh = 70; lyDoSuaDiem = 'Sau khoa'
    }
    Test-Case -Name 'P4: dieu chinh sau khi khoa -> 409' -Expected 409 -Actual $dieuChinhSauKhoa.Status

    $chotLaiSauKhoa = Invoke-Api -Method POST -Path '/api/v1/diem-tong-ket/chot' -Token $gvP3Token -Body @{ maPhien = $maPhien }
    Test-Case -Name 'P4: chot lai sau khi khoa -> 409' -Expected 409 -Actual $chotLaiSauKhoa.Status

    $moKhoaBangGv = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/mo-khoa" -Token $gvP3Token -Body @{ ghiChu = 'GV mo khoa' }
    Test-Case -Name 'P4: GV mo khoa -> 403' -Expected 403 -Actual $moKhoaBangGv.Status

    $moKhoa = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/mo-khoa" -Token $adminToken -Body @{ ghiChu = 'Mo khoa de sua' }
    Test-Case -Name 'P4: giao vu mo khoa diem' -Expected 200 -Actual $moKhoa.Status
    Test-Case -Name 'P4: diem quay lai ChuaKhoa' -Expected 'ChuaKhoa' -Actual $moKhoa.Content.data.trangThaiKhoa

    $svXemSauMoKhoa = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/cua-toi?maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P4: SV khong thay diem sau khi mo khoa -> 404' -Expected 404 -Actual $svXemSauMoKhoa.Status

    $khoaLai = Invoke-Api -Method PATCH -Path "/api/v1/diem-tong-ket/$maDiem/khoa" -Token $adminToken -Body @{ ghiChu = 'Cong bo lai' }
    Test-Case -Name 'P4: khoa lai diem' -Expected 200 -Actual $khoaLai.Status

    # --- P4.7 dashboard & xuất CSV ---
    $dashboardKhongToken = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/dashboard?maDot=$maDotTest"
    Test-Case -Name 'P4: dashboard khong token -> 401' -Expected 401 -Actual $dashboardKhongToken.Status

    $dashboardSv = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/dashboard?maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P4: SV xem dashboard -> 403' -Expected 403 -Actual $dashboardSv.Status

    $dashboard = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/dashboard?maDot=$maDotTest" -Token $adminToken
    Test-Case -Name 'P4: dashboard dot' -Expected 200 -Actual $dashboard.Status
    Test-Case -Name 'P4: dashboard tong SV = 2' -Expected 2 -Actual $dashboard.Content.data.tongSinhVien
    Test-Case -Name 'P4: dashboard da chot = 1' -Expected 1 -Actual $dashboard.Content.data.daChot
    Test-Case -Name 'P4: dashboard chua chot = 1' -Expected 1 -Actual $dashboard.Content.data.chuaChot
    Test-Case -Name 'P4: dashboard diem TB = 87' -Expected 87 -Actual $dashboard.Content.data.diemTrungBinh
    Test-Case -Name 'P4: dashboard so dat = 1' -Expected 1 -Actual $dashboard.Content.data.soDat
    Test-Case -Name 'P4: dashboard ty le dat = 100' -Expected 100 -Actual $dashboard.Content.data.tyLeDat
    Test-Case -Name 'P4: dashboard da khoa = 1' -Expected 1 -Actual $dashboard.Content.data.daKhoa

    $dashboardDotSai = Invoke-Api -Method GET -Path '/api/v1/diem-tong-ket/dashboard?maDot=11111111-0000-0000-0000-000000000000' -Token $adminToken
    Test-Case -Name 'P4: dashboard dot khong ton tai -> 404' -Expected 404 -Actual $dashboardDotSai.Status

    $csvGv = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/xuat-csv?maDot=$maDotTest" -Token $gvP3Token
    Test-Case -Name 'P4: GV xuat CSV -> 403' -Expected 403 -Actual $csvGv.Status

    $csvSv = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/xuat-csv?maDot=$maDotTest" -Token $svP2Token
    Test-Case -Name 'P4: SV xuat CSV -> 403' -Expected 403 -Actual $csvSv.Status

    $csvDotSai = Invoke-Api -Method GET -Path '/api/v1/diem-tong-ket/xuat-csv?maDot=11111111-0000-0000-0000-000000000000' -Token $adminToken
    Test-Case -Name 'P4: CSV dot khong ton tai -> 404' -Expected 404 -Actual $csvDotSai.Status

    $csvResp = Invoke-WebRequest -Uri "$BaseUrl/api/v1/diem-tong-ket/xuat-csv?maDot=$maDotTest" `
        -Headers @{ Authorization = "Bearer $adminToken" } -UseBasicParsing -TimeoutSec 30
    Test-Case -Name 'P4: xuat CSV bang giao vu' -Expected 200 -Actual ([int]$csvResp.StatusCode)
    Test-Truthy -Name 'P4: CSV dung content-type' -Actual ($csvResp.Headers['Content-Type'] -match 'text/csv')
    Test-Truthy -Name 'P4: CSV co BOM UTF-8' -Actual ($csvResp.Content[0] -eq [char]0xFEFF)
    Test-Truthy -Name 'P4: CSV co dong tieu de' -Actual ($csvResp.Content -match 'Ma sinh vien')
    Test-Truthy -Name 'P4: CSV co diem 87.00' -Actual ($csvResp.Content -match '87\.00')

    $dsDiemAdmin = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket?maDot=$maDotTest&xepLoai=A" -Token $adminToken
    Test-Case -Name 'P4: loc diem theo xep loai A' -Expected 1 -Actual $dsDiemAdmin.Content.data.totalItems

    $chiTietDiem = Invoke-Api -Method GET -Path "/api/v1/diem-tong-ket/$maDiem" -Token $adminToken
    Test-Case -Name 'P4: chi tiet diem tong ket' -Expected 200 -Actual $chiTietDiem.Status
    Test-Case -Name 'P4: chi tiet co ten giang vien' -Expected 'Giang Vien P3' -Actual $chiTietDiem.Content.data.tenGiangVien

    # -------------------------------------------------------------------
    # P5.1 - thong bao trong ung dung + email MailHog
    # -------------------------------------------------------------------
    Write-Section '12. P5 - thong bao, audit log, Redis'

    $svIdP5 = $svLogin2.Content.data.maNguoiDung

    $guiTb = Invoke-Api -Method POST -Path '/api/v1/thong-bao' -Token $adminToken -Body @{
        maNguoiDung = $svIdP5
        tieuDe      = 'Thong bao P5'
        noiDung     = 'Noi dung thong bao P5'
        urlDiDen    = '/test'
    }
    Test-Case -Name 'P5: admin gui thong bao' -Expected 201 -Actual $guiTb.Status
    $maTbP5 = $guiTb.Content.data.thongBaos[0].maThongBao
    Test-Truthy -Name 'P5: thong bao co ma' -Actual $maTbP5

    $tbCuaSv = Invoke-Api -Method GET -Path '/api/v1/thong-bao?page=1&pageSize=100' -Token $svP2Token
    Test-Case -Name 'P5: SV xem danh sach thong bao' -Expected 200 -Actual $tbCuaSv.Status
    $tbTimThay = @($tbCuaSv.Content.data.items | Where-Object { $_.maThongBao -eq $maTbP5 }).Count
    Test-Case -Name 'P5: SV thay thong bao vua gui' -Expected 1 -Actual $tbTimThay

    $tbCongBo = @($tbCuaSv.Content.data.items | Where-Object { $_.loaiSuKien -eq 'CongBoDiem' }).Count
    Test-Truthy -Name 'P5: co thong bao cong bo diem tu dong' -Actual ($tbCongBo -ge 1)

    $tbGuiMail = $guiTb.Content.data.thongBaos[0].daGuiMail
    Test-Case -Name 'P5: thong bao da gui mail qua MailHog' -Expected $true -Actual $tbGuiMail

    $tbChiTiet = Invoke-Api -Method GET -Path "/api/v1/thong-bao/$maTbP5" -Token $svP2Token
    Test-Case -Name 'P5: SV xem chi tiet thong bao' -Expected 200 -Actual $tbChiTiet.Status

    $tbNguoiKhac = Invoke-Api -Method GET -Path "/api/v1/thong-bao/$maTbP5" -Token $gvP3Token
    Test-Case -Name 'P5: nguoi khac xem thong bao -> 404' -Expected 404 -Actual $tbNguoiKhac.Status

    $soChuaDoc = Invoke-Api -Method GET -Path '/api/v1/thong-bao/so-chua-doc' -Token $svP2Token
    Test-Case -Name 'P5: dem thong bao chua doc' -Expected 200 -Actual $soChuaDoc.Status
    Test-Truthy -Name 'P5: so chua doc > 0' -Actual ($soChuaDoc.Content.data.soChuaDoc -gt 0)

    $danhDau = Invoke-Api -Method PATCH -Path "/api/v1/thong-bao/$maTbP5/da-doc" -Token $svP2Token
    Test-Case -Name 'P5: danh dau da doc' -Expected 200 -Actual $danhDau.Status
    Test-Case -Name 'P5: da doc = true' -Expected $true -Actual $danhDau.Content.data.daDoc

    $danhDauTatCa = Invoke-Api -Method PATCH -Path '/api/v1/thong-bao/da-doc-tat-ca' -Token $svP2Token
    Test-Case -Name 'P5: danh dau tat ca da doc' -Expected 200 -Actual $danhDauTatCa.Status
    $demSau = Invoke-Api -Method GET -Path '/api/v1/thong-bao/so-chua-doc' -Token $svP2Token
    Test-Case -Name 'P5: chua doc = 0 sau khi danh dau tat ca' -Expected 0 -Actual $demSau.Content.data.soChuaDoc

    $svGuiTb = Invoke-Api -Method POST -Path '/api/v1/thong-bao' -Token $svP2Token -Body @{
        maNguoiDung = $svIdP5; tieuDe = 'A'; noiDung = 'B'
    }
    Test-Case -Name 'P5: SV gui thong bao -> 403' -Expected 403 -Actual $svGuiTb.Status

    $guiVaiTro = Invoke-Api -Method POST -Path '/api/v1/thong-bao' -Token $adminToken -Body @{
        vaiTro = 'SinhVien'; tieuDe = 'Thong bao chung P5'; noiDung = 'Noi dung chung'
    }
    Test-Case -Name 'P5: gui thong bao theo vai tro' -Expected 201 -Actual $guiVaiTro.Status
    Test-Truthy -Name 'P5: gui theo vai tro co nguoi nhan' -Actual ($guiVaiTro.Content.data.soNguoiNhan -ge 1)

    $guiNguoiLa = Invoke-Api -Method POST -Path '/api/v1/thong-bao' -Token $adminToken -Body @{
        maNguoiDung = '11111111-0000-0000-0000-000000000000'; tieuDe = 'A'; noiDung = 'B'
    }
    Test-Case -Name 'P5: gui nguoi khong ton tai -> 404' -Expected 404 -Actual $guiNguoiLa.Status

    $guiThieuNguoiNhan = Invoke-Api -Method POST -Path '/api/v1/thong-bao' -Token $adminToken -Body @{
        tieuDe = 'A'; noiDung = 'B'
    }
    Test-Case -Name 'P5: thieu nguoi nhan -> 422' -Expected 422 -Actual $guiThieuNguoiNhan.Status

    $tbKhongToken = Invoke-Api -Method GET -Path '/api/v1/thong-bao'
    Test-Case -Name 'P5: thong bao khong token -> 401' -Expected 401 -Actual $tbKhongToken.Status

    $xoaTb = Invoke-Api -Method DELETE -Path "/api/v1/thong-bao/$maTbP5" -Token $svP2Token
    Test-Case -Name 'P5: SV xoa mem thong bao' -Expected 200 -Actual $xoaTb.Status
    $tbSauXoa = Invoke-Api -Method GET -Path "/api/v1/thong-bao/$maTbP5" -Token $svP2Token
    Test-Case -Name 'P5: thong bao da xoa -> 404' -Expected 404 -Actual $tbSauXoa.Status

    # --- Nhac han nop truoc 3 ngay ---
    $hanNopP5 = (Get-Date).ToUniversalTime().AddDays(2).ToString('o')
    $taoLichP5 = Invoke-Api -Method POST -Path '/api/v1/lich-bao-cao' -Token $adminToken -Body @{
        maDot  = $maDotTest
        loai   = 'BieuMauKy'
        tieuDe = 'Nop bieu mau P5'
        hanNop = $hanNopP5
    }
    Test-Case -Name 'P5: tao lich sap het han' -Expected 201 -Actual $taoLichP5.Status

    $nhac1 = Invoke-Api -Method POST -Path '/api/v1/thong-bao/nhac-han-nop' -Token $adminToken
    Test-Case -Name 'P5: chay job nhac han nop' -Expected 200 -Actual $nhac1.Status
    Test-Truthy -Name 'P5: job tim thay lich sap het han' -Actual ($nhac1.Content.data.soLichSapHetHan -ge 1)
    Test-Truthy -Name 'P5: job da gui thong bao nhac han' -Actual ($nhac1.Content.data.soThongBaoDaGui -ge 1)

    $nhac2 = Invoke-Api -Method POST -Path '/api/v1/thong-bao/nhac-han-nop' -Token $adminToken
    Test-Case -Name 'P5: chay lai job khong gui trung' -Expected 0 -Actual $nhac2.Content.data.soThongBaoDaGui

    $nhacBangSv = Invoke-Api -Method POST -Path '/api/v1/thong-bao/nhac-han-nop' -Token $svP2Token
    Test-Case -Name 'P5: SV chay job nhac han -> 403' -Expected 403 -Actual $nhacBangSv.Status

    # -------------------------------------------------------------------
    # P5.2 - audit log
    # -------------------------------------------------------------------
    # Tạo tài khoản Giáo vụ riêng (tài khoản seed đang bắt buộc đổi mật khẩu)
    $taoGvP5 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Giao Vu P5'
        email  = 'giaovup5@ute.udn.vn'
        vaiTro = 'GiaoVu'
        hoSo   = @{ maSoCanBo = 'GVUP5001'; boPhan = 'Phong Dao tao'; chucVu = 'Chuyen vien' }
    }
    Test-Case -Name 'P5: tao tai khoan giao vu' -Expected 201 -Actual $taoGvP5.Status

    $gvP5Login = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{
        email = 'giaovup5@ute.udn.vn'; matKhau = 'Abc123456@'
    }
    $doiMkGvP5 = Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $gvP5Login.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'GiaoVuP5@2026'
    }
    Test-Case -Name 'P5: giao vu doi mat khau lan dau' -Expected 200 -Actual $doiMkGvP5.Status

    $gvP5Login2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{
        email = 'giaovup5@ute.udn.vn'; matKhau = 'GiaoVuP5@2026'
    }
    Test-Case -Name 'P5: giao vu dang nhap lai' -Expected 200 -Actual $gvP5Login2.Status
    $gvP5Token = $gvP5Login2.Content.data.accessToken

    $auditP5 = Invoke-Api -Method GET -Path '/api/v1/nhat-ky-he-thong?page=1&pageSize=5&tenBang=diem_tong_ket&hanhDong=KHOA_DIEM' -Token $adminToken
    Test-Case -Name 'P5: admin tra cuu audit' -Expected 200 -Actual $auditP5.Status
    Test-Truthy -Name 'P5: audit loc theo bang + hanh dong' -Actual ($auditP5.Content.data.totalItems -ge 1)

    $maAuditP5 = $auditP5.Content.data.items[0].maNhatKy
    $auditChiTiet = Invoke-Api -Method GET -Path "/api/v1/nhat-ky-he-thong/$maAuditP5" -Token $adminToken
    Test-Case -Name 'P5: chi tiet audit' -Expected 200 -Actual $auditChiTiet.Status
    Test-Truthy -Name 'P5: audit co email nguoi thuc hien' -Actual $auditChiTiet.Content.data.emailNguoiDung

    $auditGvP5 = Invoke-Api -Method GET -Path '/api/v1/nhat-ky-he-thong' -Token $gvP5Token
    Test-Case -Name 'P5: giao vu tra cuu audit' -Expected 200 -Actual $auditGvP5.Status

    $auditSvP5 = Invoke-Api -Method GET -Path '/api/v1/nhat-ky-he-thong' -Token $svP2Token
    Test-Case -Name 'P5: SV tra cuu audit -> 403' -Expected 403 -Actual $auditSvP5.Status

    $auditSaiHanhDong = Invoke-Api -Method GET -Path '/api/v1/nhat-ky-he-thong?hanhDong=IN' -Token $adminToken
    Test-Case -Name 'P5: audit hanh dong sai -> 422' -Expected 422 -Actual $auditSaiHanhDong.Status

    # P5.3 - khoa dang nhap luu trong Redis (khong luu DB)
    $emailKhoaP5 = 'lockp5-' + (Get-Random -Maximum 99999) + '@sv.ute.udn.vn'
    for ($i = 1; $i -le 5; $i++) {
        Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $emailKhoaP5; matKhau = 'SaiMatKhau@1' } | Out-Null
    }
    $loginLan6 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = $emailKhoaP5; matKhau = 'SaiMatKhau@1' }
    Test-Case -Name 'P5: sai 5 lan -> lan 6 bi khoa 423' -Expected 423 -Actual $loginLan6.Status

    # -------------------------------------------------------------------
    # P3.1 đổi trạng thái phiên (đặt cuối vì rút là trạng thái kết thúc) ---
    $rutThieuLyDo = Invoke-Api -Method PATCH -Path "/api/v1/phien-ojt/$maPhien/trang-thai" -Token $adminToken -Body @{
        trangThai = 'Rut'
    }
    Test-Case -Name 'P3: rut thieu ly do -> 422' -Expected 422 -Actual $rutThieuLyDo.Status

    $rut = Invoke-Api -Method PATCH -Path "/api/v1/phien-ojt/$maPhien/trang-thai" -Token $adminToken -Body @{
        trangThai = 'Rut'; lyDoNghi = 'Chuyen huong nghe nghiep'
    }
    Test-Case -Name 'P3: rut thuc tap' -Expected 200 -Actual $rut.Status
    Test-Case -Name 'P3: phien trang thai Rut' -Expected 'Rut' -Actual $rut.Content.data.trangThai

    $hoanThanhSauRut = Invoke-Api -Method PATCH -Path "/api/v1/phien-ojt/$maPhien/trang-thai" -Token $adminToken -Body @{
        trangThai = 'DaHoanThanh'
    }
    Test-Case -Name 'P3: Rut -> DaHoanThanh -> 409' -Expected 409 -Actual $hoanThanhSauRut.Status

    # -----------------------------------------------------------------------
    # 10. HR / Mentor trong doanh nghiệp
    # -----------------------------------------------------------------------
    Write-Section '10. HR / Mentor trong doanh nghiep'

    $taoHr = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'HR Test'
        email  = 'hrtest@gmail.com'
        vaiTro = 'NhanVienDN'
        hoSo   = @{ maDoanhNghiep = $MaDoanhNghiepSeed; chucDanh = 'Chuyen vien tuyen dung'; vaiTroNoiBo = 'HR' }
    }
    Test-Case -Name 'HR/Mentor: tao tai khoan HR' -Expected 201 -Actual $taoHr.Status

    $taoMentor = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Mentor Test'
        email  = 'mentortest@gmail.com'
        vaiTro = 'NhanVienDN'
        hoSo   = @{ maDoanhNghiep = $MaDoanhNghiepSeed; chucDanh = 'Truong nhom'; vaiTroNoiBo = 'Mentor' }
    }
    Test-Case -Name 'HR/Mentor: tao tai khoan Mentor' -Expected 201 -Actual $taoMentor.Status

    $taoVaiTroSai = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Nhan vien sai'
        email  = 'hrtestsai@gmail.com'
        vaiTro = 'NhanVienDN'
        hoSo   = @{ maDoanhNghiep = $MaDoanhNghiepSeed; chucDanh = 'X'; vaiTroNoiBo = 'KeToan' }
    }
    Test-Case -Name 'HR/Mentor: loai nhan vien sai -> 422' -Expected 422 -Actual $taoVaiTroSai.Status

    $hrLogin1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'hrtest@gmail.com'; matKhau = 'Abc123456@' }
    Test-Case -Name 'HR/Mentor: HR dang nhap' -Expected 200 -Actual $hrLogin1.Status
    Test-Case -Name 'HR/Mentor: login tra vaiTroNoiBo HR' -Expected 'HR' -Actual $hrLogin1.Content.data.vaiTroNoiBo
    Test-Truthy -Name 'HR/Mentor: login tra maNhanVien' -Actual ($hrLogin1.Content.data.maNhanVien)
    $maHrNv = $hrLogin1.Content.data.maNhanVien
    Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $hrLogin1.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'HrTest@2026'
    } | Out-Null
    $hrLogin2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'hrtest@gmail.com'; matKhau = 'HrTest@2026' }
    Test-Case -Name 'HR/Mentor: HR dang nhap lai' -Expected 200 -Actual $hrLogin2.Status
    $hrToken = $hrLogin2.Content.data.accessToken

    $mentorLogin1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'mentortest@gmail.com'; matKhau = 'Abc123456@' }
    Test-Case -Name 'HR/Mentor: Mentor dang nhap' -Expected 200 -Actual $mentorLogin1.Status
    Test-Case -Name 'HR/Mentor: login tra vaiTroNoiBo Mentor' -Expected 'Mentor' -Actual $mentorLogin1.Content.data.vaiTroNoiBo
    $maMentorNv = $mentorLogin1.Content.data.maNhanVien
    Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $mentorLogin1.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'MentorTest@2026'
    } | Out-Null
    $mentorLogin2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'mentortest@gmail.com'; matKhau = 'MentorTest@2026' }
    Test-Case -Name 'HR/Mentor: Mentor dang nhap lai' -Expected 200 -Actual $mentorLogin2.Status
    $mentorToken = $mentorLogin2.Content.data.accessToken

    # HR đăng bài, mentor không được đăng bài
    $hrTaoBai = Invoke-Api -Method POST -Path '/api/v1/bai-tuyen-dung' -Token $hrToken -Body @{
        maDot = $maDotTest; tenViTri = 'Thuc tap HR/Mentor'; soLuong = 1
    }
    Test-Case -Name 'HR/Mentor: HR dang bai' -Expected 201 -Actual $hrTaoBai.Status
    Test-Case -Name 'HR/Mentor: bai luu HR phu trach' -Expected $maHrNv -Actual $hrTaoBai.Content.data.maHrPhuTrach
    Test-Case -Name 'HR/Mentor: bai tra ten HR' -Expected 'HR Test' -Actual $hrTaoBai.Content.data.tenHrPhuTrach
    $maBaiHr = $hrTaoBai.Content.data.maBai

    $mentorTaoBai = Invoke-Api -Method POST -Path '/api/v1/bai-tuyen-dung' -Token $mentorToken -Body @{
        maDot = $maDotTest; tenViTri = 'Mentor dang bai'; soLuong = 1
    }
    Test-Case -Name 'HR/Mentor: Mentor dang bai -> 403' -Expected 403 -Actual $mentorTaoBai.Status

    $duyetBaiHr = Invoke-Api -Method PATCH -Path "/api/v1/bai-tuyen-dung/$maBaiHr/duyet" -Token $adminToken
    Test-Case -Name 'HR/Mentor: giao vu duyet bai cua HR' -Expected 200 -Actual $duyetBaiHr.Status

    $dsMentor = Invoke-Api -Method GET -Path '/api/v1/ung-tuyen/mentor' -Token $hrToken
    Test-Case -Name 'HR/Mentor: HR xem danh sach mentor' -Expected 200 -Actual $dsMentor.Status
    Test-Truthy -Name 'HR/Mentor: danh sach co mentor test' -Actual ($dsMentor.Content.data | Where-Object { $_.maNhanVien -eq $maMentorNv })

    # Sinh viên mới: tạo CV rồi nộp vào bài của HR
    $taoSvP6 = Invoke-Api -Method POST -Path '/api/v1/nguoi-dung' -Token $adminToken -Body @{
        hoTen  = 'Sinh Vien P6'
        email  = 'svp6@sv.ute.udn.vn'
        vaiTro = 'SinhVien'
        hoSo   = @{ maSoSinhVien = '2112999'; lop = '21CNTT1'; nganhHoc = 'Cong nghe thong tin' }
    }
    Test-Case -Name 'HR/Mentor: tao sinh vien P6' -Expected 201 -Actual $taoSvP6.Status

    $svP6Login1 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'svp6@sv.ute.udn.vn'; matKhau = 'Abc123456@' }
    Invoke-Api -Method POST -Path '/api/v1/auth/doi-mat-khau' -Token $svP6Login1.Content.data.accessToken -Body @{
        matKhauCu = 'Abc123456@'; matKhauMoi = 'SvP6@2026'
    } | Out-Null
    $svP6Login2 = Invoke-Api -Method POST -Path '/api/v1/auth/login' -Body @{ email = 'svp6@sv.ute.udn.vn'; matKhau = 'SvP6@2026' }
    Test-Case -Name 'HR/Mentor: SV P6 dang nhap' -Expected 200 -Actual $svP6Login2.Status
    $svP6Token = $svP6Login2.Content.data.accessToken

    $cvP6 = Invoke-Api -Method POST -Path '/api/v1/ho-so-ca-nhan' -Token $svP6Token -Body @{
        tieuDe = 'CV ung tuyen HR/Mentor'; viTriMongMuon = 'Thuc tap sinh Backend'
    }
    Test-Case -Name 'HR/Mentor: SV tao CV' -Expected 201 -Actual $cvP6.Status
    $maCvP6 = $cvP6.Content.data.maHoSoCaNhan

    $nopP6 = Invoke-Api -Method POST -Path '/api/v1/ung-tuyen' -Token $svP6Token -Body @{
        maBai = $maBaiHr; maHoSoCaNhan = $maCvP6
    }
    Test-Case -Name 'HR/Mentor: SV nop ho so' -Expected 201 -Actual $nopP6.Status
    $maHoSoP6 = $nopP6.Content.data.maHoSo

    # Mentor chưa được gán -> không thấy hồ sơ
    $mentorDsTruoc = Invoke-Api -Method GET -Path '/api/v1/ung-tuyen?page=1&pageSize=50' -Token $mentorToken
    Test-Case -Name 'HR/Mentor: Mentor chua thay ho so chua gan' -Expected 0 -Actual $mentorDsTruoc.Content.data.totalItems

    $ganMentor = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSoP6/gan-mentor" -Token $hrToken -Body @{ maMentor = $maMentorNv }
    Test-Case -Name 'HR/Mentor: HR gan mentor' -Expected 200 -Actual $ganMentor.Status
    Test-Case -Name 'HR/Mentor: ho so luu mentor' -Expected $maMentorNv -Actual $ganMentor.Content.data.maMentor
    Test-Truthy -Name 'HR/Mentor: co ngay gan mentor' -Actual ($ganMentor.Content.data.ngayGanMentor)

    $mentorDsSau = Invoke-Api -Method GET -Path '/api/v1/ung-tuyen?page=1&pageSize=50' -Token $mentorToken
    Test-Case -Name 'HR/Mentor: Mentor thay dung 1 ho so' -Expected 1 -Actual $mentorDsSau.Content.data.totalItems
    Test-Case -Name 'HR/Mentor: ho so mentor thay dung mentor' -Expected $maMentorNv -Actual $mentorDsSau.Content.data.items[0].maMentor

    $hrDsHoSo = Invoke-Api -Method GET -Path '/api/v1/ung-tuyen?page=1&pageSize=50' -Token $hrToken
    Test-Truthy -Name 'HR/Mentor: HR thay toan bo ho so cua DN' -Actual ($hrDsHoSo.Content.data.totalItems -ge 1)

    $mentorGan = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSoP6/gan-mentor" -Token $mentorToken -Body @{ maMentor = $maMentorNv }
    Test-Case -Name 'HR/Mentor: Mentor gan mentor -> 403' -Expected 403 -Actual $mentorGan.Status

    $ganNguoiChiHr = Invoke-Api -Method PATCH -Path "/api/v1/ung-tuyen/$maHoSoP6/gan-mentor" -Token $hrToken -Body @{ maMentor = $maHrNv }
    Test-Case -Name 'HR/Mentor: gan nguoi chi la HR -> 422' -Expected 422 -Actual $ganNguoiChiHr.Status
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

        try {
            $redisKeys = docker exec -i ojt_redis redis-cli --scan --pattern 'ojt:*' 2>$null
            if ($redisKeys) {
                $redisKeys | ForEach-Object { docker exec -i ojt_redis redis-cli DEL $_ 2>&1 | Out-Null }
            }
            Write-Host '  [OK] Da don khoa Redis' -ForegroundColor Green
        }
        catch {
            Write-Host "  [CANH BAO] Khong don duoc Redis: $($_.Exception.Message)" -ForegroundColor Yellow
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
