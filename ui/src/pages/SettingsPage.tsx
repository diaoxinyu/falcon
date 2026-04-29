import { useState } from 'react'

const timezones = [
  '(GMT-05:00) Eastern Time (US & Canada)',
  '(GMT-08:00) Pacific Time (US & Canada)',
  '(GMT+00:00) Universal Time Coordinated',
]

const languages = ['English (US)', 'Spanish', 'French']

const notificationGroups = [
  {
    title: 'Campaign Alerts',
    description: 'Receive notifications when a campaign starts, ends, or hits budget limits.',
    email: true,
    inApp: true,
  },
  {
    title: 'Weekly Reports',
    description: 'Get a summary of your account performance delivered every Monday.',
    email: true,
    inApp: false,
  },
  {
    title: 'AI Insights',
    description: 'Proactive suggestions and optimization alerts from AdVantage AI.',
    email: false,
    inApp: true,
  },
]

function Toggle({ enabled }: { enabled: boolean }) {
  const [on, setOn] = useState(enabled)
  return (
    <button
      type="button"
      onClick={() => setOn(!on)}
      className={`relative w-10 h-6 rounded-full transition-colors ${on ? 'bg-primary-container' : 'bg-border-subtle'}`}
    >
      <div className={`w-4 h-4 bg-surface-container-lowest rounded-full absolute top-1 transition-transform ${on ? 'translate-x-5' : 'translate-x-1'}`} />
    </button>
  )
}

const sidebarItems = ['Account', 'API Keys', 'Notifications', 'Team']

