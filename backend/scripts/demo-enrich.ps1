# ============================================================================
# demo-enrich.ps1 - Bo sung du lieu demo phong phu cho ban online.
#
# Chay sau demo-seed.ps1:
#   powershell -NoProfile -ExecutionPolicy Bypass -File backend\scripts\demo-enrich.ps1 `
#       -BaseUrl https://ojt-ute.vercel.app
#
# Script:
#   - Cap nhat CV SV001 (ky nang/kinh nghiem/chung chi) + tai file PDF that.
#   - Tao them 2 bai tuyen dung da duyet (Frontend, Data).
#   - Tao CV + ho so ung tuyen cho 6 sinh vien voi cac trang thai khac nhau.
#   - Tiep nhan 1 sinh vien va tao phien OJT (de mentor/GV co them du lieu).
#   - Chay lai an toan: bo qua ban ghi da co, chi chuyen trang thai con thieu.
# ============================================================================

[CmdletBinding()]
param(
    [string]$BaseUrl = 'https://ojt-ute.vercel.app',
    [string]$MatKhau = 'Abc123456@',
    [string]$PdfCv = ''
)

$ErrorActionPreference = 'Stop'
$api = "$BaseUrl/api/v1"
$dataPath = Join-Path $PSScriptRoot 'demo-enrich-data.json'
$duLieu = [IO.File]::ReadAllText($dataPath, [Text.Encoding]::UTF8) | ConvertFrom-Json

if (-not $PdfCv) {
    $PdfCv = Join-Path $PSScriptRoot 'demo-assets\cv-le-thi-sinh-vien.pdf'
}

$maDot         = 'ffffffff-0000-0000-0000-000000000001'
$maDoanhNghiep = 'eeeeeeee-0000-0000-0000-000000000001'
$maMentor      = 'dddddddd-0000-0000-0000-000000000001'
$maGiangVien   = 'bbbbbbbb-0000-0000-0000-000000000001'
$maSinhVien001 = 'aaaaaaaa-0000-0000-0000-000000000001'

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

function LayHet {
    param([string]$path, [string]$token)
    $kq = Goi 'GET' $path $token $null -ImLang
    if ($null -eq $kq) { return @() }
    if ($kq.PSObject.Properties.Name -contains 'items') { return @($kq.items) }
    return @($kq)
}

Write-Host '=== 1. Dang nhap ===' -ForegroundColor Cyan
$admin  = Login 'admin@ute.udn.vn' $MatKhau
$hr     = Login 'hr01@gmail.com' $MatKhau
$sv001  = Login 'sv001@sv.ute.udn.vn' $MatKhau

Write-Host '=== 2. Bo sung bai tuyen dung da duyet ===' -ForegroundColor Cyan
$dsBai = LayHet "/bai-tuyen-dung?page=1&pageSize=100&maDot=$maDot" $hr.accessToken

$baiTheoKey = @{}
$baiBackend = $dsBai | Where-Object { $_.tenViTri -like '*Backend*' -and $_.trangThaiDuyet -eq 'DaDuyet' } | Select-Object -First 1
if (-not $baiBackend) { throw 'Khong tim thay bai tuyen dung Backend da duyet.' }
$baiTheoKey['backend'] = $baiBackend

foreach ($p in $duLieu.postings) {
    $ten = $p.body.tenViTri
    $bai = $dsBai | Where-Object { $_.tenViTri -eq $ten } | Select-Object -First 1
    if (-not $bai) {
        $bai = Goi 'POST' '/bai-tuyen-dung' $hr.accessToken $p.body
        if ($bai) {
            Goi 'PATCH' "/bai-tuyen-dung/$($bai.maBai)/duyet" $admin.accessToken $null | Out-Null
            Write-Host ("  [OK] Da tao + duyet bai: {0}" -f $ten) -ForegroundColor Green
        }
    }
    elseif ($bai.trangThaiDuyet -eq 'ChoDuyet') {
        Goi 'PATCH' "/bai-tuyen-dung/$($bai.maBai)/duyet" $admin.accessToken $null | Out-Null
    }
    else {
        Write-Host ("  [..] Bai da ton tai: {0}" -f $ten) -ForegroundColor DarkGray
    }
    if ($bai) { $baiTheoKey[$p.key] = $bai }
}

