import { Breadcrumb, Space, Typography } from 'antd'
import type { ReactNode } from 'react'

const { Title } = Typography

export interface PageBreadcrumbItem {
  label: string
  href?: string
}

interface PageHeaderProps {
  title: string
  description?: ReactNode
  /** Vùng actions bên phải (tên lịch sử — giữ nguyên để tương thích ngược). */
  extra?: ReactNode
  /** Tên mới của vùng actions bên phải; ưu tiên hơn `extra` khi có cả hai. */
  actions?: ReactNode
  /** Breadcrumb tuỳ chọn phía trên tiêu đề (danh sách nhãn hoặc node tự do). */
  breadcrumb?: ReactNode | PageBreadcrumbItem[]
}

/** Tiêu đề trang thống nhất cho toàn bộ giao diện (U1: thêm breadcrumb/actions, giữ nguyên props cũ). */
export function PageHeader({ title, description, extra, actions, breadcrumb }: PageHeaderProps) {
  const actionsNode = actions ?? extra

  return (
    <div className="ojt-page-header">
      <div className="ojt-page-header-main">
        {breadcrumb ? (
          <div className="ojt-page-breadcrumb">
            {Array.isArray(breadcrumb) ? (
              <Breadcrumb
                items={breadcrumb.map((item) =>
                  item.href ? { title: <a href={item.href}>{item.label}</a> } : { title: item.label },
                )}
              />
            ) : (
              breadcrumb
            )}
          </div>
        ) : null}
        <Title level={4} className="ojt-page-title">
          {title}
        </Title>
        {description ? <div className="ojt-page-desc">{description}</div> : null}
      </div>
      {actionsNode ? <Space wrap>{actionsNode}</Space> : null}
    </div>
  )
}
