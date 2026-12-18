import { App as AntdApp, ConfigProvider } from 'antd'
import viVN from 'antd/es/locale/vi_VN'
import dayjs from 'dayjs'
import 'dayjs/locale/vi'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import App from './App'
import './index.css'
import { FONT_FAMILY, OJT_THEME } from './theme'

dayjs.locale('vi')

export { FONT_FAMILY }

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ConfigProvider locale={viVN} theme={OJT_THEME}>
      <AntdApp>
        <App />
      </AntdApp>
    </ConfigProvider>
  </StrictMode>,
)
