import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'

export type ColorScheme = 'light' | 'dark'

const STORAGE_KEY = 'falcon-color-scheme'

type ThemeContextValue = {
  scheme: ColorScheme
  setScheme: (s: ColorScheme) => void
}

const ThemeContext = createContext<ThemeContextValue | null>(null)

function readStoredScheme(): ColorScheme {
  if (typeof window === 'undefined') return 'light'
  const v = localStorage.getItem(STORAGE_KEY)
  return v === 'dark' ? 'dark' : 'light'
}

export function ThemeProvider({ children }: { children: React.ReactNode }) {
  const [scheme, setSchemeState] = useState<ColorScheme>(readStoredScheme)

  const setScheme = useCallback((s: ColorScheme) => {
    setSchemeState(s)
  }, [])

  useEffect(() => {
    const root = document.documentElement
    root.classList.toggle('dark', scheme === 'dark')
    localStorage.setItem(STORAGE_KEY, scheme)
  }, [scheme])

  const value = useMemo(() => ({ scheme, setScheme }), [scheme, setScheme])

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>
}

export function useTheme() {
  const ctx = useContext(ThemeContext)
  if (!ctx) throw new Error('useTheme must be used within ThemeProvider')
  return ctx
}
