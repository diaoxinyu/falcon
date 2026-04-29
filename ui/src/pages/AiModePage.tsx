import { useRef, useState, useEffect } from 'react'
import { useTheme } from '../context/ThemeContext'

const MODELS = [
  { id: 'GPT-4', name: 'GPT-4', desc: 'High Intelligence & Reasoning' },
  { id: 'GPT-3.5', name: 'GPT-3.5', desc: 'Fast response for simple tasks' },
  { id: 'AdVantage Custom', name: 'AdVantage Custom', desc: 'Optimized for ad copy & metrics' },
] as const

export default function AiModePage() {
  const [input, setInput] = useState('')
  const [model, setModel] = useState<(typeof MODELS)[number]['id']>('GPT-4')
  const [isDropdownOpen, setIsDropdownOpen] = useState(false)
  const dropdownRef = useRef<HTMLDivElement>(null)
  const fileRef = useRef<HTMLInputElement>(null)
  const { scheme } = useTheme()
  const immersiveDark = scheme === 'dark'

  useEffect(() => {
    function handleClickOutside(event: MouseEvent) {
      if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
        setIsDropdownOpen(false)
      }
    }
    document.addEventListener('mousedown', handleClickOutside)
    return () => document.removeEventListener('mousedown', handleClickOutside)
  }, [])

  const shell = immersiveDark
    ? 'rounded-2xl bg-surface-ai-input ring-1 ring-inset ring-text-primary-light/8'
    : 'rounded-2xl border border-border-subtle bg-surface-container-lowest shadow-sm'

  const selectBtnClass = immersiveDark
    ? 'flex items-center gap-2 rounded-xl border-none bg-text-primary-light/5 hover:bg-text-primary-light/10 px-3 py-2 text-sm text-text-primary-light outline-none focus:ring-2 focus:ring-primary-container/40 transition-colors shrink-0'
    : 'flex items-center gap-2 rounded-xl border-none bg-surface-container-low hover:bg-surface-container px-3 py-2 text-sm text-on-surface outline-none focus:ring-2 focus:ring-primary-container transition-colors shrink-0'

  const dropdownMenuClass = immersiveDark
    ? 'absolute z-10 w-64 bottom-full mb-2 left-0 rounded-xl border border-text-primary-light/15 bg-[#2d2e31] py-1 shadow-xl'
    : 'absolute z-10 w-64 bottom-full mb-2 left-0 rounded-xl border border-border-subtle bg-surface-container-lowest py-1 shadow-xl'

  const dropdownItemClass = immersiveDark
    ? 'w-full text-left px-3 py-2 hover:bg-text-primary-light/5 transition-colors flex items-center justify-between'
    : 'w-full text-left px-3 py-2 hover:bg-surface-container transition-colors flex items-center justify-between'

  const iconBtn = immersiveDark
    ? 'shrink-0 p-2.5 rounded-xl text-text-primary-light/70 hover:bg-text-primary-light/8 hover:text-text-primary-light transition-colors'
    : 'shrink-0 p-2.5 rounded-xl text-on-surface-variant hover:bg-surface-container hover:text-on-surface transition-colors'

  return (
    <div
      className={
        immersiveDark ? 'flex-1 flex flex-col bg-bg-ai' : 'flex-1 flex flex-col bg-bg-basic'
      }
    >
      <div className="flex-1 flex items-center justify-center px-6">
        <div className="text-center max-w-lg">
          <div
            className={
              immersiveDark
                ? 'inline-flex items-center justify-center w-16 h-16 rounded-2xl bg-status-emerald/10 mb-6'
                : 'inline-flex items-center justify-center w-16 h-16 rounded-2xl bg-status-emerald/15 mb-6 text-status-emerald'
            }
          >
            <svg
              xmlns="http://www.w3.org/2000/svg"
              width="32"
              height="32"
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.5"
              strokeLinecap="round"
              strokeLinejoin="round"
            >
              <path d="M9.937 15.5A2 2 0 0 0 8.5 14.063l-6.135-1.582a.5.5 0 0 1 0-.962L8.5 9.936A2 2 0 0 0 9.937 8.5l1.582-6.135a.5.5 0 0 1 .963 0L14.063 8.5A2 2 0 0 0 15.5 9.937l6.135 1.581a.5.5 0 0 1 0 .964L15.5 14.063a2 2 0 0 0-1.437 1.437l-1.582 6.135a.5.5 0 0 1-.963 0z" />
              <path d="M20 3v4" />
              <path d="M22 5h-4" />
            </svg>
          </div>

          <h2
            className={
              immersiveDark
                ? 'text-2xl font-semibold text-text-primary-light mb-3'
                : 'text-2xl font-semibold text-text-primary-dark mb-3'
            }
          >
            How can I help you with your ad campaigns today?
          </h2>

          <div className="flex flex-wrap justify-center gap-2 mt-6">
            {[
              'Analyze campaign performance',
              'Optimize bid strategy',
              'Create new campaign',
              'Generate ad copy',
            ].map((suggestion) => (
              <button
                key={suggestion}
                type="button"
                onClick={() => setInput(suggestion)}
                className={
                  immersiveDark
                    ? 'px-4 py-2 rounded-full border border-text-primary-light/15 text-text-primary-light/70 text-sm hover:bg-text-primary-light/5 transition-colors'
                    : 'px-4 py-2 rounded-full border border-border-subtle bg-surface-container-lowest text-on-surface-variant text-sm hover:bg-surface-container hover:text-on-surface transition-colors'
                }
              >
                {suggestion}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* Composer */}
      <div className="p-(--spacing-container-margin) pt-0 pb-6">
        <div className="max-w-2xl mx-auto space-y-3">
          <div className={`${shell} p-2 flex items-end sm:items-center gap-2`}>
            
            <div className="relative shrink-0" ref={dropdownRef}>
              <button
                type="button"
                id="ai-model-btn"
                onClick={() => setIsDropdownOpen(!isDropdownOpen)}
                className={selectBtnClass}
                aria-haspopup="listbox"
                aria-expanded={isDropdownOpen}
              >
                <span className="font-medium">{MODELS.find(m => m.id === model)?.name}</span>
                <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" className={`transition-transform opacity-70 ${isDropdownOpen ? 'rotate-180' : ''}`}>
                  <path d="m6 9 6 6 6-6"/>
                </svg>
              </button>

              {isDropdownOpen && (
                <div className={dropdownMenuClass} role="listbox">
                  <div className="px-3 py-2 border-b border-border-subtle/50 mb-1">
                    <span className={immersiveDark ? 'text-xs font-semibold text-text-primary-light/55' : 'text-xs font-semibold text-on-surface-variant'}>Select Model</span>
                  </div>
                  {MODELS.map((m) => (
                    <button
                      key={m.id}
                      type="button"
                      role="option"
                      aria-selected={model === m.id}
                      onClick={() => {
                        setModel(m.id)
                        setIsDropdownOpen(false)
                      }}
                      className={dropdownItemClass}
                    >
                      <div className="flex flex-col items-start text-left">
                        <span className={`text-sm font-medium ${immersiveDark ? 'text-text-primary-light' : 'text-text-primary-dark'}`}>{m.name}</span>
                        <span className={`text-xs mt-0.5 ${immersiveDark ? 'text-text-primary-light/50' : 'text-on-surface-variant'}`}>{m.desc}</span>
                      </div>
                      {model === m.id && (
                        <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" className="text-primary-container shrink-0">
                          <path d="M20 6 9 17l-5-5"/>
                        </svg>
                      )}
                    </button>
                  ))}
                </div>
              )}
            </div>

            <div className="w-[1px] self-stretch my-1 bg-border-subtle/50 dark:bg-text-primary-light/10 hidden sm:block"></div>

            <div className="flex flex-1 items-center gap-2 w-full">
              <input ref={fileRef} type="file" accept="image/*" className="hidden" aria-hidden />
              <button
                type="button"
                className={iconBtn}
                aria-label="添加图片"
                title="添加图片"
                onClick={() => fileRef.current?.click()}
              >
                <svg xmlns="http://www.w3.org/2000/svg" width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <rect width="18" height="18" x="3" y="3" rx="2" ry="2" />
                  <circle cx="9" cy="9" r="2" />
                  <path d="m21 15-3.086-3.086a2 2 0 0 0-2.828 0L6 21" />
                </svg>
              </button>

              <input
                type="text"
                value={input}
                onChange={(e) => setInput(e.target.value)}
                placeholder="Ask anything about your campaigns..."
                className={
                  immersiveDark
                    ? 'min-h-11 flex-1 w-0 bg-transparent text-text-primary-light placeholder:text-text-primary-light/40 outline-none text-sm'
                    : 'min-h-11 flex-1 w-0 bg-transparent text-on-surface placeholder:text-on-surface-variant/70 outline-none text-sm'
                }
              />

              <button
                type="button"
                className="shrink-0 p-2.5 bg-primary-container text-on-primary-container rounded-xl hover:opacity-90 transition-opacity"
                aria-label="发送"
                title="发送"
              >
                <svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <path d="M14.536 21.686a.5.5 0 0 0 .937-.024l6.5-19a.496.496 0 0 0-.635-.635l-19 6.5a.5.5 0 0 0-.024.937l7.93 3.18a2 2 0 0 1 1.112 1.11z" />
                  <path d="m21.854 2.147-10.94 10.939" />
                </svg>
              </button>
            </div>
          </div>

          <p
            className={
              immersiveDark
                ? 'text-center text-xs text-text-primary-light/30'
                : 'text-center text-xs text-on-surface-variant'
            }
          >
            AdVantage AI can make mistakes. Consider verifying campaign data.
          </p>
        </div>
      </div>
    </div>
  )
}
