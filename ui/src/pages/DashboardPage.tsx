const stats = [
  {
    label: 'Total Spend (MTD)',
    value: '$24,500',
    change: '+12% vs last month',
    trend: 'up' as const,
    icon: (
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <rect x="1" y="4" width="22" height="16" rx="2" ry="2"/><line x1="1" y1="10" x2="23" y2="10"/>
      </svg>
    ),
  },
  {
    label: 'Active Campaigns',
    value: '14',
    change: 'Across 3 networks',
    trend: 'neutral' as const,
    icon: (
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <polygon points="23 7 16 12 23 17 23 7"/><rect x="1" y="5" width="15" height="14" rx="2" ry="2"/>
      </svg>
    ),
  },
  {
    label: 'Avg. CPA',
    value: '$42.80',
    change: '-5% vs last month',
    trend: 'down' as const,
    icon: (
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
        <circle cx="12" cy="12" r="10"/><path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3"/><line x1="12" y1="17" x2="12.01" y2="17"/>
      </svg>
    ),
  },
]

const campaigns = [
  { name: 'Q3 Search - Retargeting', platform: 'Google', status: 'Active', spend: '$4,250', conversions: 124, cpa: '$34.27' },
  { name: 'Product Launch - Display', platform: 'Google', status: 'Active', spend: '$8,100', conversions: 89, cpa: '$91.01' },
  { name: 'Social Brand Awareness', platform: 'Meta', status: 'Paused', spend: '$1,200', conversions: 12, cpa: '$100.00' },
  { name: 'Email Sequence - Leads', platform: 'Meta', status: 'Error', spend: '$500', conversions: 0, cpa: '—' },
]

const statusColor: Record<string, string> = {
  Active: 'bg-secondary-container/20 text-secondary',
  Paused: 'bg-outline-variant/30 text-on-surface-variant',
  Error: 'bg-error-container text-error',
}

const platformColor: Record<string, string> = {
  Google: 'bg-blue-50 text-blue-600',
  Meta: 'bg-indigo-50 text-indigo-600',
}

export default function DashboardPage() {
  return (
    <div className="flex-1 p-(--spacing-container-margin) overflow-auto">
      {/* Header */}
      <div className="flex items-center justify-between mb-6">
        <div>
          <h1 className="text-[32px] font-semibold leading-[40px] tracking-[-0.02em] text-text-primary-dark">
            Campaign Overview
          </h1>
          <p className="text-sm text-on-surface-variant mt-1">
            Manage and monitor your active advertising efforts across all platforms.
          </p>
        </div>
        <button className="flex items-center gap-2 px-4 py-2.5 bg-primary-container text-on-primary-container rounded-lg text-sm font-medium hover:opacity-90 transition-opacity">
          <svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <path d="M5 12h14"/><path d="M12 5v14"/>
          </svg>
          Create New Campaign
        </button>
      </div>

      {/* Stats Cards */}
      <div className="grid grid-cols-3 gap-(--spacing-gutter) mb-6">
        {stats.map((s) => (
          <div key={s.label} className="rounded-xl border border-border-subtle bg-surface-container-lowest p-5">
            <div className="flex items-center justify-between mb-3">
              <span className="text-xs font-semibold text-on-surface-variant tracking-wide uppercase">
                {s.label}
              </span>
              <span className="text-on-surface-variant">{s.icon}</span>
            </div>
            <p className="text-[28px] font-semibold text-text-primary-dark leading-tight">{s.value}</p>
            <p className={`text-xs mt-1.5 font-medium ${
              s.trend === 'up' ? 'text-secondary' : s.trend === 'down' ? 'text-secondary' : 'text-on-surface-variant'
            }`}>
              {s.change}
            </p>
          </div>
        ))}
      </div>

      {/* Campaigns Table */}
      <div className="rounded-xl border border-border-subtle bg-surface-container-lowest overflow-hidden">
        <div className="flex items-center justify-between px-5 py-4 border-b border-border-subtle">
          <h2 className="text-lg font-semibold text-text-primary-dark">Active Campaigns</h2>
          <div className="flex items-center gap-2 px-3 py-1.5 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface-variant">
            <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/>
            </svg>
            <input
              type="text"
              placeholder="Search campaigns..."
              className="bg-transparent outline-none text-sm w-40"
            />
          </div>
        </div>
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b border-border-subtle bg-surface-container-low">
              {['Campaign Name', 'Platform', 'Status', 'Spend', 'Conversions', 'CPA'].map((h) => (
                <th key={h} className="text-left px-5 py-3 font-semibold text-on-surface-variant text-xs tracking-wider uppercase">
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {campaigns.map((c) => (
              <tr key={c.name} className="border-b border-border-subtle last:border-b-0 hover:bg-surface-container-low/50 transition-colors">
                <td className="px-5 py-3.5 font-medium text-text-primary-dark">{c.name}</td>
                <td className="px-5 py-3.5">
                  <span className={`inline-flex px-2 py-0.5 rounded text-xs font-medium ${platformColor[c.platform]}`}>
                    {c.platform}
                  </span>
                </td>
                <td className="px-5 py-3.5">
                  <span className={`inline-flex px-2.5 py-0.5 rounded-full text-xs font-semibold ${statusColor[c.status]}`}>
                    {c.status}
                  </span>
                </td>
                <td className="px-5 py-3.5 tabular-nums">{c.spend}</td>
                <td className="px-5 py-3.5 tabular-nums">{c.conversions}</td>
                <td className="px-5 py-3.5 tabular-nums">{c.cpa}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <div className="px-5 py-3 border-t border-border-subtle text-center">
          <button className="text-sm font-medium text-primary-container hover:underline">
            View All Campaigns
          </button>
        </div>
      </div>
    </div>
  )
}
