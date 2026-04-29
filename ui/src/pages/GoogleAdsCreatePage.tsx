import { useState } from 'react'
import { useNavigate } from 'react-router-dom'

const STEPS = ['活动基础', '受众与投放', '广告素材']

const GOALS = [
  {
    id: 'sales',
    label: '销售',
    desc: '推动在线、应用内、电话或实体店销售',
    icon: (
      <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M6 2 3 6v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6l-3-4z"/><line x1="3" y1="6" x2="21" y2="6"/>
        <path d="M16 10a4 4 0 0 1-8 0"/>
      </svg>
    ),
  },
  {
    id: 'leads',
    label: '潜在客户',
    desc: '通过鼓励客户采取行动来获取潜在客户',
    icon: (
      <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/>
        <path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>
      </svg>
    ),
  },
  {
    id: 'traffic',
    label: '网站流量',
    desc: '吸引合适的用户访问您的网站',
    icon: (
      <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/>
        <path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/>
      </svg>
    ),
  },
  {
    id: 'awareness',
    label: '品牌认知',
    desc: '提高用户对您的品牌或产品的认知度',
    icon: (
      <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/>
      </svg>
    ),
  },
]

const DEVICES = ['All Devices', 'Desktop', 'Mobile', 'Tablet']

interface FormData {
  goal: string
  campaignName: string
  budgetType: 'daily' | 'total'
  budget: string
  startDate: string
  endDate: string
  keywords: string
  locations: string
  language: string
  devices: string[]
  finalUrl: string
  headlines: string[]
  descriptions: string[]
}

function StepIndicator({ current, steps }: { current: number; steps: string[] }) {
  return (
    <div className="flex items-center gap-0">
      {steps.map((step, i) => (
        <div key={step} className="flex items-center">
          <div className="flex items-center gap-2">
            <div className={`w-7 h-7 rounded-full flex items-center justify-center text-xs font-bold transition-colors ${
              i < current
                ? 'bg-primary-container text-on-primary-container'
                : i === current
                  ? 'bg-primary-container text-on-primary-container ring-2 ring-primary-container/30 ring-offset-2'
                  : 'bg-surface-container text-on-surface-variant'
            }`}>
              {i < current ? (
                <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round">
                  <polyline points="20 6 9 17 4 12"/>
                </svg>
              ) : (i + 1)}
            </div>
            <span className={`text-sm font-medium ${i <= current ? 'text-text-primary-dark' : 'text-on-surface-variant'}`}>
              {step}
            </span>
          </div>
          {i < steps.length - 1 && (
            <div className={`mx-3 h-0.5 w-12 transition-colors ${i < current ? 'bg-primary-container' : 'bg-border-subtle'}`} />
          )}
        </div>
      ))}
    </div>
  )
}

