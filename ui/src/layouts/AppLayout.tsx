import { useState } from 'react'
import { NavLink, Outlet, useMatch } from 'react-router-dom'
import ThemeSchemeToggle from '../components/ThemeSchemeToggle'
import { useTheme } from '../context/ThemeContext'

const modes = [
  { to: '/', label: 'Basic' },
  { to: '/ai', label: 'AI' },
] as const

interface NavItem {
  label: string
  to?: string
  icon: React.ReactNode
  children?: { label: string; to: string }[]
}

function GoogleIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg">
      <path d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92c-.26 1.37-1.04 2.53-2.21 3.31v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.09z" fill="#4285F4"/>
      <path d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z" fill="#34A853"/>
      <path d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z" fill="#FBBC05"/>
      <path d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z" fill="#EA4335"/>
    </svg>
  )
}

function MetaIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg">
      <path d="M12 2C6.477 2 2 6.477 2 12c0 4.991 3.657 9.128 8.438 9.879V14.89h-2.54V12h2.54V9.797c0-2.506 1.492-3.89 3.777-3.89 1.094 0 2.238.195 2.238.195v2.46h-1.26c-1.243 0-1.63.771-1.63 1.562V12h2.773l-.443 2.89h-2.33v6.989C18.343 21.129 22 16.99 22 12c0-5.523-4.477-10-10-10z" fill="#1877F2"/>
    </svg>
  )
}

function DashboardIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="3" width="7" height="7" rx="1"/>
      <rect x="14" y="3" width="7" height="7" rx="1"/>
      <rect x="3" y="14" width="7" height="7" rx="1"/>
      <rect x="14" y="14" width="7" height="7" rx="1"/>
    </svg>
  )
}

function ReportsIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <line x1="18" y1="20" x2="18" y2="10"/>
      <line x1="12" y1="20" x2="12" y2="4"/>
      <line x1="6" y1="20" x2="6" y2="14"/>
    </svg>
  )
}

function AssetsIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <rect x="3" y="3" width="18" height="18" rx="2"/>
      <circle cx="8.5" cy="8.5" r="1.5"/>
      <polyline points="21 15 16 10 5 21"/>
    </svg>
  )
}

function TagsIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
      <path d="M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z"/>
      <line x1="7" y1="7" x2="7.01" y2="7"/>
    </svg>
  )
}

function ChevronDown({ open }: { open: boolean }) {
  return (
    <svg
      width="14"
      height="14"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      className={`transition-transform duration-200 ${open ? 'rotate-180' : ''}`}
    >
      <polyline points="6 9 12 15 18 9"/>
    </svg>
  )
}

function SidebarSection({ item }: { item: NavItem }) {
  const [open, setOpen] = useState(true)

  if (!item.children) {
    return (
      <NavLink
        to={item.to!}
        end={item.to === '/'}
        className={({ isActive }) =>
          `flex items-center gap-2.5 px-3 py-2 rounded-lg text-sm font-medium transition-colors ${
            isActive
              ? 'bg-primary/10 text-primary'
              : 'text-on-surface-variant hover:bg-surface-container hover:text-on-surface'
          }`
        }
      >
        <span className="shrink-0">{item.icon}</span>
        {item.label}
      </NavLink>
    )
  }

  return (
    <div>
      <button
        onClick={() => setOpen(v => !v)}
        className="w-full flex items-center gap-2.5 px-3 py-2 rounded-lg text-sm font-medium text-on-surface-variant hover:bg-surface-container hover:text-on-surface transition-colors"
      >
        <span className="shrink-0">{item.icon}</span>
        <span className="flex-1 text-left">{item.label}</span>
        <ChevronDown open={open} />
      </button>
      {open && (
        <div className="ml-6 mt-0.5 flex flex-col gap-0.5 border-l border-border-subtle pl-3">
          {item.children.map(child => (
            <NavLink
              key={child.to}
              to={child.to}
              end
              className={({ isActive }) =>
                `px-2.5 py-1.5 rounded-md text-sm transition-colors ${
                  isActive
                    ? 'text-primary font-medium bg-primary/8'
                    : 'text-on-surface-variant hover:text-on-surface hover:bg-surface-container'
                }`
              }
            >
              {child.label}
            </NavLink>
          ))}
        </div>
      )}
    </div>
  )
}

