import { NavLink, Outlet, useMatch } from 'react-router-dom'
import ThemeSchemeToggle from '../components/ThemeSchemeToggle'
import { useTheme } from '../context/ThemeContext'

const modes = [
  { to: '/', label: 'Basic' },
  { to: '/ai', label: 'AI' },
] as const

export default function AppLayout() {
  const isAiMode = useMatch('/ai')
  const { scheme } = useTheme()
  /** AI 沉浸式暗色顶栏：仅在「深色方案」且位于 AI 路由时启用；浅色方案下与 Basic 一致 */
  const immersiveAiChrome = !!isAiMode && scheme === 'dark'

  return (
    <div className="flex flex-col min-h-svh">
      <header
        className={`h-(--spacing-nav-height) shrink-0 flex items-center justify-between px-(--spacing-container-margin) border-b transition-colors ${
          immersiveAiChrome
            ? 'bg-bg-ai border-text-primary-light/10'
            : 'bg-surface-container-lowest border-border-subtle'
        }`}
      >
        <div className="flex items-center gap-3">
          <div className="w-8 h-8 rounded-lg bg-primary-container flex items-center justify-center">
            <span className="text-on-primary-container text-sm font-bold">A</span>
          </div>
          <span
            className={`text-lg font-semibold ${
              immersiveAiChrome ? 'text-text-primary-light' : 'text-text-primary-dark'
            }`}
          >
            Ad Agency Pro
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

      <main className="flex-1 flex">
        <Outlet />
      </main>
    </div>
  )
}
