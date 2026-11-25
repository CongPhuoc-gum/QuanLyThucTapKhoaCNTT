import { UserAddOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Modal, Select, Space, Typography } from 'antd'
import { useEffect, useState } from 'react'
import { http, toApiError } from '../../lib/http'
import type { BaiTuyenDung, HoSoCaNhan, SinhVienChon } from '../../types/models'

const { Text } = Typography

interface Props {
  bai: BaiTuyenDung
  onClose: () => void
  onSaved: () => void
}

/**
 * Giảng viên / giáo vụ thêm hồ sơ sinh viên vào bài tuyển dụng còn thiếu.
 * Hồ sơ vào thẳng trạng thái Tiếp nhận (bỏ qua hạn nộp và chỉ tiêu).
 */
export function ThemSinhVienModal({ bai, onClose, onSaved }: Props) {
  const { message } = AntdApp.useApp()

  const [sinhViens, setSinhViens] = useState<SinhVienChon[]>([])
  const [hoSos, setHoSos] = useState<HoSoCaNhan[]>([])
  const [maSinhVien, setMaSinhVien] = useState<string | undefined>(undefined)
  const [maHoSoCaNhan, setMaHoSoCaNhan] = useState<string | undefined>(undefined)
  const [timKiem, setTimKiem] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    let huy = false
    http
      .get<SinhVienChon[]>('/ho-so-ca-nhan/sinh-vien')
      .then((data) => {
        if (!huy) setSinhViens(data)
      })
      .catch((err) => {
        if (!huy) message.error(toApiError(err).message)
      })
      .finally(() => {
        if (!huy) setLoading(false)
      })
    return () => {
      huy = true
    }
  }, [message])

  const timSinhVien = async (tuKhoa: string) => {
    setTimKiem(tuKhoa)
    setLoading(true)
    try {
      const data = await http.get<SinhVienChon[]>('/ho-so-ca-nhan/sinh-vien', {
        tuKhoa: tuKhoa || undefined,
      })
      setSinhViens(data)
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setLoading(false)
    }
  }

  const chonSinhVien = async (value: string) => {
    setMaSinhVien(value)
    setMaHoSoCaNhan(undefined)
    setHoSos([])
    try {
      const data = await http.get<HoSoCaNhan[]>('/ho-so-ca-nhan', { maSinhVien: value })
      setHoSos(data)
      setMaHoSoCaNhan(data[0]?.maHoSoCaNhan)
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const luu = async () => {
    if (!maSinhVien) {
      message.warning('Chọn sinh viên trước khi thêm.')
      return
    }
    setSaving(true)
    try {
      await http.post('/ung-tuyen/them-sinh-vien', {
        maBai: bai.maBai,
        maSinhVien,
        maHoSoCaNhan: maHoSoCaNhan ?? null,
      })
      message.success('Đã thêm sinh viên vào bài tuyển dụng với trạng thái Tiếp nhận')
      onSaved()
      onClose()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <Modal
      open
      title={`Thêm sinh viên vào: ${bai.tenViTri}`}
      okText="Thêm sinh viên"
      cancelText="Hủy"
      okButtonProps={{ icon: <UserAddOutlined />, disabled: !maSinhVien }}
      confirmLoading={saving}
      onCancel={onClose}
      onOk={() => void luu()}
      width={620}
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 16 }}
        message="Hồ sơ được thêm trực tiếp với trạng thái Tiếp nhận, không phụ thuộc hạn nộp hay số lượng còn lại. Sinh viên sẽ nhận thông báo."
      />

      <Space direction="vertical" size={12} style={{ width: '100%' }}>
        <div>
          <Text strong>Sinh viên</Text>
          <Select
            showSearch
            allowClear
            value={maSinhVien}
            placeholder="Tìm theo MSSV, họ tên, email"
            style={{ width: '100%', marginTop: 4 }}
            loading={loading}
            filterOption={false}
            onSearch={(value) => void timSinhVien(value)}
            onChange={(value) => void chonSinhVien(value)}
            notFoundContent={timKiem ? 'Không tìm thấy sinh viên phù hợp' : undefined}
            options={sinhViens.map((item) => ({
              value: item.maSinhVien,
              label: `${item.hoTen} — ${item.maSoSinhVien}${item.lop ? ` · ${item.lop}` : ''} (${item.soHoSoCaNhan} hồ sơ)`,
            }))}
          />
        </div>

        <div>
          <Text strong>Hồ sơ (CV) gửi kèm</Text>
          <Select
            allowClear
            value={maHoSoCaNhan}
            placeholder={maSinhVien ? 'Chọn hồ sơ của sinh viên' : 'Chọn sinh viên trước'}
            style={{ width: '100%', marginTop: 4 }}
            disabled={!maSinhVien}
            onChange={setMaHoSoCaNhan}
            options={hoSos.map((item) => ({
              value: item.maHoSoCaNhan,
              label: `${item.tieuDe}${item.viTriMongMuon ? ` — ${item.viTriMongMuon}` : ''}`,
            }))}
            notFoundContent={maSinhVien ? 'Sinh viên chưa có hồ sơ nào (vẫn thêm được, không kèm CV)' : undefined}
          />
        </div>
      </Space>
    </Modal>
  )
}
