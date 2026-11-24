import { DanhGiaPage } from './DanhGiaPage'

/** P4.2 — doanh nghiệp chấm điểm quá trình. */
export function ChamDiemDoanhNghiepPage() {
  return <DanhGiaPage loai="DN" />
}

/** P4.3 — giảng viên chấm điểm sản phẩm. */
export function ChamDiemSanPhamPage() {
  return <DanhGiaPage loai="GV" />
}