function Step1({ data, onChange }: { data: FormData; onChange: (d: Partial<FormData>) => void }) {
  return (
    <div className="space-y-6">
      <div>
        <h3 className="text-base font-semibold text-text-primary-dark mb-1">活动目标</h3>
        <p className="text-sm text-on-surface-variant mb-4">选择您希望通过此次活动实现的目标</p>
        <div className="grid grid-cols-2 gap-3">
          {GOALS.map(g => (
            <button
              key={g.id}
              onClick={() => onChange({ goal: g.id })}
              className={`flex items-start gap-3 p-4 rounded-xl border-2 text-left transition-all ${
                data.goal === g.id
                  ? 'border-primary-container bg-primary/5'
                  : 'border-border-subtle bg-surface-container-lowest hover:border-outline'
              }`}
            >
              <span className={data.goal === g.id ? 'text-primary-container' : 'text-on-surface-variant'}>
                {g.icon}
              </span>
              <div>
                <p className={`font-medium text-sm ${data.goal === g.id ? 'text-primary-container' : 'text-text-primary-dark'}`}>
                  {g.label}
                </p>
                <p className="text-xs text-on-surface-variant mt-0.5">{g.desc}</p>
              </div>
            </button>
          ))}
        </div>
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">活动名称 <span className="text-error">*</span></label>
        <input
          type="text"
          value={data.campaignName}
          onChange={e => onChange({ campaignName: e.target.value })}
          placeholder="例：Q3 品牌关键词搜索活动"
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">预算设置</label>
        <div className="flex gap-2 mb-3">
          {(['daily', 'total'] as const).map(t => (
            <button
              key={t}
              onClick={() => onChange({ budgetType: t })}
              className={`px-4 py-1.5 rounded-full text-sm font-medium transition-colors ${
                data.budgetType === t
                  ? 'bg-primary-container text-on-primary-container'
                  : 'bg-surface-container text-on-surface-variant hover:bg-surface-container-high'
              }`}
            >
              {t === 'daily' ? '每日预算' : '总预算'}
            </button>
          ))}
        </div>
        <div className="relative">
          <span className="absolute left-3 top-1/2 -translate-y-1/2 text-on-surface-variant text-sm">$</span>
          <input
            type="number"
            value={data.budget}
            onChange={e => onChange({ budget: e.target.value })}
            placeholder="0.00"
            className="w-full pl-7 pr-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
          />
        </div>
      </div>

      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">开始日期</label>
          <input
            type="date"
            value={data.startDate}
            onChange={e => onChange({ startDate: e.target.value })}
            className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">结束日期 <span className="text-on-surface-variant text-xs font-normal">（可选）</span></label>
          <input
            type="date"
            value={data.endDate}
            onChange={e => onChange({ endDate: e.target.value })}
            className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
          />
        </div>
      </div>
    </div>
  )
}

function Step2({ data, onChange }: { data: FormData; onChange: (d: Partial<FormData>) => void }) {
  const toggleDevice = (d: string) => {
    const next = data.devices.includes(d)
      ? data.devices.filter(x => x !== d)
      : [...data.devices, d]
    onChange({ devices: next })
  }

  return (
    <div className="space-y-6">
      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">
          关键词
          <span className="text-on-surface-variant text-xs font-normal ml-1.5">每行输入一个关键词</span>
        </label>
        <textarea
          rows={6}
          value={data.keywords}
          onChange={e => onChange({ keywords: e.target.value })}
          placeholder={"广告管理软件\n自动化广告投放\nbest ad manager tool"}
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm font-mono text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors resize-none"
        />
        <p className="text-xs text-on-surface-variant mt-1">已输入 {data.keywords.split('\n').filter(Boolean).length} 个关键词</p>
      </div>

      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">投放地区</label>
          <input
            type="text"
            value={data.locations}
            onChange={e => onChange({ locations: e.target.value })}
            placeholder="例：中国, 美国, 全球"
            className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
          />
        </div>
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">语言</label>
          <select
            value={data.language}
            onChange={e => onChange({ language: e.target.value })}
            className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
          >
            <option value="zh">中文</option>
            <option value="en">English</option>
            <option value="all">所有语言</option>
          </select>
        </div>
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-2">投放设备</label>
        <div className="flex gap-2 flex-wrap">
          {DEVICES.map(d => (
            <button
              key={d}
              onClick={() => toggleDevice(d)}
              className={`px-3 py-1.5 rounded-lg border text-sm font-medium transition-colors ${
                data.devices.includes(d)
                  ? 'border-primary-container bg-primary/5 text-primary-container'
                  : 'border-border-subtle text-on-surface-variant hover:border-outline hover:text-on-surface'
              }`}
            >
              {d}
            </button>
          ))}
        </div>
      </div>
    </div>
  )
}

