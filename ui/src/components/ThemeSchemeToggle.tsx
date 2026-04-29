import { useTheme, type ColorScheme } from '../context/ThemeContext'

function SunIcon({ className }: { className?: string }) {
  return (
    <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" className={className}>
      <circle cx="12" cy="12" r="4" />
      <path d="M12 2v2" />
      <path d="M12 20v2" />
      <path d="m4.93 4.93 1.41 1.41" />
      <path d="m17.66 17.66 1.41 1.41" />
      <path d="M2 12h2" />
      <path d="M20 12h2" />
      <path d="m6.34 17.66-1.41 1.41" />
      <path d="m19.07 4.93-1.41 1.41" />
    </svg>
  )
}

function MoonIcon({ className }: { className?: string }) {
  return (
    <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" className={className}>
      <path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z" />
    </svg>
  )
}

export default function ThemeSchemeToggle() {
  const { scheme, setScheme } = useTheme()

  const pill = (s: ColorScheme) =>
    scheme === s
      ? 'bg-surface-container-lowest text-primary-container shadow-sm dark:bg-surface-container-low dark:text-primary-container'
      : 'text-on-surface-variant hover:text-on-surface dark:hover:text-on-surface'

  return (
    <div
      className="flex rounded-full p-0.5 gap-0.5 bg-surface-container dark:bg-surface-container-high"
      role="group"
      aria-label="配色方案"
    >
      <button
        type="button"
        onClick={() => setScheme('light')}
        className={`p-2 rounded-full transition-colors ${pill('light')}`}
        aria-pressed={scheme === 'light'}
        aria-label="浅色模式"
        title="浅色"
      >
        <SunIcon />
      </button>
      <button
        type="button"
        onClick={() => setScheme('dark')}
        className={`p-2 rounded-full transition-colors ${pill('dark')}`}
        aria-pressed={scheme === 'dark'}
        aria-label="深色模式"
        title="深色"
      >
        <MoonIcon />
      </button>
    </div>
  )
}
