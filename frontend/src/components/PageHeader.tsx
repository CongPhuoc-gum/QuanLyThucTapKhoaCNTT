import { Space, Typography } from 'antd'
import type { ReactNode } from 'react'

const { Title } = Typography

interface PageHeaderProps {
  title: string
  description?: ReactNode
  extra?: ReactNode
}

/** Tiêu đề trang thống nhất cho toàn bộ giao diện. */
export function PageHeader({ title, description, extra }: PageHeaderProps) {
  return (
    <div className="ojt-page-header">
      <div>
        <Title level={4} className="ojt-page-title">
          {title}
        </Title>
        {description ? <div className="ojt-page-desc">{description}</div> : null}
      </div>
      {extra ? <Space wrap>{extra}</Space> : null}
    </div>
  )
}
