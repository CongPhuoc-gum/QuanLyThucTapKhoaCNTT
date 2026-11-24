import { Tag } from 'antd'
import { meta, type LabelMap } from '../constants/labels'

/** Hiển thị giá trị enum của backend thành Tag có nhãn + màu tiếng Việt. */
export function StatusTag({ map, value }: { map: LabelMap; value?: string | null }) {
  const item = meta(map, value)
  return <Tag color={item.color}>{item.label}</Tag>
}
