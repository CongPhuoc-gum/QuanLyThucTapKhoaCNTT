import { Alert, App as AntdApp, Button, Col, Form, Input, InputNumber, Modal, Row, Select, Space, Spin, Tag, Typography } from 'antd'
import { useEffect, useMemo, useState } from 'react'
import { formatScore } from '../../lib/format'
import { useAsync } from '../../lib/hooks'
import { http, toApiError } from '../../lib/http'
import type { PagedResult } from '../../types/api'
import type { BoRubric, PhienOjt, PhieuDanhGia } from '../../types/models'

const { Text } = Typography

interface DiemFormValue {
  maTieuChi: string
  diem: number
}

interface Props {
  open: boolean
  loai: 'DN' | 'GV'
  record: PhieuDanhGia | null
  /** Phiên được chọn sẵn (khi bấm "Chấm" từ danh sách phiên). */
  maPhienMacDinh?: string | null
  onClose: () => void
  onSaved: () => void
}

/**
 * Form chấm điểm dùng chung cho phiếu doanh nghiệp (P4.2) và phiếu giảng viên (P4.3):
 * chọn phiên → chọn bộ rubric đang hoạt động của đợt → nhập điểm từng tiêu chí (0–10).
 */
export function PhieuChamModal({ open, loai, record, maPhienMacDinh, onClose, onSaved }: Props) {
  const { message } = AntdApp.useApp()
  const [form] = Form.useForm<{ maPhien: string; maBoRubric: string; nhanXet?: string }>()
  const [saving, setSaving] = useState(false)
  const [maPhien, setMaPhien] = useState<string | undefined>(undefined)
  const [maBoRubric, setMaBoRubric] = useState<string | undefined>(undefined)
  const [diem, setDiem] = useState<Record<string, number>>({})

  const endpoint = loai === 'DN' ? '/danh-gia-thuc-tap' : '/danh-gia-san-pham'

  const phiens = useAsync(async () => {
    if (!open) return [] as PhienOjt[]
    return http
      .get<PagedResult<PhienOjt>>('/phien-ojt', { page: 1, pageSize: 300 })
      .then((r) => r.items)
  }, [open])

  const phienChon = useMemo(() => phiens.data?.find((item) => item.maPhien === maPhien), [phiens.data, maPhien])

  const rubrics = useAsync(async () => {
    if (!open || !phienChon) return [] as BoRubric[]
    const result = await http.get<PagedResult<BoRubric>>('/rubrics', {
      page: 1,
      pageSize: 200,
      maDot: phienChon.maDot,
      loai,
      trangThai: 'DangHoatDong',
    })
    return result.items
  }, [open, phienChon?.maDot, loai])

  const rubric = useAsync(async () => {
    if (!open || !maBoRubric) return null
    return http.get<BoRubric>(`/rubrics/${maBoRubric}`)
  }, [open, maBoRubric])

  // Nạp dữ liệu khi mở form (tạo mới hoặc sửa)
  useEffect(() => {
    if (!open) return
    if (record) {
      // Nạp dữ liệu bản ghi vào form khi mở — setState theo props là chủ đích
      // oxlint-disable-next-line react/set-state-in-effect
      setMaPhien(record.maPhien)
      setMaBoRubric(record.maBoRubric)
      form.setFieldsValue({ maPhien: record.maPhien, maBoRubric: record.maBoRubric, nhanXet: record.nhanXet ?? undefined })
      setDiem(Object.fromEntries(record.diemChiTiet.map((item) => [item.maTieuChi, Number(item.diem)])))
    } else {
      const nextPhien = maPhienMacDinh ?? undefined
      setMaPhien(nextPhien)
      setMaBoRubric(undefined)
      form.resetFields()
      form.setFieldsValue({ maPhien: nextPhien })
      setDiem({})
    }
  }, [open, record, maPhienMacDinh, form])

  // Khi chọn bộ rubric mới → khởi tạo điểm 0
  useEffect(() => {
    if (record) return
    if (!rubric.data) return
    // Khởi tạo điểm 0 cho các tiêu chí mới — đồng bộ với dữ liệu rubric vừa tải
    // oxlint-disable-next-line react/set-state-in-effect
    setDiem((current) => {
      const next: Record<string, number> = {}
      rubric.data?.tieuChis.forEach((item) => {
        next[item.maTieuChi] = current[item.maTieuChi] ?? 0
      })
      return next
    })
  }, [rubric.data, record])

  const tongDiem = useMemo(() => {
    if (!rubric.data) return 0
    const value = rubric.data.tieuChis.reduce(
      (sum, item) => sum + (Number(diem[item.maTieuChi] ?? 0) * item.trongSo) / 100,
      0,
    )
    return Math.round(value * 100) / 100
  }, [rubric.data, diem])

  const submit = async () => {
    try {
      const values = await form.validateFields()
      if (!values.maPhien) {
        message.error('Chọn phiên thực tập.')
        return
      }
      if (!values.maBoRubric) {
        message.error('Chọn bộ rubric.')
        return
      }
      const tieuChis = rubric.data?.tieuChis ?? []
      if (!tieuChis.length) {
        message.error('Bộ rubric chưa có tiêu chí.')
        return
      }
      const thieu = tieuChis.find((item) => diem[item.maTieuChi] === undefined)
      if (thieu) {
        message.error(`Nhập điểm cho tiêu chí "${thieu.tenTieuChi}".`)
        return
      }

      const payload = {
        maBoRubric: values.maBoRubric,
        diemChiTiet: tieuChis.map((item) => ({ maTieuChi: item.maTieuChi, diem: diem[item.maTieuChi] })),
        nhanXet: values.nhanXet?.trim() || null,
      }

      setSaving(true)
      if (record) {
        await http.put(`${endpoint}/${record.maDanhGia}`, payload)
        message.success('Đã cập nhật điểm')
      } else {
        await http.post(endpoint, { maPhien: values.maPhien, ...payload })
        message.success('Đã chấm điểm')
      }
      onSaved()
      onClose()
    } catch (err) {
      if (err && typeof err === 'object' && 'errorFields' in err) return
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      open={open}
      title={`${record ? 'Cập nhật' : 'Chấm'} điểm ${loai === 'DN' ? 'quá trình (doanh nghiệp)' : 'sản phẩm (giảng viên)'}`}
      okText="Lưu điểm"
      cancelText="Hủy"
      width={840}
      confirmLoading={saving}
      onCancel={onClose}
      onOk={() => void submit()}
      forceRender
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message={
          loai === 'DN'
            ? 'Điểm doanh nghiệp chấm là điểm đề xuất; giảng viên quyết định điểm tổng kết.'
            : 'Điểm sản phẩm do giảng viên phụ trách chấm theo bộ rubric của đợt.'
        }
      />

      <Form form={form} layout="vertical">
        <Row gutter={12}>
          <Col xs={24} md={12}>
            <Form.Item name="maPhien" label="Phiên thực tập" rules={[{ required: true, message: 'Chọn phiên.' }]}>
              <Select
                showSearch
                optionFilterProp="label"
                disabled={Boolean(record)}
                loading={phiens.loading}
                placeholder="Chọn sinh viên / phiên thực tập"
                onChange={(value: string) => {
                  setMaPhien(value)
                  setMaBoRubric(undefined)
                  form.setFieldValue('maBoRubric', undefined)
                  setDiem({})
                }}
                options={(phiens.data ?? []).map((item) => ({
                  value: item.maPhien,
                  label: `${item.hoTenSinhVien ?? item.maSinhVien} (${item.maSoSinhVien ?? '—'}) — ${item.tenDoanhNghiep ?? ''}`,
                }))}
              />
            </Form.Item>
          </Col>
          <Col xs={24} md={12}>
            <Form.Item name="maBoRubric" label="Bộ rubric" rules={[{ required: true, message: 'Chọn bộ rubric.' }]}>
              <Select
                placeholder={phienChon ? 'Chọn bộ rubric đang hoạt động' : 'Chọn phiên trước'}
                disabled={!phienChon || Boolean(record)}
                loading={rubrics.loading}
                onChange={(value: string) => {
                  setMaBoRubric(value)
                  setDiem({})
                }}
                options={(rubrics.data ?? []).map((item) => ({
                  value: item.maBoRubric,
                  label: `${item.tenBo} (${item.tongTrongSo}%)`,
                }))}
                notFoundContent={
                  phienChon && !rubrics.loading ? 'Đợt này chưa có bộ rubric đang hoạt động cho loại này' : undefined
                }
              />
            </Form.Item>
          </Col>
        </Row>

        {rubric.loading ? (
          <div style={{ padding: 24, textAlign: 'center' }}>
            <Spin />
          </div>
        ) : rubric.data ? (
          <>
            <Space style={{ marginBottom: 8 }} wrap>
              <Tag color="blue">{rubric.data.tenBo}</Tag>
              <Tag>Tổng trọng số: {rubric.data.tongTrongSo}%</Tag>
              <Tag color="green">Điểm tạm tính: {formatScore(tongDiem)}</Tag>
            </Space>

            <div style={{ border: '1px solid #e5e7eb', borderRadius: 8 }}>
              {rubric.data.tieuChis
                .slice()
                .sort((a, b) => a.thuTu - b.thuTu)
                .map((item) => (
                  <Row key={item.maTieuChi} gutter={12} align="middle" style={{ padding: '8px 12px', borderBottom: '1px solid #f1f5f9' }}>
                    <Col xs={24} md={14}>
                      <Text strong>{item.tenTieuChi}</Text>
                      <div className="ojt-muted">
                        Trọng số {item.trongSo}%{item.moTa ? ` · ${item.moTa}` : ''}
                      </div>
                    </Col>
                    <Col xs={12} md={6}>
                      <InputNumber
                        min={0}
                        max={10}
                        step={0.5}
                        style={{ width: '100%' }}
                        value={diem[item.maTieuChi] ?? 0}
                        onChange={(value) =>
                          setDiem((current) => ({ ...current, [item.maTieuChi]: Number(value ?? 0) }))
                        }
                        suffix="/ 10"
                      />
                    </Col>
                    <Col xs={12} md={4}>
                      <div className="ojt-muted">
                        Quy đổi: {formatScore(((diem[item.maTieuChi] ?? 0) * item.trongSo) / 100)}
                      </div>
                    </Col>
                  </Row>
                ))}
            </div>

            <Form.Item name="nhanXet" label="Nhận xét" style={{ marginTop: 16 }}>
              <Input.TextArea rows={3} maxLength={1000} showCount placeholder="Nhận xét quá trình / sản phẩm" />
            </Form.Item>

            <Button
              type="link"
              onClick={() => {
                setDiem(Object.fromEntries(rubric.data?.tieuChis.map((item) => [item.maTieuChi, 10]) ?? []))
              }}
            >
              Điền nhanh điểm tối đa
            </Button>
          </>
        ) : maBoRubric ? (
          <Alert type="warning" showIcon message="Không tải được bộ rubric đã chọn." />
        ) : null}
      </Form>
    </Modal>
  )
}

export type { DiemFormValue }