const navItems: NavItem[] = [
  {
    label: '概览',
    to: '/',
    icon: <DashboardIcon />,
  },
  {
    label: 'Google Ads',
    icon: <GoogleIcon />,
    children: [
      { label: '活动列表', to: '/google-ads' },
      { label: '发布广告', to: '/google-ads/create' },
    ],
  },
  {
    label: 'Meta Ads',
    icon: <MetaIcon />,
    children: [
      { label: '活动列表', to: '/meta-ads' },
      { label: '发布广告', to: '/meta-ads/create' },
    ],
  },
  {
    label: '素材库',
    to: '/assets',
    icon: <AssetsIcon />,
  },
  {
    label: '标签管理',
    to: '/tags',
    icon: <TagsIcon />,
  },
  {
    label: '报表',
    to: '/reports',
    icon: <ReportsIcon />,
  },
]

export default function AppLayout() {
  const isAiMode = useMatch('/ai')
  const { scheme } = useTheme()
  const immersiveAiChrome = !!isAiMode && scheme === 'dark'

  return (
    <div className="flex flex-col min-h-svh">
      {/* Top Nav */}
      <header
        className={`h-(--spacing-nav-height) shrink-0 flex items-center justify-between px-(--spacing-container-margin) border-b transition-colors z-10 ${
          immersiveAiChrome
            ? 'bg-bg-ai border-text-primary-light/10'
            : 'bg-surface-container-lowest border-border-subtle'
        }`}
      >
        <div className="flex items-center gap-3">
          <div className="w-8 h-8 rounded-lg bg-primary-container flex items-center justify-center">
            <span className="text-on-primary-container text-sm font-bold">F</span>
          </div>
          <span
            className={`text-lg font-semibold ${
              immersiveAiChrome ? 'text-text-primary-light' : 'text-text-primary-dark'
            }`}
          >
            Falcon Ad Manager
          </span>
        </div>

        <nav
          className={`flex rounded-full p-1 gap-1 ${
            immersiveAiChrome ? 'bg-surface-ai-input' : 'bg-surface-container'
          }`}
        >
          {modes.map((m) => (
            <NavLink
              key={m.to}
              to={m.to}
              end={m.to === '/'}
              className={({ isActive }) =>
                `px-5 py-1.5 rounded-full text-sm font-medium transition-colors ${
                  isActive
                    ? 'bg-primary-container text-on-primary-container shadow-sm'
                    : immersiveAiChrome
                      ? 'text-text-primary-light/60 hover:text-text-primary-light'
                      : 'text-on-surface-variant hover:text-on-surface'
                }`
              }
            >
              {m.label}
            </NavLink>
          ))}
        </nav>

        <div className="flex items-center gap-2">
          <ThemeSchemeToggle />
          <NavLink
            to="/settings"
            className={`p-2 rounded-lg transition-colors ${
              immersiveAiChrome
                ? 'text-text-primary-light/60 hover:bg-surface-ai-input hover:text-text-primary-light'
                : 'text-on-surface-variant hover:bg-surface-container'
            }`}
            aria-label="Settings"
          >
            <svg xmlns="http://www.w3.org/2000/svg" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <path d="M12.22 2h-.44a2 2 0 0 0-2 2v.18a2 2 0 0 1-1 1.73l-.43.25a2 2 0 0 1-2 0l-.15-.08a2 2 0 0 0-2.73.73l-.22.38a2 2 0 0 0 .73 2.73l.15.1a2 2 0 0 1 1 1.72v.51a2 2 0 0 1-1 1.74l-.15.09a2 2 0 0 0-.73 2.73l.22.38a2 2 0 0 0 2.73.73l.15-.08a2 2 0 0 1 2 0l.43.25a2 2 0 0 1 1 1.73V20a2 2 0 0 0 2 2h.44a2 2 0 0 0 2-2v-.18a2 2 0 0 1 1-1.73l.43-.25a2 2 0 0 1 2 0l.15.08a2 2 0 0 0 2.73-.73l.22-.39a2 2 0 0 0-.73-2.73l-.15-.08a2 2 0 0 1-1-1.74v-.5a2 2 0 0 1 1-1.74l.15-.09a2 2 0 0 0 .73-2.73l-.22-.38a2 2 0 0 0-2.73-.73l-.15.08a2 2 0 0 1-2 0l-.43-.25a2 2 0 0 1-1-1.73V4a2 2 0 0 0-2-2z" />
              <circle cx="12" cy="12" r="3" />
            </svg>
          </NavLink>
        </div>
      </header>

      <div className="flex flex-1 min-h-0">
        {/* Global Sidebar — Basic mode only */}
        {!isAiMode && (
          <aside className="w-(--spacing-sidebar-width) shrink-0 border-r border-border-subtle bg-surface-container-low flex flex-col p-3 gap-1 overflow-y-auto">
            {navItems.map(item => (
              <SidebarSection key={item.label} item={item} />
            ))}
          </aside>
        )}

        <main className="flex-1 flex min-w-0">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
