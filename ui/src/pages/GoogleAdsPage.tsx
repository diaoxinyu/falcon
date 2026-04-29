import { Link } from 'react-router-dom'

const stats = [
  { label: 'Total Spend (MTD)', value: '$18,240', change: '+8.3% vs last month', trend: 'up' as const },
  { label: 'Active Campaigns', value: '9', change: 'Across Search & Display', trend: 'neutral' as const },
  { label: 'Avg. CPC', value: '$1.42', change: '-3.1% vs last month', trend: 'down' as const },
  { label: 'Total Conversions', value: '847', change: '+15.2% vs last month', trend: 'up' as const },
]

const campaigns = [
  { name: 'Q3 Search – Brand Keywords', type: 'Search', status: 'Active', budget: '$200/day', impressions: '124,500', clicks: '3,210', cpc: '$1.28', conversions: 214 },
  { name: 'Retargeting – Cart Abandoners', type: 'Display', status: 'Active', budget: '$80/day', impressions: '89,200', clicks: '1,540', cpc: '$0.94', conversions: 98 },
  { name: 'Product Launch – Generic Search', type: 'Search', status: 'Active', budget: '$350/day', impressions: '201,000', clicks: '5,890', cpc: '$1.76', conversions: 312 },
  { name: 'Competitor Targeting', type: 'Search', status: 'Paused', budget: '$120/day', impressions: '45,300', clicks: '980', cpc: '$2.10', conversions: 45 },
  { name: 'Display Prospecting', type: 'Display', status: 'Active', budget: '$60/day', impressions: '380,000', clicks: '2,100', cpc: '$0.52', conversions: 67 },
  { name: 'YouTube Awareness', type: 'Video', status: 'Ended', budget: '$500/day', impressions: '1,200,000', clicks: '18,400', cpc: '$0.38', conversions: 111 },
]

const statusStyle: Record<string, string> = {
  Active: 'bg-secondary-container/20 text-secondary',
  Paused: 'bg-outline-variant/30 text-on-surface-variant',
  Ended: 'bg-surface-container-high text-on-surface-variant',
}

const typeStyle: Record<string, string> = {
  Search: 'bg-blue-50 text-blue-600',
  Display: 'bg-purple-50 text-purple-600',
  Video: 'bg-red-50 text-red-600',
}

function GoogleLogo() {
  return (
    <svg width="28" height="28" viewBox="0 0 24 24" xmlns="http://www.w3.org/2000/svg">
      <path d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92c-.26 1.37-1.04 2.53-2.21 3.31v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.09z" fill="#4285F4"/>
      <path d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z" fill="#34A853"/>
      <path d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z" fill="#FBBC05"/>
      <path d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z" fill="#EA4335"/>
    </svg>
  )
}

export default function GoogleAdsPage() {
  return (
    <div className="flex-1 p-(--spacing-container-margin) overflow-auto">
      {/* Header */}
      <div className="flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <GoogleLogo />
          <div>
            <h1 className="text-[28px] font-semibold leading-[36px] tracking-[-0.02em] text-text-primary-dark">
              Google Ads
            </h1>
            <div className="flex items-center gap-1.5 mt-0.5">
              <span className="w-2 h-2 rounded-full bg-status-emerald inline-block" />
              <span className="text-xs text-on-surface-variant">账户已连接 · MCC-8823-4491</span>
            </div>
          </div>
        </div>
        <Link
          to="/google-ads/create"
          className="flex items-center gap-2 px-4 py-2.5 bg-primary-container text-on-primary-container rounded-lg text-sm font-medium hover:opacity-90 transition-opacity"
        >
          <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
            <path d="M5 12h14"/><path d="M12 5v14"/>
          </svg>
          新建 Google Ads 活动
        </Link>
      </div>

      {/* Stats */}
      <div className="grid grid-cols-4 gap-4 mb-6">
        {stats.map(s => (
          <div key={s.label} className="rounded-xl border border-border-subtle bg-surface-container-lowest p-4">
            <p className="text-xs font-semibold text-on-surface-variant tracking-wide uppercase mb-2">{s.label}</p>
            <p className="text-2xl font-semibold text-text-primary-dark leading-tight">{s.value}</p>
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
          <h2 className="text-base font-semibold text-text-primary-dark">活动列表</h2>
          <div className="flex items-center gap-2">
            <div className="flex items-center gap-2 px-3 py-1.5 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface-variant">
              <svg xmlns="http://www.w3.org/2000/svg" width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <circle cx="11" cy="11" r="8"/><path d="m21 21-4.3-4.3"/>
              </svg>
              <input type="text" placeholder="搜索活动..." className="bg-transparent outline-none text-sm w-36" />
            </div>
            <button className="px-3 py-1.5 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface-variant hover:bg-surface-container transition-colors flex items-center gap-1.5">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <polygon points="22 3 2 3 10 12.46 10 19 14 21 14 12.46 22 3"/>
              </svg>
              筛选
            </button>
          </div>
        </div>
        <div className="overflow-x-auto">
          <table className="w-full text-sm">
            <thead>
              <tr className="border-b border-border-subtle bg-surface-container-low">
                {['活动名称', '类型', '状态', '日预算', '展示量', '点击量', 'CPC', '转化'].map(h => (
                  <th key={h} className="text-left px-5 py-3 font-semibold text-on-surface-variant text-xs tracking-wider uppercase whitespace-nowrap">
                    {h}
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {campaigns.map(c => (
                <tr key={c.name} className="border-b border-border-subtle last:border-b-0 hover:bg-surface-container-low/50 transition-colors">
                  <td className="px-5 py-3.5 font-medium text-text-primary-dark">{c.name}</td>
                  <td className="px-5 py-3.5">
                    <span className={`inline-flex px-2 py-0.5 rounded text-xs font-medium ${typeStyle[c.type]}`}>{c.type}</span>
                  </td>
                  <td className="px-5 py-3.5">
                    <span className={`inline-flex px-2.5 py-0.5 rounded-full text-xs font-semibold ${statusStyle[c.status]}`}>{c.status}</span>
                  </td>
                  <td className="px-5 py-3.5 tabular-nums text-on-surface-variant">{c.budget}</td>
                  <td className="px-5 py-3.5 tabular-nums">{c.impressions}</td>
                  <td className="px-5 py-3.5 tabular-nums">{c.clicks}</td>
                  <td className="px-5 py-3.5 tabular-nums">{c.cpc}</td>
                  <td className="px-5 py-3.5 tabular-nums font-medium text-secondary">{c.conversions}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <div className="px-5 py-3 border-t border-border-subtle flex items-center justify-between text-sm text-on-surface-variant">
          <span>共 {campaigns.length} 条活动</span>
          <button className="font-medium text-primary hover:underline">查看全部</button>
        </div>
      </div>
    </div>
  )
}
