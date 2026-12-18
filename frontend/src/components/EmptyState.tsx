import { Empty } from 'antd'
import type { ReactNode } from 'react'

interface EmptyStateProps {
  /** Tiêu đề/thông điệp chính khi chưa có dữ liệu. */
  title?: string
  /** Mô tả phụ dưới tiêu đề. */
  description?: ReactNode
  /** Icon tuỳ biến thay cho hình minh hoạ mặc định của Ant Design. */
  icon?: ReactNode
  /** Nút hành động (vd. "Tạo mới") hiển thị dưới mô tả. */
  action?: ReactNode
  /** Nội dung tuỳ biến thay toàn bộ (ưu tiên hơn title/description/action). */
  children?: ReactNode
  className?: string
}

/**
 * Trạng thái trống dùng chung toàn hệ thống (U1): icon + tiêu đề + mô tả + nút hành động.
 * DataTable dùng component này làm emptyText mặc định.
 */
export function EmptyState({
  title = 'Chưa có dữ liệu',
  description,
  icon,
  action,
  children,
  className,
}: EmptyStateProps) {
  if (children) {
    return <div className={className}>{children}</div>
  }

  return (
    <Empty
      className={className}
      image={icon ?? Empty.PRESENTED_IMAGE_SIMPLE}
      description={
        <div>
          <div style={{ color: '#64748b', fontWeight: 500 }}>{title}</div>
          {description ? <div className="ojt-empty-desc">{description}</div> : null}
        </div>
      }
      style={{ margin: '16px 0' }}
    >
      {action}
    </Empty>
  )
}