export default function SettingsPage() {
  return (
    <div className="flex flex-1">
      {/* Sidebar */}
      <aside className="w-(--spacing-sidebar-width) shrink-0 border-r border-border-subtle bg-surface-container-low p-(--spacing-gutter) flex flex-col gap-1">
        <h2 className="px-3 text-xs font-semibold text-on-surface-variant uppercase tracking-wider mb-2">Settings</h2>
        <nav className="flex flex-col gap-0.5">
          {sidebarItems.map((item, i) => (
            <button
              key={item}
              className={`text-left px-3 py-2.5 rounded-lg text-sm font-medium transition-colors ${
                i === 0
                  ? 'bg-primary-container/10 text-primary-container'
                  : 'text-on-surface-variant hover:bg-surface-container hover:text-on-surface'
              }`}
            >
              {item}
            </button>
          ))}
        </nav>
      </aside>

      {/* Main Content */}
      <div className="flex-1 p-(--spacing-container-margin) overflow-auto">
        <div className="max-w-2xl mx-auto">
        <h1 className="text-[32px] font-semibold leading-[40px] tracking-[-0.02em] text-text-primary-dark mb-1">
          Settings
        </h1>
        <p className="text-sm text-on-surface-variant mb-8">
          Manage your account preferences, API keys, and notification settings.
        </p>

        <div className="flex flex-col gap-8">
          {/* Account Preferences */}
          <section className="rounded-xl border border-border-subtle bg-surface-container-lowest p-6">
            <h2 className="text-lg font-semibold text-text-primary-dark mb-5">Account Preferences</h2>
            <div className="grid grid-cols-2 gap-4">
              <label className="flex flex-col gap-1.5">
                <span className="text-xs font-semibold text-on-surface-variant tracking-wide">First Name</span>
                <input
                  type="text"
                  className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface outline-none focus:border-primary-container transition-colors"
                />
              </label>
              <label className="flex flex-col gap-1.5">
                <span className="text-xs font-semibold text-on-surface-variant tracking-wide">Last Name</span>
                <input
                  type="text"
                  className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface outline-none focus:border-primary-container transition-colors"
                />
              </label>
              <label className="flex flex-col gap-1.5 col-span-2">
                <span className="text-xs font-semibold text-on-surface-variant tracking-wide">Email Address</span>
                <input
                  type="email"
                  className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface outline-none focus:border-primary-container transition-colors"
                />
              </label>
              <label className="flex flex-col gap-1.5">
                <span className="text-xs font-semibold text-on-surface-variant tracking-wide">Timezone</span>
                <select className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface outline-none focus:border-primary-container transition-colors">
                  {timezones.map((tz) => (
                    <option key={tz}>{tz}</option>
                  ))}
                </select>
              </label>
              <label className="flex flex-col gap-1.5">
                <span className="text-xs font-semibold text-on-surface-variant tracking-wide">Language</span>
                <select className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface outline-none focus:border-primary-container transition-colors">
                  {languages.map((l) => (
                    <option key={l}>{l}</option>
                  ))}
                </select>
              </label>
            </div>
          </section>

          {/* API Keys */}
          <section className="rounded-xl border border-border-subtle bg-surface-container-lowest p-6">
            <div className="flex items-center justify-between mb-2">
              <h2 className="text-lg font-semibold text-text-primary-dark">API Keys</h2>
              <button className="flex items-center gap-1.5 text-sm font-medium text-primary-container hover:underline">
                <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M5 12h14"/><path d="M12 5v14"/></svg>
                Generate New Key
              </button>
            </div>
            <p className="text-xs text-on-surface-variant mb-5">
              Use these keys to authenticate API requests. Keep them secure and never share them in publicly accessible areas.
            </p>

            <div className="flex flex-col gap-3">
              {/* Production Key */}
              <div className="flex items-center justify-between p-3 rounded-lg bg-surface-container-low border border-border-subtle">
                <div className="flex-1">
                  <div className="flex items-center gap-2 mb-1">
                    <span className="text-sm font-medium text-on-surface">Production Key</span>
                    <span className="text-[10px] font-semibold px-1.5 py-0.5 rounded bg-secondary-container/20 text-secondary uppercase tracking-wider">Active</span>
                  </div>
                  <code className="text-xs text-on-surface-variant font-mono">pk_live_***********************************</code>
                </div>
                <div className="flex items-center gap-1">
                  <button className="p-1.5 rounded-md text-on-surface-variant hover:bg-surface-container transition-colors" title="Reveal">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0"/><circle cx="12" cy="12" r="3"/></svg>
                  </button>
                  <button className="p-1.5 rounded-md text-on-surface-variant hover:bg-surface-container transition-colors" title="Copy">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><rect width="14" height="14" x="8" y="8" rx="2" ry="2"/><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"/></svg>
                  </button>
                  <button className="p-1.5 rounded-md text-error hover:bg-error-container/30 transition-colors" title="Delete">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M3 6h18"/><path d="M19 6v14c0 1-1 2-2 2H7c-1 0-2-1-2-2V6"/><path d="M8 6V4c0-1 1-2 2-2h4c1 0 2 1 2 2v2"/></svg>
                  </button>
                </div>
              </div>

              {/* Test Key */}
              <div className="flex items-center justify-between p-3 rounded-lg bg-surface-container-low border border-border-subtle">
                <div className="flex-1">
                  <div className="flex items-center gap-2 mb-1">
                    <span className="text-sm font-medium text-on-surface">Test Key</span>
                  </div>
                  <code className="text-xs text-on-surface-variant font-mono">tk_test_8f92a1b3c4d5e6f7g8h9i0j1k2l3m4n5</code>
                </div>
                <div className="flex items-center gap-1">
                  <button className="p-1.5 rounded-md text-on-surface-variant hover:bg-surface-container transition-colors" title="Copy">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><rect width="14" height="14" x="8" y="8" rx="2" ry="2"/><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"/></svg>
                  </button>
                  <button className="p-1.5 rounded-md text-on-surface-variant hover:bg-surface-container transition-colors" title="Refresh">
                    <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"><path d="M21 12a9 9 0 0 0-9-9 9.75 9.75 0 0 0-6.74 2.74L3 8"/><path d="M3 3v5h5"/><path d="M3 12a9 9 0 0 0 9 9 9.75 9.75 0 0 0 6.74-2.74L21 16"/><path d="M16 16h5v5"/></svg>
                  </button>
                </div>
              </div>
            </div>
          </section>

          {/* Notification Settings */}
          <section className="rounded-xl border border-border-subtle bg-surface-container-lowest p-6">
            <h2 className="text-lg font-semibold text-text-primary-dark mb-5">Notification Settings</h2>
            <div className="flex flex-col gap-5">
              {notificationGroups.map((group) => (
                <div key={group.title} className="flex items-start justify-between">
                  <div className="flex-1 pr-6">
                    <h3 className="text-sm font-medium text-on-surface">{group.title}</h3>
                    <p className="text-xs text-on-surface-variant mt-0.5">{group.description}</p>
                  </div>
                  <div className="flex items-center gap-4">
                    <div className="flex items-center gap-2">
                      <span className="text-xs text-on-surface-variant">Email</span>
                      <Toggle enabled={group.email} />
                    </div>
                    <div className="flex items-center gap-2">
                      <span className="text-xs text-on-surface-variant">In-app</span>
                      <Toggle enabled={group.inApp} />
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </section>

          {/* Actions */}
          <div className="flex justify-end gap-3 pb-6">
            <button className="px-5 py-2.5 rounded-lg border border-border-subtle text-sm font-medium text-on-surface-variant hover:bg-surface-container transition-colors">
              Cancel
            </button>
            <button className="px-5 py-2.5 rounded-lg bg-primary-container text-on-primary-container text-sm font-medium hover:opacity-90 transition-opacity">
              Save Changes
            </button>
          </div>
        </div>
      </div>
    </div>
    </div>
  )
}