Write-Host '=== 3. Cap nhat CV + file PDF cho SV001 ===' -ForegroundColor Cyan
$dsCv = LayHet '/ho-so-ca-nhan' $sv001.accessToken
$cv = $dsCv | Where-Object { $_.tieuDe -eq $duLieu.sv001.cvTitle } | Select-Object -First 1
if (-not $cv) { $cv = $dsCv | Select-Object -First 1 }

$dsKyNang = LayHet '/ho-so-sinh-vien/ky-nang' $sv001.accessToken
$dsKinhNghiem = LayHet '/ho-so-sinh-vien/kinh-nghiem' $sv001.accessToken
$dsChungChi = LayHet '/ho-so-sinh-vien/chung-chi' $sv001.accessToken

if ($cv) {
    $cvBody = @{
        tieuDe        = $duLieu.sv001.cvTitle
        viTriMongMuon = $duLieu.sv001.viTriMongMuon
        thuGioiThieu  = $duLieu.sv001.thuGioiThieu
        maKyNangs     = @($dsKyNang | ForEach-Object { $_.maKyNang })
        maKinhNghiems = @($dsKinhNghiem | ForEach-Object { $_.maKinhNghiem })
        maChungChis   = @($dsChungChi | ForEach-Object { $_.maChungChi })
    }
    Goi 'PUT' "/ho-so-ca-nhan/$($cv.maHoSoCaNhan)" $sv001.accessToken $cvBody | Out-Null

    if (Test-Path $PdfCv) {
        $out = & curl.exe -s -w "`nHTTP=%{http_code}" -X POST `
            "$api/ho-so-ca-nhan/$($cv.maHoSoCaNhan)/file-cv" `
            -H "Authorization: Bearer $($sv001.accessToken)" `
            -F "file=@$PdfCv;type=application/pdf"
        Write-Host ("  [OK] Upload CV PDF: {0}" -f (($out | Select-Object -Last 1))) -ForegroundColor Green
    }
    else {
        Write-Host ("  [X] Khong thay file PDF: {0}" -f $PdfCv) -ForegroundColor Red
        $script:soLoi++
    }
}

$kyNangCs = $dsKyNang | Where-Object { $_.maDanhMucKyNang -eq $duLieu.sv001.kyNangMaDanhMuc } | Select-Object -First 1
if ($kyNangCs) {
    Goi 'PUT' "/ho-so-sinh-vien/ky-nang/$($kyNangCs.maKyNang)" $sv001.accessToken @{
        mucDo             = $duLieu.sv001.kyNangMucDo
        soNamKinhNghiem   = $kyNangCs.soNamKinhNghiem
        moTa              = $duLieu.sv001.kyNangMoTa
    } | Out-Null
}

Write-Host '=== 4. Cap nhat vi tri thuc tap cua phien SV001 ===' -ForegroundColor Cyan
$dsPhien = LayHet "/phien-ojt?page=1&pageSize=100&maDot=$maDot" $admin.accessToken
$phienSv001 = $dsPhien | Where-Object { $_.maSinhVien -eq $maSinhVien001 } | Select-Object -First 1
if ($phienSv001) {
    Goi 'PUT' "/phien-ojt/$($phienSv001.maPhien)" $admin.accessToken @{
        maDoanhNghiep = $maDoanhNghiep
        maNhanVien    = $maMentor
        maGiangVien   = $maGiangVien
        viTriThucTap  = 'Thực tập sinh Backend .NET'
        ngayBatDau    = $phienSv001.ngayBatDau
        ngayKetThuc   = $phienSv001.ngayKetThuc
        ghiChu        = 'Sinh viên thực tập tại văn phòng công ty, có mentor hướng dẫn trực tiếp.'
    } | Out-Null
}

Write-Host '=== 5. Tao CV + ho so ung tuyen cho sinh vien ===' -ForegroundColor Cyan
foreach ($a in $duLieu.applicants) {
    Write-Host ("--- {0} ({1})" -f $a.hoTen, $a.email) -ForegroundColor Cyan
    try { $sv = Login $a.email $MatKhau } catch { Write-Host ("  [X] {0}" -f $_.Exception.Message) -ForegroundColor Red; $script:soLoi++; continue }

    $dsCvSv = LayHet '/ho-so-ca-nhan' $sv.accessToken
    $cvSv = $dsCvSv | Where-Object { $_.tieuDe -eq $a.cv.tieuDe } | Select-Object -First 1
    if (-not $cvSv) {
        $cvSv = Goi 'POST' '/ho-so-ca-nhan' $sv.accessToken @{
            tieuDe        = $a.cv.tieuDe
            viTriMongMuon = $a.cv.viTriMongMuon
            thuGioiThieu  = $a.cv.thuGioiThieu
            maKyNangs     = @()
            maKinhNghiems = @()
            maChungChis   = @()
        }
    }
    else {
        Write-Host '  [..] CV da ton tai, bo qua tao moi.' -ForegroundColor DarkGray
    }

    $bai = $baiTheoKey[$a.postingKey]
    if (-not $cvSv -or -not $bai) {
        Write-Host '  [X] Thieu CV hoac bai tuyen dung.' -ForegroundColor Red
        $script:soLoi++
        continue
    }

    $dsUngTuyen = LayHet '/ung-tuyen?page=1&pageSize=100' $sv.accessToken
    $hoSo = $dsUngTuyen | Where-Object { $_.maBai -eq $bai.maBai } | Select-Object -First 1
    if (-not $hoSo) {
        $hoSo = Goi 'POST' '/ung-tuyen' $sv.accessToken @{
            maBai        = $bai.maBai
            maHoSoCaNhan = $cvSv.maHoSoCaNhan
        }
    }
    else {
        Write-Host '  [..] Ho so ung tuyen da ton tai, bo qua nop moi.' -ForegroundColor DarkGray
    }
    if (-not $hoSo) { continue }

    $trangThai = $hoSo.trangThai

    if ($a.action -in @('invite', 'accept', 'reject') -and $trangThai -eq 'ChoDuyet') {
        Goi 'PATCH' "/ung-tuyen/$($hoSo.maHoSo)/moi-phong-van" $hr.accessToken @{
            ngayPhongVan = $a.interviewAt
            hinhThuc     = 'ONLINE'
            ghiChu       = $a.ghiChu
        } | Out-Null
        $trangThai = 'MoiPV'
    }

    if ($a.action -eq 'accept' -and $trangThai -in @('ChoDuyet', 'MoiPV')) {
        Goi 'PATCH' "/ung-tuyen/$($hoSo.maHoSo)/ket-qua" $hr.accessToken @{
            tiepNhan       = $true
            ketQuaPhongVan = $a.ketQua
            maMentor       = $maMentor
        } | Out-Null
        $trangThai = 'TiepNhan'
    }

    if ($a.action -eq 'reject' -and $trangThai -in @('ChoDuyet', 'MoiPV')) {
        Goi 'PATCH' "/ung-tuyen/$($hoSo.maHoSo)/ket-qua" $hr.accessToken @{
            tiepNhan       = $false
            ketQuaPhongVan = $a.ketQua
            lyDoTuChoi     = $a.lyDoTuChoi
        } | Out-Null
        $trangThai = 'TuChoi'
    }

    if ($a.createPhase -and $trangThai -eq 'TiepNhan') {
        $dsPhienMoi = LayHet "/phien-ojt?page=1&pageSize=100&maDot=$maDot" $admin.accessToken
        $daCoPhien = $dsPhienMoi | Where-Object { $_.maSinhVien -eq $sv.maSinhVien } | Select-Object -First 1
        if (-not $daCoPhien) {
            Goi 'POST' '/phien-ojt' $admin.accessToken @{
                maDot          = $maDot
                maSinhVien     = $sv.maSinhVien
                maDoanhNghiep  = $maDoanhNghiep
                maNhanVien     = $maMentor
                maGiangVien    = $maGiangVien
                maHoSoUngTuyen = $hoSo.maHoSo
                viTriThucTap   = 'Thực tập sinh Backend .NET'
                ngayBatDau     = '2026-12-23'
                ngayKetThuc    = '2027-03-17'
                ghiChu         = 'Phiên thực tập được tạo sau khi doanh nghiệp tiếp nhận.'
            } | Out-Null
        }
        else {
            Write-Host '  [..] Phien OJT da ton tai, bo qua tao moi.' -ForegroundColor DarkGray
        }
    }
}

Write-Host '=== 6. Bo sung ho so chi tiet cho ung vien ===' -ForegroundColor Cyan
foreach ($a in $duLieu.applicants) {
    if (-not $a.hoSo) { continue }
    Write-Host ("--- Ho so: {0}" -f $a.hoTen) -ForegroundColor Cyan
    try { $sv = Login $a.email $MatKhau } catch { Write-Host ("  [X] {0}" -f $_.Exception.Message) -ForegroundColor Red; $script:soLoi++; continue }

    $dsKyNang = @(LayHet '/ho-so-sinh-vien/ky-nang' $sv.accessToken)
    $dsKinhNghiem = @(LayHet '/ho-so-sinh-vien/kinh-nghiem' $sv.accessToken)
    $dsChungChi = @(LayHet '/ho-so-sinh-vien/chung-chi' $sv.accessToken)

    foreach ($kn in $a.hoSo.kyNangs) {
        $co = $dsKyNang | Where-Object { $_.maDanhMucKyNang -eq $kn.maDanhMucKyNang } | Select-Object -First 1
        if ($co) {
            Goi 'PUT' "/ho-so-sinh-vien/ky-nang/$($co.maKyNang)" $sv.accessToken @{
                mucDo           = $kn.mucDo
                soNamKinhNghiem = $kn.soNam
                moTa            = $kn.moTa
            } | Out-Null
        }
        else {
            $moi = Goi 'POST' '/ho-so-sinh-vien/ky-nang' $sv.accessToken @{
                maDanhMucKyNang = $kn.maDanhMucKyNang
                mucDo           = $kn.mucDo
                soNamKinhNghiem = $kn.soNam
                moTa            = $kn.moTa
            }
            if ($moi) { $dsKyNang += $moi }
        }
    }

    foreach ($exp in $a.hoSo.kinhNghiems) {
        $co = $dsKinhNghiem | Where-Object { $_.tenCongTy -eq $exp.tenCongTy -and $_.viTriLamViec -eq $exp.viTriLamViec } | Select-Object -First 1
        if (-not $co) {
            $moi = Goi 'POST' '/ho-so-sinh-vien/kinh-nghiem' $sv.accessToken $exp
            if ($moi) { $dsKinhNghiem += $moi }
        }
    }

    foreach ($cc in $a.hoSo.chungChis) {
        $co = $dsChungChi | Where-Object { $_.tenChungChi -eq $cc.tenChungChi } | Select-Object -First 1
        if (-not $co) {
            $moi = Goi 'POST' '/ho-so-sinh-vien/chung-chi' $sv.accessToken $cc
            if ($moi) { $dsChungChi += $moi }
        }
    }

    $cvSv = LayHet '/ho-so-ca-nhan' $sv.accessToken | Where-Object { $_.tieuDe -eq $a.cv.tieuDe } | Select-Object -First 1
    if ($cvSv) {
        Goi 'PUT' "/ho-so-ca-nhan/$($cvSv.maHoSoCaNhan)" $sv.accessToken @{
            tieuDe        = $a.cv.tieuDe
            viTriMongMuon = $a.cv.viTriMongMuon
            thuGioiThieu  = $a.cv.thuGioiThieu
            maKyNangs     = @($dsKyNang | ForEach-Object { $_.maKyNang })
            maKinhNghiems = @($dsKinhNghiem | ForEach-Object { $_.maKinhNghiem })
            maChungChis   = @($dsChungChi | ForEach-Object { $_.maChungChi })
        } | Out-Null
    }
}

Write-Host '=== 7. Nhat ky tuan cho phien SV 22115141122103 ===' -ForegroundColor Cyan
$mentor = Login 'mentor01@gmail.com' $MatKhau
$gv = Login 'gv001@gv.ute.udn.vn' $MatKhau
$sv003 = Login '22115141122103@sv.ute.udn.vn' $MatKhau
$phienSv003 = LayHet "/phien-ojt?page=1&pageSize=100&maDot=$maDot" $admin.accessToken |
    Where-Object { $_.maSinhVien -eq $sv003.maSinhVien } | Select-Object -First 1
if ($phienSv003) {
    if ($phienSv003.ngayBatDau -ne '2026-11-01') {
        Goi 'PUT' "/phien-ojt/$($phienSv003.maPhien)" $admin.accessToken @{
            maDoanhNghiep = $phienSv003.maDoanhNghiep
            maNhanVien    = $phienSv003.maNhanVien
            maGiangVien   = $phienSv003.maGiangVien
            viTriThucTap  = $phienSv003.viTriThucTap
            ngayBatDau    = '2026-11-01'
            ngayKetThuc   = '2027-01-15'
            ghiChu        = $phienSv003.ghiChu
        } | Out-Null
    }

    $dsNhatKy = LayHet "/nhat-ky-tuan?page=1&pageSize=100&maPhien=$($phienSv003.maPhien)" $sv003.accessToken
    $cacTuan = @(
        @{
            tuan      = 1
            noiDung   = 'Tìm hiểu quy trình phát triển phần mềm của công ty, cài đặt môi trường và làm quen với mã nguồn dự án.'
            thanhTich = 'Cài đặt thành công môi trường phát triển, đọc hiểu cấu trúc dự án.'
            khoKhan   = 'Một số quy ước đặt tên và cấu trúc thư mục còn mới.'
            keHoach   = 'Tìm hiểu module quản lý người dùng và bắt đầu viết API CRUD.'
        },
        @{
            tuan      = 2
            noiDung   = 'Thực hiện module quản lý người dùng: viết API CRUD, kiểm thử bằng Postman và cập nhật tài liệu Swagger.'
            thanhTich = 'Hoàn thành 5 endpoint CRUD, kiểm thử các trường hợp lỗi cơ bản.'
            khoKhan   = 'Cần trao đổi thêm về quy tắc phân quyền của module.'
            keHoach   = 'Viết unit test và tham gia buổi review code với mentor.'
        },
        @{
            tuan      = 3
            noiDung   = 'Viết unit test cho module người dùng, tham gia review code và sửa các góp ý của mentor.'
            thanhTich = 'Bổ sung 12 unit test, xử lý các góp ý về đặt tên và xử lý lỗi.'
            khoKhan   = 'Một số test case cần dữ liệu mẫu phức tạp.'
            keHoach   = 'Bắt đầu tìm hiểu module báo cáo và tối ưu truy vấn.'
        }
    )
    foreach ($muc in $cacTuan) {
        $co = $dsNhatKy | Where-Object { $_.tuan -eq $muc.tuan } | Select-Object -First 1
        if (-not $co) {
            $co = Goi 'POST' '/nhat-ky-tuan' $sv003.accessToken @{
                maPhien          = $phienSv003.maPhien
                tuan             = $muc.tuan
                noiDungCongViec  = $muc.noiDung
                thanhTichDuoc    = $muc.thanhTich
                vanDeKhoKhan     = $muc.khoKhan
                keHoachTuanSau   = $muc.keHoach
            }
        }
        if ($co -and $muc.tuan -le 2 -and $co.trangThaiDuyet -eq 'ChoDuyet') {
            Goi 'PATCH' "/nhat-ky-tuan/$($co.maNhatKy)/duyet" $mentor.accessToken @{
                duyet    = $true
                danhGia  = 8
                nhanXet  = 'Nội dung rõ ràng, tiến độ tốt, cần chủ động trao đổi thêm.'
            } | Out-Null
        }
        if ($co -and $muc.tuan -eq 1 -and -not $co.danhGiaGiangVien) {
            Goi 'PATCH' "/nhat-ky-tuan/$($co.maNhatKy)/danh-gia" $gv.accessToken @{
                danhGia = 8
                nhanXet = 'Sinh viên nắm được quy trình, cần chủ động hơn khi trao đổi với mentor.'
            } | Out-Null
        }
    }
}

Write-Host ''
Write-Host '=== Tong ket ===' -ForegroundColor Cyan
$dsUngTuyenHr = LayHet '/ung-tuyen?page=1&pageSize=100' $hr.accessToken
Write-Host ("  Ho so ung tuyen: {0}" -f $dsUngTuyenHr.Count)
$dsUngTuyenHr | Group-Object trangThai | ForEach-Object { Write-Host ("    {0,-12} {1}" -f $_.Name, $_.Count) }

$dsPhienAll = LayHet "/phien-ojt?page=1&pageSize=100&maDot=$maDot" $admin.accessToken
Write-Host ("  Phien OJT: {0}" -f $dsPhienAll.Count)

$dsCv001 = LayHet '/ho-so-ca-nhan' $sv001.accessToken
$cv001 = $dsCv001 | Select-Object -First 1
if ($cv001) { Write-Host ("  CV SV001: file={0} size={1}" -f $cv001.tenFileCv, $cv001.kichThuocFileCv) }

Write-Host ''
if ($script:soLoi -eq 0) {
    Write-Host 'HOAN TAT: bo sung du lieu demo thanh cong (0 loi).' -ForegroundColor Green
}
else {
    Write-Host ("HOAN TAT voi {0} loi - xem cac dong [X] o tren." -f $script:soLoi) -ForegroundColor Yellow
    exit 1
}