function Step3({ data, onChange }: { data: FormData; onChange: (d: Partial<FormData>) => void }) {
  const updateHeadline = (i: number, val: string) => {
    const next = [...data.headlines]
    next[i] = val
    onChange({ headlines: next })
  }
  const updateDesc = (i: number, val: string) => {
    const next = [...data.descriptions]
    next[i] = val
    onChange({ descriptions: next })
  }

  const previewTitle = data.headlines.filter(Boolean).slice(0, 3).join(' | ') || '广告标题 1 | 广告标题 2 | 广告标题 3'
  const previewDesc = data.descriptions.filter(Boolean).join(' ') || '这里将显示您的广告描述内容。吸引用户点击您的广告。'
  const previewUrl = data.finalUrl ? new URL(data.finalUrl.startsWith('http') ? data.finalUrl : 'https://' + data.finalUrl).hostname : 'example.com'

  return (
    <div className="space-y-6">
      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">最终 URL <span className="text-error">*</span></label>
        <input
          type="url"
          value={data.finalUrl}
          onChange={e => onChange({ finalUrl: e.target.value })}
          placeholder="https://www.example.com/landing-page"
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-2">
          广告标题
          <span className="text-on-surface-variant text-xs font-normal ml-1.5">最多 30 个字符 / 条</span>
        </label>
        <div className="space-y-2">
          {data.headlines.map((h, i) => (
            <div key={i} className="relative">
              <input
                type="text"
                value={h}
                onChange={e => updateHeadline(i, e.target.value)}
                maxLength={30}
                placeholder={`标题 ${i + 1}`}
                className="w-full px-3 py-2.5 pr-14 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
              />
              <span className="absolute right-3 top-1/2 -translate-y-1/2 text-xs text-on-surface-variant tabular-nums">
                {h.length}/30
              </span>
            </div>
          ))}
        </div>
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-2">
          广告描述
          <span className="text-on-surface-variant text-xs font-normal ml-1.5">最多 90 个字符 / 条</span>
        </label>
        <div className="space-y-2">
          {data.descriptions.map((d, i) => (
            <div key={i} className="relative">
              <input
                type="text"
                value={d}
                onChange={e => updateDesc(i, e.target.value)}
                maxLength={90}
                placeholder={`描述 ${i + 1}`}
                className="w-full px-3 py-2.5 pr-14 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:ring-2 focus:ring-primary-container/30 focus:border-primary-container transition-colors"
              />
              <span className="absolute right-3 top-1/2 -translate-y-1/2 text-xs text-on-surface-variant tabular-nums">
                {d.length}/90
              </span>
            </div>
          ))}
        </div>
      </div>

      {/* Preview */}
      <div>
        <p className="text-sm font-medium text-text-primary-dark mb-2">广告预览</p>
        <div className="rounded-xl border border-border-subtle bg-surface-container-lowest p-4">
          <p className="text-xs text-on-surface-variant mb-1">赞助 · {previewUrl}</p>
          <p className="text-base font-medium text-blue-600 leading-snug mb-1">{previewTitle}</p>
          <p className="text-sm text-on-surface-variant leading-relaxed">{previewDesc}</p>
        </div>
      </div>
    </div>
  )
}

