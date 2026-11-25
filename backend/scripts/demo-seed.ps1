# ============================================================================
# demo-seed.ps1 - Tao du lieu demo cho giao dien (CHI dung cho moi truong dev).
#
# Chay sau khi da nap schema.sql + seed.sql va API dang chay:
#   powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\demo-seed.ps1
#
# Script di qua dung luong nghiep vu that (goi API nhu nguoi dung):
#   HR dang bai tuyen dung -> duyet / tra ve -> SV ung tuyen -> HR moi phong van
#   -> HR tiep nhan + gan mentor -> phien OJT -> mentor duyet nhat ky -> bai nop
#   -> mentor/GV cham diem -> chot + ghi de + khoa diem -> to trinh DN ngoai
#   -> ho so SV -> thong bao.
#
# Script co the chay lai: moi buoc deu kiem tra du lieu da co truoc khi tao.
# Luu y: cac tai khoan seed nghiep vu (tru admin) dang bat buoc doi mat khau lan
# dau nen phai tat co phai_doi_mat_khau truoc khi chay script (xem README muc du lieu demo).
# ============================================================================

[CmdletBinding()]
param(
    [string]$BaseUrl = 'http://localhost:5080',
    [string]$AdminMatKhau = 'Abc123456@',
    [string]$NgayPhongVan = '2026-11-20T09:00:00'
)

$ErrorActionPreference = 'Stop'
$api = "$BaseUrl/api/v1"
$dataPath = Join-Path $PSScriptRoot 'demo-data.json'
$duLieu = [IO.File]::ReadAllText($dataPath, [Text.Encoding]::UTF8) | ConvertFrom-Json

$script:soLoi = 0

