import type { ThemeConfig } from 'antd'

/**
 * Theme Ant Design tập trung của toàn hệ thống (U1).
 * Mọi màu/token thương hiệu chỉ định nghĩa ở đây (và biến CSS --ojt-* trong index.css
 * được đồng bộ theo cùng bảng màu) — không hard-code màu chủ đạo trong component.
 */
export const FONT_FAMILY =
  "'Be Vietnam Pro', 'Segoe UI', Roboto, 'Helvetica Neue', Arial, 'Noto Sans', sans-serif"

/** Xanh dương trường (#0f5aa8) — màu chủ đạo duy nhất của theme. */
export const PRIMARY_COLOR = '#0f5aa8'
export const PRIMARY_STRONG = '#0b4684'
export const PRIMARY_SOFT = '#e8f1fa'

export const OJT_THEME: ThemeConfig = {
  token: {
    colorPrimary: PRIMARY_COLOR,
    colorInfo: PRIMARY_COLOR,
    colorLink: PRIMARY_STRONG,
    colorLinkHover: PRIMARY_COLOR,
    colorText: '#1f2937',
    colorTextSecondary: '#5b6779',
    colorBgLayout: '#f4f6fa',
    colorBorder: '#dce4ef',
    colorBorderSecondary: '#e8edf5',
    borderRadius: 8,
    borderRadiusLG: 12,
    fontFamily: FONT_FAMILY,
    fontSize: 14,
    controlHeight: 36,
  },
  components: {
    Layout: {
      headerBg: '#ffffff',
      bodyBg: '#f4f6fa',
      siderBg: '#ffffff',
    },
    Menu: {
      itemBg: '#ffffff',
      itemSelectedBg: PRIMARY_SOFT,
      itemSelectedColor: PRIMARY_STRONG,
      itemHoverBg: '#f2f7fc',
      itemBorderRadius: 8,
      itemMarginInline: 8,
      itemHeight: 40,
      groupTitleColor: '#8492a6',
      iconSize: 16,
    },
    Card: {
      headerFontSize: 15,
    },
    Table: {
      headerBg: '#f7f9fc',
      headerColor: '#33415c',
      rowHoverBg: '#f5f9fd',
      borderColor: '#edf1f7',
      headerSplitColor: '#e6ecf5',
      cellPaddingBlock: 10,
    },
    Input: {
      activeShadow: '0 0 0 3px rgba(15, 90, 168, 0.14)',
    },
    Select: {
      optionSelectedBg: PRIMARY_SOFT,
    },
    Button: {
      primaryShadow: 'none',
      defaultShadow: 'none',
      dangerShadow: 'none',
    },
    Pagination: {
      itemBg: 'transparent',
    },
  },
}
