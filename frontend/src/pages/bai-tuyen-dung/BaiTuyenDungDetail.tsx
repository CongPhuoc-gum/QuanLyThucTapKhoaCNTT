import { CheckOutlined, CloseOutlined, SendOutlined, StopOutlined } from '@ant-design/icons'
import { Alert, App as AntdApp, Button, Descriptions, Form, Input, List, Modal, Popconfirm, Space, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { useState } from 'react'
import { useAuth } from '../../auth/AuthContext'
import { ChonHoSoModal } from '../../components/ChonHoSoModal'
import { StatusTag } from '../../components/StatusTag'
import { TRANG_THAI_DUYET_BAI, TRANG_THAI_TUYEN } from '../../constants/labels'
import { http, toApiError } from '../../lib/http'
import { R, R_DUYET_TIN, R_VAN_HANH } from '../../layout/navigation'
import type { BaiTuyenDung } from '../../types/models'

const { Text, Paragraph } = Typography

interface Props {
  record: BaiTuyenDung | null
  onClose: () => void
  onChanged: () => void
  onEdit: (record: BaiTuyenDung) => void
}

/** Xem chi tiết bài tuyển dụng + thao tác duyệt / trả về / đóng / ứng tuyển. */
export function BaiTuyenDungDetail({ record, onClose, onChanged, onEdit }: Props) {
  const { user, hasRole } = useAuth()
  const { message } = AntdApp.useApp()
  const [returnOpen, setReturnOpen] = useState(false)
  const [applying, setApplying] = useState(false)
  const [chonHoSoOpen, setChonHoSoOpen] = useState(false)
  const [form] = Form.useForm<{ lyDo: string }>()

  // Duyệt/trả tin: Trưởng bộ môn/Admin (Đợt 0). Đóng bài khẩn cấp vẫn GiáoVu/Admin như cũ.
  const canApprove = hasRole(...R_DUYET_TIN)
  const canQuanLyDong = hasRole(...R_VAN_HANH)
  const isOwner =
    hasRole(R.NhanVienDN) &&
    (user?.vaiTroNoiBo === 'HR' || user?.vaiTroNoiBo === 'CaHai') &&
    !!record?.maDoanhNghiep &&
    user?.maDoanhNghiep === record.maDoanhNghiep
  const canEdit = !!record && isOwner && ['ChoDuyet', 'TraVe'].includes(record.trangThaiDuyet)
  const canClose =
    !!record &&
    record.trangThaiDuyet === 'DaDuyet' &&
    record.trangThaiTuyen === 'DangTuyen' &&
    (canQuanLyDong || (isOwner && record.soLuongConLai <= 0))

  const homNay = dayjs().startOf('day')
  const hanNopBai = record?.hanNopUngTuyen ? dayjs(record.hanNopUngTuyen) : null
  const hanUngTuyenDot = record?.hanUngTuyenDot ? dayjs(record.hanUngTuyenDot) : null
  const conHanUngTuyen =
    (!hanNopBai || !hanNopBai.isBefore(homNay, 'day')) &&
    (!hanUngTuyenDot || !hanUngTuyenDot.isBefore(homNay, 'day'))

  const act = async (url: string, body: unknown, success: string) => {
    try {
      await http.patch(url, body)
      message.success(success)
      onChanged()
      onClose()
    } catch (err) {
      message.error(toApiError(err).message)
    }
  }

  const apply = async (maHoSoCaNhan: string) => {
    if (!record) return
    setApplying(true)
    try {
      await http.post('/ung-tuyen', { maBai: record.maBai, maHoSoCaNhan })
      message.success('Đã nộp hồ sơ ứng tuyển. Theo dõi kết quả ở mục Hồ sơ ứng tuyển.')
      setChonHoSoOpen(false)
      onChanged()
      onClose()
    } catch (err) {
      message.error(toApiError(err).message)
    } finally {
      setApplying(false)
    }
  }

  return (
    <Modal
      open={Boolean(record)}
      onCancel={onClose}
      width="min(960px, 94vw)"
      centered
      styles={{ body: { maxHeight: "72vh", overflowY: "auto", padding: 24 } }}
      title={record ? `${record.tenViTri} — ${record.tenDoanhNghiep ?? ''}` : ''}
    
      footer={null}>
      {record ? (
        <>
          
          <Space wrap style={{ marginBottom: 16 }}><Space wrap>
            {canEdit ? <Button onClick={() => onEdit(record)}>Sửa</Button> : null}
            {hasRole(R.SinhVien) && record.trangThaiDuyet === 'DaDuyet' && record.trangThaiTuyen === 'DangTuyen' && conHanUngTuyen ? (
              <Button type="primary" icon={<SendOutlined />} loading={applying} onClick={() => setChonHoSoOpen(true)}>
                Ứng tuyển
              </Button>
            ) : null}
            {canApprove && record.trangThaiDuyet === 'ChoDuyet' ? (
              <>
                <Button
                  type="primary"
                  icon={<CheckOutlined />}
                  onClick={() => void act(`/bai-tuyen-dung/${record.maBai}/duyet`, {}, 'Đã duyệt bài tuyển dụng')}
                >
                  Duyệt
                </Button>
                <Button danger icon={<CloseOutlined />} onClick={() => setReturnOpen(true)}>
                  Trả về
                </Button>
              </>
            ) : null}
            {canClose ? (
              <Popconfirm
                title="Đóng bài tuyển dụng?"
                description={
                  canQuanLyDong
                    ? 'Sinh viên sẽ không còn thấy bài này (dùng khi bài sai nội dung/spam).'
                    : 'Bài đã tuyển đủ số lượng nên có thể đóng.'
                }
                okText="Đóng"
                cancelText="Hủy"
                onConfirm={() => void act(`/bai-tuyen-dung/${record.maBai}/dong`, {}, 'Đã đóng tuyển')}
              >
                <Button icon={<StopOutlined />}>Đóng tuyển</Button>
              </Popconfirm>
            ) : null}
          </Space></Space>
        <Space style={{ marginBottom: 12 }} wrap>
            <StatusTag map={TRANG_THAI_DUYET_BAI} value={record.trangThaiDuyet} />
            <StatusTag map={TRANG_THAI_TUYEN} value={record.trangThaiTuyen} />
            <Tag>Phiên bản {record.phienBan}</Tag>
          </Space>

          <Descriptions column={{ xs: 1, sm: 1, md: 2 }} size="small" bordered>
            <Descriptions.Item label="Đợt">{record.tenDot ?? record.maDot}</Descriptions.Item>
            <Descriptions.Item label="Doanh nghiệp">{record.tenDoanhNghiep ?? record.maDoanhNghiep}</Descriptions.Item>
            {record.tenHrPhuTrach ? (
              <Descriptions.Item label="HR phụ trách">{record.tenHrPhuTrach}</Descriptions.Item>
            ) : null}
            <Descriptions.Item label="Số lượng">
              {record.soLuongConLai}/{record.soLuong} còn lại
            </Descriptions.Item>
            <Descriptions.Item label="Hạn nộp">
              {record.hanNopUngTuyen ? dayjs(record.hanNopUngTuyen).format('DD/MM/YYYY') : '—'}
            </Descriptions.Item>
            <Descriptions.Item label="Hạn ứng tuyển của đợt">
              {record.hanUngTuyenDot ? dayjs(record.hanUngTuyenDot).format('DD/MM/YYYY') : '—'}
            </Descriptions.Item>
            <Descriptions.Item label="Địa điểm">{record.diaDiem ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Loại hình">{record.loaiHinhLamViec ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Hỗ trợ">{record.mucHoTro ?? '—'}</Descriptions.Item>
            <Descriptions.Item label="Kinh nghiệm tối thiểu">
              {record.soNamKinhNghiemToiThieu ? `${record.soNamKinhNghiemToiThieu} năm` : 'Không yêu cầu'}
            </Descriptions.Item>
            <Descriptions.Item label="Hồ sơ ứng tuyển">{record.soHoSoUngTuyen}</Descriptions.Item>
            <Descriptions.Item label="Người duyệt">
              {record.tenNguoiDuyet ?? (record.nguoiDuyet ? 'Cán bộ giáo vụ' : '-')}
            </Descriptions.Item>
          </Descriptions>

          {record.lyDoTraVe ? (
            <Paragraph style={{ marginTop: 12 }} type="danger">
              <Text strong>Lý do trả về: </Text>
              {record.lyDoTraVe}
            </Paragraph>
          ) : null}

          {hasRole(R.SinhVien) && record.trangThaiTuyen === 'DangTuyen' && !conHanUngTuyen ? (
            <Alert
              type="warning"
              showIcon
              style={{ marginTop: 12 }}
              message="Đã hết hạn ứng tuyển"
              description="Sinh viên chưa tìm được chỗ thực tập sẽ được giáo vụ phân công vào doanh nghiệp liên kết hoặc doanh nghiệp ngoài đã duyệt tờ trình."
            />
          ) : null}

          <Text strong style={{ display: 'block', marginTop: 16 }}>
            Mô tả công việc
          </Text>
          <Paragraph className="ojt-pre-wrap">{record.moTaCongViec || '—'}</Paragraph>

          <Text strong style={{ display: 'block', marginTop: 16 }}>
            Yêu cầu chung
          </Text>
          <Paragraph className="ojt-pre-wrap">{record.yeuCauChung || '—'}</Paragraph>

          <Text strong style={{ display: 'block', marginTop: 16 }}>
            Yêu cầu kỹ năng
          </Text>
          <List
            size="small"
            bordered
            style={{ marginBottom: 12 }}
            dataSource={record.yeuCauKyNangs}
            locale={{ emptyText: 'Không yêu cầu kỹ năng cụ thể' }}
            renderItem={(item) => (
              <List.Item>
                <Space>
                  <Text>{item.tenKyNang ?? item.maDanhMucKyNang}</Text>
                  {item.mucDoToiThieu ? <Tag>Mức {item.mucDoToiThieu}/5</Tag> : null}
                  <Tag color={item.batBuoc ? 'red' : 'default'}>{item.batBuoc ? 'Bắt buộc' : 'Ưu tiên'}</Tag>
                </Space>
              </List.Item>
            )}
          />

          <Text strong style={{ display: 'block' }}>
            Yêu cầu ngoại ngữ
          </Text>
          <List
            size="small"
            bordered
            dataSource={record.yeuCauNgoaiNgus}
            locale={{ emptyText: 'Không yêu cầu ngoại ngữ' }}
            renderItem={(item) => (
              <List.Item>
                <Space>
                  <Text>{item.ngonNgu}</Text>
                  {item.diemToiThieu ? <Tag>Điểm ≥ {item.diemToiThieu}</Tag> : null}
                  {item.capDoToiThieu ? <Tag>{item.capDoToiThieu}</Tag> : null}
                  <Tag color={item.batBuoc ? 'red' : 'default'}>{item.batBuoc ? 'Bắt buộc' : 'Ưu tiên'}</Tag>
                </Space>
              </List.Item>
            )}
          />

          <Modal
            open={returnOpen}
            title="Trả về bài tuyển dụng"
            okText="Trả về"
            cancelText="Hủy"
            okButtonProps={{ danger: true }}
            onCancel={() => setReturnOpen(false)}
            onOk={() => form.submit()}
            forceRender
          >
            <Form
              form={form}
              layout="vertical"
              onFinish={async (values) => {
                await act(`/bai-tuyen-dung/${record.maBai}/tra-ve`, { lyDo: values.lyDo }, 'Đã trả về bài tuyển dụng')
                setReturnOpen(false)
              }}
            >
              <Form.Item
                name="lyDo"
                label="Lý do trả về"
                rules={[
                  { required: true, message: 'Nhập lý do trả về.' },
                  { max: 500, message: 'Tối đa 500 ký tự.' },
                ]}
              >
                <Input.TextArea rows={3} maxLength={500} showCount />
              </Form.Item>
            </Form>
          </Modal>
        </>
      ) : null}

      <ChonHoSoModal
        open={chonHoSoOpen}
        submitting={applying}
        onCancel={() => setChonHoSoOpen(false)}
        onChon={(maHoSoCaNhan) => void apply(maHoSoCaNhan)}
      />
    </Modal>
  )
}
