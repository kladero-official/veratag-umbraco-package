import { HOST_TEXT } from './app/text/host-text'
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'

document.title = HOST_TEXT.documentTitle

const rootElement = document.getElementById('veratag-admin-root')

if (rootElement !== null) {
  createRoot(rootElement).render(
    <StrictMode>
      <App />
    </StrictMode>,
  )
}