function Login {
    param([string]$email, [string]$matKhau)
    $body = @{ email = $email; matKhau = $matKhau } | ConvertTo-Json
    $res = Invoke-RestMethod -Method Post -Uri "$api/auth/login" `
        -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($body))
    if (-not $res.success) { throw "Dang nhap that bai: $email" }
    return $res.data
}

function Goi {
    param(
        [string]$method,
        [string]$path,
        [string]$token,
        $body,
        [switch]$ImLang
    )
    $headers = @{ 'Accept' = 'application/json' }
    if ($token) { $headers['Authorization'] = "Bearer $token" }
    $thongSo = @{
        Method          = $method
        Uri             = "$api$path"
        Headers         = $headers
        UseBasicParsing = $true
    }
    if ($null -ne $body) {
        $json = if ($body -is [string]) { $body } else { $body | ConvertTo-Json -Depth 10 }
        $thongSo['ContentType'] = 'application/json; charset=utf-8'
        $thongSo['Body'] = [Text.Encoding]::UTF8.GetBytes($json)
    }
    try {
        $res = Invoke-WebRequest @thongSo
        $obj = $res.Content | ConvertFrom-Json
        if (-not $obj.success) {
            if (-not $ImLang) { Write-Host ("  [X] {0} {1} -> {2}" -f $method, $path, $obj.message) -ForegroundColor Red }
            $script:soLoi++
            return $null
        }
        if (-not $ImLang) { Write-Host ("  [OK] {0} {1}" -f $method, $path) -ForegroundColor Green }
        if ($obj.data -is [array]) { return ,$obj.data }
        return $obj.data
    }
    catch {
        $chiTiet = $_.Exception.Message
        try {
            $stream = $_.Exception.Response.GetResponseStream()
            if ($stream) {
                $reader = New-Object IO.StreamReader($stream)
                $noiDungLoi = $reader.ReadToEnd()
                $reader.Dispose()
                $loi = $noiDungLoi | ConvertFrom-Json
                if ($loi.message) { $chiTiet = $loi.message }
                if ($loi.errors) {
                    $chiTiet = "$chiTiet " + (($loi.errors.PSObject.Properties | ForEach-Object {
                        "$($_.Name): $($_.Value -join ', ')"
                    }) -join '; ')
                }
            }
        }
        catch {
            if ($_.ErrorDetails -and $_.ErrorDetails.Message) { $chiTiet = $_.ErrorDetails.Message }
        }
        if (-not $ImLang) { Write-Host ("  [X] {0} {1} -> {2}" -f $method, $path, $chiTiet) -ForegroundColor Red }
        $script:soLoi++
        return $null
    }
}

# Lay toan bo phan tu cua mot endpoint phan trang (im lang)
function LayHet {
    param([string]$path, [string]$token)
    $kq = Goi 'GET' $path $token $null -ImLang
    if ($null -eq $kq) { return @() }
    if ($kq.PSObject.Properties.Name -contains 'items') { return @($kq.items) }
    return @($kq)
}

Write-Host '=== 1. Dang nhap 5 vai tro ===' -ForegroundColor Cyan
$admin  = Login 'admin@ute.udn.vn'    $AdminMatKhau
$gv     = Login 'gv001@gv.ute.udn.vn' 'Abc123456@'
$hr     = Login 'hr01@gmail.com'      'Abc123456@'
$mentor = Login 'mentor01@gmail.com'  'Abc123456@'
$sv     = Login 'sv001@sv.ute.udn.vn' 'Abc123456@'

# ID co dinh trong seed.sql
$maDot         = 'ffffffff-0000-0000-0000-000000000001'
$maSinhVien    = 'aaaaaaaa-0000-0000-0000-000000000001'
$maGiangVien   = 'bbbbbbbb-0000-0000-0000-000000000001'
$maNhanVien    = 'dddddddd-0000-0000-0000-000000000001'
$maDoanhNghiep = 'eeeeeeee-0000-0000-0000-000000000001'
$rubricDn      = '10000000-0000-0000-0000-000000000001'
$rubricGv      = '20000000-0000-0000-0000-000000000002'

Write-Host '=== 2. Bai tuyen dung: tao 3 bai, duyet 1, tra ve 1 ===' -ForegroundColor Cyan
$dsBai = LayHet "/bai-tuyen-dung?page=1&pageSize=100&maDot=$maDot" $hr.accessToken
function TimBai($ten) { return ($dsBai | Where-Object { $_.tenViTri -eq $ten } | Select-Object -First 1) }

$bai1 = TimBai $duLieu.bai1.tenViTri
if (-not $bai1) {
    $bai1 = Goi 'POST' '/bai-tuyen-dung' $hr.accessToken $duLieu.bai1
}
else { Write-Host '  [..] Bai 1 da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

if ($bai1 -and $bai1.trangThaiDuyet -eq 'ChoDuyet') {
    Goi 'PATCH' "/bai-tuyen-dung/$($bai1.maBai)/duyet" $admin.accessToken $null | Out-Null
}

$bai2 = TimBai $duLieu.bai2.tenViTri
if (-not $bai2) {
    $bai2 = Goi 'POST' '/bai-tuyen-dung' $hr.accessToken $duLieu.bai2
}
else { Write-Host '  [..] Bai 2 da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

if ($bai2 -and $bai2.trangThaiDuyet -eq 'ChoDuyet') {
    Goi 'PATCH' "/bai-tuyen-dung/$($bai2.maBai)/tra-ve" $admin.accessToken @{
        lyDo = 'Bổ sung mô tả công việc chi tiết hơn.'
    } | Out-Null
}

$bai3 = TimBai $duLieu.bai3.tenViTri
if (-not $bai3) {
    $bai3 = Goi 'POST' '/bai-tuyen-dung' $hr.accessToken $duLieu.bai3
}
else { Write-Host '  [..] Bai 3 da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

Write-Host '=== 3. Sinh vien ung tuyen + doanh nghiep moi phong van / tiep nhan ===' -ForegroundColor Cyan
$hoSo = $null
if ($bai1) {
    $dsCv = Goi 'GET' '/ho-so-ca-nhan' $sv.accessToken $null -ImLang
    $cv = $dsCv | Select-Object -First 1
    if (-not $cv) {
        $cv = Goi 'POST' '/ho-so-ca-nhan' $sv.accessToken @{
            tieuDe        = 'CV Backend .NET'
            viTriMongMuon = 'Thuc tap sinh Backend'
            thuGioiThieu  = 'Sinh vien nam cuoi nganh CNTT, yeu thich ASP.NET Core va co so du lieu quan he.'
            maKyNangs     = @()
            maKinhNghiems = @()
            maChungChis   = @()
        }
    }
    else { Write-Host '  [..] Ho so ca nhan (CV) da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

    $dsHoSo = LayHet '/ung-tuyen?page=1&pageSize=100' $sv.accessToken
    $hoSo = $dsHoSo | Where-Object { $_.maBai -eq $bai1.maBai } | Select-Object -First 1
    if (-not $hoSo) {
        $hoSo = Goi 'POST' '/ung-tuyen' $sv.accessToken @{
            maBai        = $bai1.maBai
            maHoSoCaNhan = if ($cv) { $cv.maHoSoCaNhan } else { $null }
        }
    }
    else { Write-Host '  [..] Ho so ung tuyen da ton tai, bo qua nop moi.' -ForegroundColor DarkGray }
}
if ($hoSo -and $hoSo.trangThai -eq 'ChoDuyet') {
    Goi 'PATCH' "/ung-tuyen/$($hoSo.maHoSo)/moi-phong-van" $hr.accessToken @{
        ngayPhongVan = $NgayPhongVan
        hinhThuc     = 'ONLINE'
        ghiChu       = 'Phong van qua Google Meet, 30 phut.'
    } | Out-Null
}
if ($hoSo -and $hoSo.trangThai -in @('ChoDuyet', 'MoiPV')) {
    Goi 'PATCH' "/ung-tuyen/$($hoSo.maHoSo)/ket-qua" $hr.accessToken @{
        tiepNhan       = $true
        ketQuaPhongVan = 'Dat yeu cau, nhan sinh vien thuc tap.'
        maMentor       = $maNhanVien
    } | Out-Null
}

Write-Host '=== 4. Phien OJT ===' -ForegroundColor Cyan
$dsPhien = LayHet "/phien-ojt?page=1&pageSize=100&maDot=$maDot" $admin.accessToken
$phien = $dsPhien | Where-Object { $_.maSinhVien -eq $maSinhVien } | Select-Object -First 1
if (-not $phien) {
    $phien = Goi 'POST' '/phien-ojt' $admin.accessToken @{
        maDot          = $maDot
        maSinhVien     = $maSinhVien
        maDoanhNghiep  = $maDoanhNghiep
        maNhanVien     = $maNhanVien
        maGiangVien    = $maGiangVien
        maHoSoUngTuyen = if ($hoSo) { $hoSo.maHoSo } else { $null }
        viTriThucTap   = 'Thuc tap sinh Backend .NET'
        ngayBatDau     = '2026-11-01'
        ngayKetThuc    = '2027-01-15'
        ghiChu         = 'Sinh vien thuc tap tai van phong cong ty.'
    }
}
else { Write-Host '  [..] Phien OJT da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

Write-Host '=== 5. Nhat ky tuan: SV nop 2 tuan, mentor duyet tuan 1, GV danh gia ===' -ForegroundColor Cyan
if ($phien) {
    $dsNhatKy = LayHet "/nhat-ky-tuan?page=1&pageSize=100&maPhien=$($phien.maPhien)" $sv.accessToken

    $nk1 = $dsNhatKy | Where-Object { $_.tuan -eq $duLieu.nhatKy1.tuan } | Select-Object -First 1
    if (-not $nk1) {
        $nk1 = Goi 'POST' '/nhat-ky-tuan' $sv.accessToken ([ordered]@{
            maPhien         = $phien.maPhien
            tuan            = $duLieu.nhatKy1.tuan
            noiDungCongViec = $duLieu.nhatKy1.noiDungCongViec
            thanhTichDuoc   = $duLieu.nhatKy1.thanhTichDuoc
            vanDeKhoKhan    = $duLieu.nhatKy1.vanDeKhoKhan
            keHoachTuanSau  = $duLieu.nhatKy1.keHoachTuanSau
            urlFileKy       = $duLieu.nhatKy1.urlFileKy
        })
    }
    else { Write-Host '  [..] Nhat ky tuan 1 da ton tai, bo qua nop moi.' -ForegroundColor DarkGray }

    $nk2 = $dsNhatKy | Where-Object { $_.tuan -eq $duLieu.nhatKy2.tuan } | Select-Object -First 1
    if (-not $nk2) {
        Goi 'POST' '/nhat-ky-tuan' $sv.accessToken ([ordered]@{
            maPhien         = $phien.maPhien
            tuan            = $duLieu.nhatKy2.tuan
            noiDungCongViec = $duLieu.nhatKy2.noiDungCongViec
            thanhTichDuoc   = $duLieu.nhatKy2.thanhTichDuoc
            vanDeKhoKhan    = $duLieu.nhatKy2.vanDeKhoKhan
            keHoachTuanSau  = $duLieu.nhatKy2.keHoachTuanSau
            urlFileKy       = $duLieu.nhatKy2.urlFileKy
        }) | Out-Null
    }
    else { Write-Host '  [..] Nhat ky tuan 2 da ton tai, bo qua nop moi.' -ForegroundColor DarkGray }

    if ($nk1 -and $nk1.trangThaiDuyet -eq 'ChoDuyet') {
        Goi 'PATCH' "/nhat-ky-tuan/$($nk1.maNhatKy)/duyet" $mentor.accessToken @{
            duyet   = $true
            danhGia = 8
            nhanXet = 'Tiep thu nhanh, ghi chep day du.'
        } | Out-Null
    }
    if ($nk1 -and $null -eq $nk1.danhGiaGiangVien) {
        Goi 'PATCH' "/nhat-ky-tuan/$($nk1.maNhatKy)/danh-gia" $gv.accessToken @{
            danhGia = 8
            nhanXet = 'Noi dung ro rang, can bo sung so lieu minh chung.'
        } | Out-Null
    }
}

Write-Host '=== 6. Lich bao cao + bai nop ===' -ForegroundColor Cyan
$dsLich = LayHet "/lich-bao-cao?page=1&pageSize=100&maDot=$maDot" $admin.accessToken
if (-not ($dsLich | Where-Object { $_.loai -eq 'BaoCao' })) {
    Goi 'POST' '/lich-bao-cao' $admin.accessToken $duLieu.lichBaoCao | Out-Null
}
else { Write-Host '  [..] Lich BaoCao da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

if (-not ($dsLich | Where-Object { $_.loai -eq 'DeCuong' })) {
    Goi 'POST' '/lich-bao-cao' $admin.accessToken $duLieu.lichDeCuong | Out-Null
}
else { Write-Host '  [..] Lich DeCuong da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

# Lich BieuMauKy dang trong thoi gian nop -> dung de demo nop bai
$lichNopBai = $dsLich | Where-Object { $_.loai -eq 'BieuMauKy' } | Select-Object -First 1
if (-not $lichNopBai) {
    $lichNopBai = Goi 'POST' '/lich-bao-cao' $admin.accessToken $duLieu.lichBieuMau
}
else { Write-Host '  [..] Lich BieuMauKy da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

if ($phien -and $lichNopBai) {
    $dsBaiNop = LayHet "/bai-nop?page=1&pageSize=100&maPhien=$($phien.maPhien)" $sv.accessToken
    $baiNop = $dsBaiNop | Where-Object { $_.maLich -eq $lichNopBai.maLich } | Select-Object -First 1
    if (-not $baiNop) {
        $baiNop = Goi 'POST' '/bai-nop' $sv.accessToken ([ordered]@{
            maPhien    = $phien.maPhien
            maLich     = $lichNopBai.maLich
            tenGocFile = $duLieu.baiNop.tenGocFile
            urlFile    = $duLieu.baiNop.urlFile
        })
    }
    else { Write-Host '  [..] Bai nop da ton tai, bo qua nop moi.' -ForegroundColor DarkGray }

    if ($baiNop -and $null -eq $baiNop.diem) {
        Goi 'PATCH' "/bai-nop/$($baiNop.maBaiNop)/cham" $gv.accessToken @{
            diem    = 8.5
            nhanXet = 'Bao cao day du, dat yeu cau.'
        } | Out-Null
    }
}

Write-Host '=== 7. Cham diem: phieu DN, phieu GV, chot, ghi de, khoa ===' -ForegroundColor Cyan
if ($phien) {
    $phieuDn = LayHet "/danh-gia-thuc-tap?page=1&pageSize=100&maPhien=$($phien.maPhien)" $mentor.accessToken
    if ($phieuDn.Count -eq 0) {
        Goi 'POST' '/danh-gia-thuc-tap' $mentor.accessToken ([ordered]@{
            maPhien     = $phien.maPhien
            maBoRubric  = $rubricDn
            diemChiTiet = $duLieu.danhGiaDn.diemChiTiet
            nhanXet     = $duLieu.danhGiaDn.nhanXet
        }) | Out-Null
    }
    else { Write-Host '  [..] Phieu cham doanh nghiep da ton tai, bo qua cham moi.' -ForegroundColor DarkGray }

    $phieuGv = LayHet "/danh-gia-san-pham?page=1&pageSize=100&maPhien=$($phien.maPhien)" $gv.accessToken
    if ($phieuGv.Count -eq 0) {
        Goi 'POST' '/danh-gia-san-pham' $gv.accessToken ([ordered]@{
            maPhien     = $phien.maPhien
            maBoRubric  = $rubricGv
            diemChiTiet = $duLieu.danhGiaGv.diemChiTiet
            nhanXet     = $duLieu.danhGiaGv.nhanXet
        }) | Out-Null
    }
    else { Write-Host '  [..] Phieu cham giang vien da ton tai, bo qua cham moi.' -ForegroundColor DarkGray }

    $dsDiem = LayHet "/diem-tong-ket?page=1&pageSize=100&maDot=$maDot" $admin.accessToken
    $diemCuaSv = $dsDiem | Where-Object { $_.maPhien -eq $phien.maPhien } | Select-Object -First 1
    if (-not $diemCuaSv) {
        $diemCuaSv = Goi 'POST' '/diem-tong-ket/chot' $gv.accessToken @{ maPhien = $phien.maPhien }
    }
    else { Write-Host '  [..] Diem tong ket da ton tai, bo qua chot.' -ForegroundColor DarkGray }

    if ($diemCuaSv -and $diemCuaSv.trangThaiKhoa -eq 'ChuaKhoa') {
        if ($null -eq $diemCuaSv.diemTongDieuChinh) {
            Goi 'PATCH' "/diem-tong-ket/$($diemCuaSv.maDiem)/dieu-chinh" $gv.accessToken @{
                diemTongDieuChinh = 87.5
                lyDoSuaDiem       = 'Cộng điểm tinh thần học hỏi và đóng góp tích cực cho nhóm.'
            } | Out-Null
        }
        Goi 'PATCH' "/diem-tong-ket/$($diemCuaSv.maDiem)/khoa" $admin.accessToken @{
            ghiChu = 'Cong bo diem dot HK1 2026-2027.'
        } | Out-Null
    }
}

Write-Host '=== 8. To trinh doanh nghiep ngoai + duyet ===' -ForegroundColor Cyan
$dsToTrinh = LayHet "/to-trinh-dn-ngoai?page=1&pageSize=100&maDot=$maDot" $sv.accessToken
$toTrinh = $dsToTrinh | Where-Object { $_.tenDoanhNghiep -eq $duLieu.toTrinh.tenDoanhNghiep } | Select-Object -First 1
if (-not $toTrinh) {
    $toTrinh = Goi 'POST' '/to-trinh-dn-ngoai' $sv.accessToken $duLieu.toTrinh
}
else { Write-Host '  [..] To trinh da ton tai, bo qua nop moi.' -ForegroundColor DarkGray }

if ($toTrinh -and $toTrinh.trangThaiDuyet -eq 'ChoDuyet') {
    Goi 'PATCH' "/to-trinh-dn-ngoai/$($toTrinh.maToTrinh)/duyet" $admin.accessToken @{
        duyet         = $true
        ghiChuKiemTra = 'Ho so hop le, da tao doanh nghiep tu thong tin to trinh.'
    } | Out-Null
}

Write-Host '=== 9. Ho so sinh vien: chung chi, ky nang, kinh nghiem ===' -ForegroundColor Cyan
$dsChungChi = LayHet '/ho-so-sinh-vien/chung-chi' $sv.accessToken
$chungChi = $dsChungChi | Where-Object { $_.tenChungChi -eq $duLieu.chungChi.tenChungChi } | Select-Object -First 1
if (-not $chungChi) { $chungChi = Goi 'POST' '/ho-so-sinh-vien/chung-chi' $sv.accessToken $duLieu.chungChi }
else { Write-Host '  [..] Chung chi da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

if ($chungChi -and $chungChi.trangThaiXacMinh -eq 'ChoXacMinh') {
    Goi 'PATCH' "/ho-so-sinh-vien/chung-chi/$($chungChi.maChungChi)/xac-minh" $admin.accessToken @{
        duyet  = $true
        ghiChu = 'Da doi chieu ban scan.'
    } | Out-Null
}

# Chung chi thu 2 de nguyen trang thai ChoXacMinh -> demo man hinh xac minh
if (-not ($dsChungChi | Where-Object { $_.tenChungChi -eq $duLieu.chungChi2.tenChungChi })) {
    Goi 'POST' '/ho-so-sinh-vien/chung-chi' $sv.accessToken $duLieu.chungChi2 | Out-Null
}
else { Write-Host '  [..] Chung chi thu 2 da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

$dsKyNang = LayHet '/ho-so-sinh-vien/ky-nang' $sv.accessToken
if (-not ($dsKyNang | Where-Object { $_.maDanhMucKyNang -eq $duLieu.kyNang.maDanhMucKyNang })) {
    Goi 'POST' '/ho-so-sinh-vien/ky-nang' $sv.accessToken $duLieu.kyNang | Out-Null
}
else { Write-Host '  [..] Ky nang da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

$dsKinhNghiem = LayHet '/ho-so-sinh-vien/kinh-nghiem' $sv.accessToken
if (-not ($dsKinhNghiem | Where-Object { $_.tenCongTy -eq $duLieu.kinhNghiem.tenCongTy })) {
    Goi 'POST' '/ho-so-sinh-vien/kinh-nghiem' $sv.accessToken $duLieu.kinhNghiem | Out-Null
}
else { Write-Host '  [..] Kinh nghiem da ton tai, bo qua tao moi.' -ForegroundColor DarkGray }

Write-Host '=== 10. Thong bao: gui thu cong + job nhac han + danh dau da doc ===' -ForegroundColor Cyan
Goi 'POST' '/thong-bao' $admin.accessToken $duLieu.thongBao | Out-Null
Goi 'POST' '/thong-bao/nhac-han-nop' $admin.accessToken $null | Out-Null
Goi 'PATCH' '/thong-bao/da-doc-tat-ca' $sv.accessToken $null | Out-Null

Write-Host ''
$mau = @(
    @('Do tuyen dung', '/dot-ojt'),
    @('Bai tuyen dung', '/bai-tuyen-dung'),
    @('Ho so ung tuyen', '/ung-tuyen'),
    @('Phien OJT', '/phien-ojt'),
    @('Nhat ky tuan', '/nhat-ky-tuan'),
    @('Lich bao cao', '/lich-bao-cao'),
    @('Bai nop', '/bai-nop'),
    @('To trinh DN ngoai', '/to-trinh-dn-ngoai'),
    @('Chung chi', '/ho-so-sinh-vien/chung-chi'),
    @('Ky nang', '/ho-so-sinh-vien/ky-nang'),
    @('Kinh nghiem', '/ho-so-sinh-vien/kinh-nghiem'),
    @('Phieu cham DN', '/danh-gia-thuc-tap'),
    @('Phieu cham GV', '/danh-gia-san-pham'),
    @('Diem tong ket', '/diem-tong-ket'),
    @('Thong bao (SV)', '/thong-bao'),
    @('Nhat ky he thong', '/nhat-ky-he-thong')
)
Write-Host '=== Tong so ban ghi hien co ===' -ForegroundColor Cyan
foreach ($m in $mau) {
    $token = if ($m[1] -eq '/thong-bao') { $sv.accessToken } else { $admin.accessToken }
    $kq = Goi 'GET' ("$($m[1])?page=1&pageSize=1") $token $null -ImLang
    if ($null -eq $kq) { continue }
    if ($kq -is [array]) {
        Write-Host ("  {0,-22} {1}" -f $m[0], $kq.Count)
    }
    elseif ($kq.PSObject.Properties.Name -contains 'totalItems') {
        Write-Host ("  {0,-22} {1}" -f $m[0], $kq.totalItems)
    }
    elseif ($null -ne $kq) {
        Write-Host ("  {0,-22} 1" -f $m[0])
    }
}

Write-Host ''
if ($script:soLoi -eq 0) {
    Write-Host 'HOAN TAT: tao du lieu demo thanh cong (0 loi).' -ForegroundColor Green
}
else {
    Write-Host ("HOAN TAT voi {0} loi - xem cac dong [X] o tren." -f $script:soLoi) -ForegroundColor Yellow
    exit 1
}
