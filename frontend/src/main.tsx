import { App as AntdApp, ConfigProvider } from 'antd'
import viVN from 'antd/es/locale/vi_VN'
import dayjs from 'dayjs'
import 'dayjs/locale/vi'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import App from './App'
import './index.css'

dayjs.locale('vi')

/** Font chính của giao diện; Segoe UI là phương án dự phòng khi không tải được Google Fonts. */
export const FONT_FAMILY =
  "'Be Vietnam Pro', 'Segoe UI', Roboto, 'Helvetica Neue', Arial, 'Noto Sans', sans-serif"

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ConfigProvider
      locale={viVN}
      theme={{
        token: {
          colorPrimary: '#1A6FE0',
          colorInfo: '#1A6FE0',
          colorLink: '#1256B8',
          colorLinkHover: '#1A6FE0',
          colorText: '#1F2937',
          colorTextSecondary: '#5B6779',
          colorBgLayout: '#F4F6FA',
          colorBorder: '#DCE4EF',
          colorBorderSecondary: '#E8EDF5',
          borderRadius: 8,
          borderRadiusLG: 12,
          fontFamily: FONT_FAMILY,
          fontSize: 14,
          controlHeight: 36,
        },
        components: {
          Layout: {
            headerBg: '#FFFFFF',
            bodyBg: '#F4F6FA',
            siderBg: '#FFFFFF',
          },
          Menu: {
            itemBg: '#FFFFFF',
            itemSelectedBg: '#EAF2FE',
            itemSelectedColor: '#1256B8',
            itemHoverBg: '#F3F7FD',
            itemBorderRadius: 8,
            itemMarginInline: 8,
            itemHeight: 40,
            groupTitleColor: '#8492A6',
            iconSize: 16,
          },
          Card: {
            headerFontSize: 15,
          },
          Table: {
            headerBg: '#F7F9FC',
            headerColor: '#33415C',
            rowHoverBg: '#F7FAFF',
            borderColor: '#EDF1F7',
            headerSplitColor: '#E6ECF5',
          },
          Input: {
            activeShadow: '0 0 0 3px rgba(26, 111, 224, 0.14)',
          },
          Select: {
            optionSelectedBg: '#EAF2FE',
          },
          Button: {
            primaryShadow: 'none',
            defaultShadow: 'none',
            dangerShadow: 'none',
          },
        },
      }}
    >
      <AntdApp>
        <App />
      </AntdApp>
    </ConfigProvider>
  </StrictMode>,
)
