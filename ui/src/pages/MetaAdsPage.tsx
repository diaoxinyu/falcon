import { Link } from 'react-router-dom'

const stats = [
  { label: 'Total Spend (MTD)', value: '$6,260', change: '+4.1% vs last month', trend: 'up' as const },
  { label: '触达人数', value: '284K', change: '+22.5% vs last month', trend: 'up' as const },
  { label: 'CPM', value: '$22.03', change: '-8.2% vs last month', trend: 'down' as const },
  { label: '平均频次', value: '3.2x', change: 'Per user this month', trend: 'neutral' as const },
]

const campaigns = [
  { name: 'Brand Awareness – Summer', objective: 'Awareness', status: 'Active', budget: '$120/day', reach: '98,400', impressions: '314,880', cpm: '$19.10', frequency: '3.2' },
  { name: 'Traffic – Blog Readers', objective: 'Traffic', status: 'Active', budget: '$60/day', reach: '42,100', impressions: '126,300', cpm: '$14.20', frequency: '3.0' },
  { name: 'Lead Gen – Free Trial', objective: 'Leads', status: 'Active', budget: '$200/day', reach: '76,300', impressions: '198,380', cpm: '$30.30', frequency: '2.6' },
  { name: 'Retargeting – Site Visitors', objective: 'Conversions', status: 'Paused', budget: '$80/day', reach: '12,500', impressions: '87,500', cpm: '$45.71', frequency: '7.0' },
  { name: 'Product Launch – Lookalike', objective: 'Conversions', status: 'Ended', budget: '$300/day', reach: '201,000', impressions: '603,000', cpm: '$24.87', frequency: '3.0' },
]

const statusStyle: Record<string, string> = {
  Active: 'bg-secondary-container/20 text-secondary',
  Paused: 'bg-outline-variant/30 text-on-surface-variant',
  Ended: 'bg-surface-container-high text-on-surface-variant',
}

const objectiveStyle: Record<string, string> = {
  Awareness: 'bg-purple-50 text-purple-600',
  Traffic: 'bg-blue-50 text-blue-600',
  Leads: 'bg-green-50 text-green-700',
  Conversions: 'bg-orange-50 text-orange-600',
}

function MetaLogo() {
  return (
    <svg width="28" height="28" viewBox="0 0 50 50" fill="none" xmlns="http://www.w3.org/2000/svg">
      <defs>
        <linearGradient id="meta-g1" x1="0%" y1="50%" x2="100%" y2="50%">
          <stop offset="0%" stopColor="#0064E1"/>
          <stop offset="40%" stopColor="#0064E1"/>
          <stop offset="83%" stopColor="#0073EE"/>
          <stop offset="100%" stopColor="#0082FB"/>
        </linearGradient>
        <linearGradient id="meta-g2" x1="0%" y1="0%" x2="0%" y2="100%">
          <stop offset="0%" stopColor="#0082FB"/>
          <stop offset="100%" stopColor="#0064E0"/>
        </linearGradient>
      </defs>
      <path d="M7.5 28.5C7.5 35.5 11.5 40.5 17 40.5C20 40.5 22.5 39 25 35.5C27.5 39 30 40.5 33 40.5C38.5 40.5 42.5 35.5 42.5 28.5C42.5 24.5 41 21 38.5 18.5C36.5 16.5 33.5 15.5 30.5 16C28.5 16.5 26.5 17.5 25 19C23.5 17.5 21.5 16.5 19.5 16C16.5 15.5 13.5 16.5 11.5 18.5C9 21 7.5 24.5 7.5 28.5Z" fill="url(#meta-g2)"/>
      <path d="M25 19C23.5 17.5 21.5 16.5 19.5 16C16.5 15.5 13.5 16.5 11.5 18.5C9 21 7.5 24.5 7.5 28.5C7.5 32 8.5 35 10.5 37C12 38.5 14 39.5 17 40.5C20 41.5 22.5 39 25 35.5L25 19Z" fill="url(#meta-g1)"/>
    </svg>
  )
}

export default function MetaAdsPage() {
  return (
    <div className="flex-1 p-(--spacing-container-margin) overflow-auto">
      {/* Header */}
      <div className="flex items-center justify-between mb-6">
        <div className="flex items-center gap-3">
          <MetaLogo />
          <div>
            <h1 className="text-[28px] font-semibold leading-[36px] tracking-[-0.02em] text-text-primary-dark">
              Meta Ads
            </h1>
            <div className="flex items-center gap-1.5 mt-0.5">
              <span className="w-2 h-2 rounded-full bg-status-emerald inline-block" />
              <span className="text-xs text-on-surface-variant">账户已连接 · act_291048837</span>
            </div>
          </div>
        </div>
        <Link
          to="/meta-ads/create"
          className="flex items-center gap-2 px-4 py-2.5 rounded-lg text-sm font-medium hover:opacity-90 transition-opacity"
          style={{ backgroundColor: '#1877F2', color: '#ffffff' }}
        >
          <svg xmlns="http://www.w3.org/2000/svg" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
            <path d="M5 12h14"/><path d="M12 5v14"/>
          </svg>
          新建 Meta Ads 活动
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

      {/* Meta Ads Manager banner */}
      <div className="mb-5 rounded-xl border border-[#1877F2]/20 bg-[#1877F2]/5 px-4 py-3 flex items-center gap-3">
        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#1877F2" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <circle cx="12" cy="12" r="10"/><line x1="12" y1="8" x2="12" y2="12"/><line x1="12" y1="16" x2="12.01" y2="16"/>
        </svg>
        <p className="text-sm text-[#1877F2]">
          通过 Meta Marketing API 管理 Facebook、Instagram 和 Audience Network 上的广告活动。
        </p>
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
                {['活动名称', '目标', '状态', '日预算', '触达', '展示量', 'CPM', '频次'].map(h => (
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
                    <span className={`inline-flex px-2 py-0.5 rounded text-xs font-medium ${objectiveStyle[c.objective]}`}>{c.objective}</span>
                  </td>
                  <td className="px-5 py-3.5">
                    <span className={`inline-flex px-2.5 py-0.5 rounded-full text-xs font-semibold ${statusStyle[c.status]}`}>{c.status}</span>
                  </td>
                  <td className="px-5 py-3.5 tabular-nums text-on-surface-variant">{c.budget}</td>
                  <td className="px-5 py-3.5 tabular-nums">{c.reach}</td>
                  <td className="px-5 py-3.5 tabular-nums">{c.impressions}</td>
                  <td className="px-5 py-3.5 tabular-nums">{c.cpm}</td>
                  <td className="px-5 py-3.5 tabular-nums font-medium">{c.frequency}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <div className="px-5 py-3 border-t border-border-subtle flex items-center justify-between text-sm text-on-surface-variant">
          <span>共 {campaigns.length} 条活动</span>
          <button className="font-medium hover:underline" style={{ color: '#1877F2' }}>查看全部</button>
        </div>
      </div>
    </div>
  )
}