export default function GoogleAdsCreatePage() {
  const navigate = useNavigate()
  const [step, setStep] = useState(0)
  const [form, setForm] = useState<FormData>({
    goal: '',
    campaignName: '',
    budgetType: 'daily',
    budget: '',
    startDate: '',
    endDate: '',
    keywords: '',
    locations: '',
    language: 'zh',
    devices: ['All Devices'],
    finalUrl: '',
    headlines: ['', '', ''],
    descriptions: ['', ''],
  })

  const update = (partial: Partial<FormData>) => setForm(prev => ({ ...prev, ...partial }))

  const handleSubmit = () => {
    alert('广告活动已提交发布！（此为演示）')
    navigate('/google-ads')
  }

  return (
    <div className="flex-1 overflow-auto">
      <div className="max-w-2xl mx-auto px-6 py-8">
        {/* Back */}
        <button
          onClick={() => navigate('/google-ads')}
          className="flex items-center gap-1.5 text-sm text-on-surface-variant hover:text-on-surface mb-6 transition-colors"
        >
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <polyline points="15 18 9 12 15 6"/>
          </svg>
          返回 Google Ads
        </button>

        {/* Title */}
        <div className="flex items-center gap-3 mb-8">
          <div className="w-10 h-10 rounded-xl bg-blue-50 flex items-center justify-center">
            <svg width="20" height="20" viewBox="0 0 24 24" xmlns="http://www.w3.org/2000/svg">
              <path d="M22.56 12.25c0-.78-.07-1.53-.2-2.25H12v4.26h5.92c-.26 1.37-1.04 2.53-2.21 3.31v2.77h3.57c2.08-1.92 3.28-4.74 3.28-8.09z" fill="#4285F4"/>
              <path d="M12 23c2.97 0 5.46-.98 7.28-2.66l-3.57-2.77c-.98.66-2.23 1.06-3.71 1.06-2.86 0-5.29-1.93-6.16-4.53H2.18v2.84C3.99 20.53 7.7 23 12 23z" fill="#34A853"/>
              <path d="M5.84 14.09c-.22-.66-.35-1.36-.35-2.09s.13-1.43.35-2.09V7.07H2.18C1.43 8.55 1 10.22 1 12s.43 3.45 1.18 4.93l2.85-2.22.81-.62z" fill="#FBBC05"/>
              <path d="M12 5.38c1.62 0 3.06.56 4.21 1.64l3.15-3.15C17.45 2.09 14.97 1 12 1 7.7 1 3.99 3.47 2.18 7.07l3.66 2.84c.87-2.6 3.3-4.53 6.16-4.53z" fill="#EA4335"/>
            </svg>
          </div>
          <div>
            <h1 className="text-2xl font-semibold text-text-primary-dark">新建 Google Ads 活动</h1>
            <p className="text-sm text-on-surface-variant mt-0.5">通过搜索、展示或视频广告触达更多受众</p>
          </div>
        </div>

        {/* Step Indicator */}
        <div className="mb-8">
          <StepIndicator current={step} steps={STEPS} />
        </div>

        {/* Form Card */}
        <div className="bg-surface-container-lowest rounded-2xl border border-border-subtle p-6 mb-6">
          <h2 className="text-base font-semibold text-text-primary-dark mb-5 pb-4 border-b border-border-subtle">
            步骤 {step + 1}：{STEPS[step]}
          </h2>
          {step === 0 && <Step1 data={form} onChange={update} />}
          {step === 1 && <Step2 data={form} onChange={update} />}
          {step === 2 && <Step3 data={form} onChange={update} />}
        </div>

        {/* Navigation */}
        <div className="flex items-center justify-between">
          <button
            onClick={() => step > 0 ? setStep(s => s - 1) : navigate('/google-ads')}
            className="px-5 py-2.5 rounded-lg border border-border-subtle text-sm font-medium text-on-surface-variant hover:bg-surface-container transition-colors"
          >
            {step === 0 ? '取消' : '上一步'}
          </button>
          <div className="flex items-center gap-2">
            {STEPS.map((_, i) => (
              <div key={i} className={`w-2 h-2 rounded-full transition-colors ${i === step ? 'bg-primary-container' : 'bg-border-subtle'}`} />
            ))}
          </div>
          {step < STEPS.length - 1 ? (
            <button
              onClick={() => setStep(s => s + 1)}
              className="px-5 py-2.5 rounded-lg bg-primary-container text-on-primary-container text-sm font-medium hover:opacity-90 transition-opacity flex items-center gap-2"
            >
              下一步
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                <polyline points="9 18 15 12 9 6"/>
              </svg>
            </button>
          ) : (
            <button
              onClick={handleSubmit}
              className="px-5 py-2.5 rounded-lg bg-primary-container text-on-primary-container text-sm font-medium hover:opacity-90 transition-opacity flex items-center gap-2"
            >
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                <polyline points="20 6 9 17 4 12"/>
              </svg>
              发布活动
            </button>
          )}
        </div>
      </div>
    </div>
  )
}
