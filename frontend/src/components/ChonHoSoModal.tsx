import { FileTextOutlined, PlusOutlined } from '@ant-design/icons'
import { Alert, Button, Empty, Modal, Radio, Space, Tag, Typography } from 'antd'
import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { formatDateTime } from '../lib/format'
import { http, toApiError } from '../lib/http'
import type { HoSoCaNhan } from '../types/models'

const { Text } = Typography

interface Props {
  open: boolean
  submitting: boolean
  onCancel: () => void
  onChon: (maHoSoCaNhan: string) => void
}

/**
 * Modal chọn hồ sơ (CV) trước khi nộp ứng tuyển.
 * Nếu sinh viên chưa có hồ sơ nào thì dẫn sang trang tạo hồ sơ.
 */
export function ChonHoSoModal({ open, submitting, onCancel, onChon }: Props) {
  const navigate = useNavigate()
  const [danhSach, setDanhSach] = useState<HoSoCaNhan[]>([])
  const [chon, setChon] = useState<string | undefined>(undefined)
  const [loading, setLoading] = useState(true)
  const [loi, setLoi] = useState<string | null>(null)

  useEffect(() => {
    if (!open) return
    let huy = false
    http
      .get<HoSoCaNhan[]>('/ho-so-ca-nhan')
      .then((data) => {
        if (huy) return
        setLoi(null)
        setDanhSach(data)
        setChon(data[0]?.maHoSoCaNhan)
      })
      .catch((err) => {
        if (!huy) setLoi(toApiError(err).message)
      })
      .finally(() => {
        if (!huy) setLoading(false)
      })
    return () => {
      huy = true
    }
  }, [open])

  const taoHoSo = () => {
    onCancel()
    navigate('/ho-so-ca-nhan')
  }

  return (
    <Modal
      open={open}
      title="Chọn hồ sơ để nộp"
      okText="Nộp hồ sơ"
      cancelText="Hủy"
      confirmLoading={submitting}
      okButtonProps={{ disabled: !chon }}
      onCancel={onCancel}
      onOk={() => chon && onChon(chon)}
      width={640}
    >
      <Alert
        type="info"
        showIcon
        style={{ marginBottom: 12 }}
        message="Hồ sơ bạn chọn sẽ được gửi kèm khi ứng tuyển. Doanh nghiệp và giảng viên xem được nội dung hồ sơ này."
      />

      {loi ? <Alert type="error" showIcon message="Không tải được hồ sơ" description={loi} style={{ marginBottom: 12 }} /> : null}

      {!loading && danhSach.length === 0 ? (
        <Empty description="Bạn chưa có hồ sơ ứng tuyển nào. Tạo hồ sơ (CV) trước khi nộp.">
          <Button type="primary" icon={<PlusOutlined />} onClick={taoHoSo}>
            Tạo hồ sơ ứng tuyển
          </Button>
        </Empty>
      ) : (
        <Radio.Group value={chon} onChange={(event) => setChon(event.target.value)} style={{ width: '100%' }}>
          <Space direction="vertical" size={10} style={{ width: '100%' }}>
            {danhSach.map((hoSo) => (
              <Radio
                key={hoSo.maHoSoCaNhan}
                value={hoSo.maHoSoCaNhan}
                style={{
                  width: '100%',
                  border: chon === hoSo.maHoSoCaNhan ? '1px solid #2563eb' : '1px solid #e5e7eb',
                  borderRadius: 10,
                  padding: '10px 12px',
                  background: chon === hoSo.maHoSoCaNhan ? '#f5f9ff' : '#fff',
                  alignItems: 'flex-start',
                }}
              >
                <div style={{ paddingLeft: 4 }}>
                  <Text strong>{hoSo.tieuDe}</Text>
                  {hoSo.viTriMongMuon ? <Text type="secondary"> · {hoSo.viTriMongMuon}</Text> : null}
                  <div className="ojt-muted" style={{ marginTop: 4 }}>
                    <FileTextOutlined /> {hoSo.kyNangs.length} kỹ năng · {hoSo.kinhNghiems.length} kinh nghiệm ·{' '}
                    {hoSo.chungChis.length} chứng chỉ · cập nhật {formatDateTime(hoSo.ngaySua ?? hoSo.ngayTao)}
                  </div>
                  <Space size={[4, 4]} wrap style={{ marginTop: 6 }}>
                    {hoSo.coFileCv ? (
                      <Tag color="green" bordered={false}>
                        PDF: {hoSo.tenFileCv ?? 'cv.pdf'}
                      </Tag>
                    ) : hoSo.urlFileCv ? (
                      <Tag color="blue" bordered={false}>
                        Link CV cũ
                      </Tag>
                    ) : (
                      <Tag color="orange" bordered={false}>
                        Chưa có file CV
                      </Tag>
                    )}
                    {hoSo.kyNangs.slice(0, 6).map((kn) => (
                      <Tag key={kn.maKyNang} bordered={false}>
                        {kn.tenKyNang ?? kn.maDanhMucKyNang}
                      </Tag>
                    ))}
                  </Space>
                </div>
              </Radio>
            ))}
          </Space>
        </Radio.Group>
      )}

      {!loading && danhSach.length > 0 ? (
        <Button type="link" icon={<PlusOutlined />} onClick={taoHoSo} style={{ paddingInline: 0, marginTop: 8 }}>
          Tạo thêm hồ sơ mới
        </Button>
      ) : null}
    </Modal>
  )
}
