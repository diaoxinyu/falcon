import { BrowserRouter, HashRouter, Routes, Route } from 'react-router-dom'
import AppLayout from './layouts/AppLayout'
import DashboardPage from './pages/DashboardPage'
import AiModePage from './pages/AiModePage'
import SettingsPage from './pages/SettingsPage'
import GoogleAdsPage from './pages/GoogleAdsPage'
import GoogleAdsCreatePage from './pages/GoogleAdsCreatePage'
import MetaAdsPage from './pages/MetaAdsPage'
import MetaAdsCreatePage from './pages/MetaAdsCreatePage'
import AssetLibraryPage from './pages/AssetLibraryPage'
import TagManagerPage from './pages/TagManagerPage'
import { isElectron } from './env'

const Router = isElectron ? HashRouter : BrowserRouter

export default function App() {
  return (
    <Router>
      <Routes>
        <Route element={<AppLayout />}>
          <Route index element={<DashboardPage />} />
          <Route path="ai" element={<AiModePage />} />
          <Route path="settings" element={<SettingsPage />} />
          <Route path="google-ads" element={<GoogleAdsPage />} />
          <Route path="google-ads/create" element={<GoogleAdsCreatePage />} />
          <Route path="meta-ads" element={<MetaAdsPage />} />
          <Route path="meta-ads/create" element={<MetaAdsCreatePage />} />
          <Route path="assets" element={<AssetLibraryPage />} />
          <Route path="tags" element={<TagManagerPage />} />
        </Route>
      </Routes>
    </Router>
  )
}
