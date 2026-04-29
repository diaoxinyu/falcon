import { useState } from 'react'
import { useNavigate } from 'react-router-dom'

const STEPS = ['活动目标', '受众定向', '广告素材']

const META_BLUE = '#1877F2'

const OBJECTIVES = [
  {
    id: 'awareness',
    label: '品牌认知',
    desc: '让更多人了解您的品牌、产品或服务',
    icon: (
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"/><circle cx="12" cy="12" r="3"/>
      </svg>
    ),
  },
  {
    id: 'traffic',
    label: '流量',
    desc: '将人们引导到您的网站、应用或活动',
    icon: (
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/>
        <polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/>
      </svg>
    ),
  },
  {
    id: 'engagement',
    label: '互动',
    desc: '获得更多帖子互动、页面关注或活动回复',
    icon: (
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/>
      </svg>
    ),
  },
  {
    id: 'leads',
    label: '潜在客户',
    desc: '通过即时表单收集潜在客户信息',
    icon: (
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/>
        <path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>
      </svg>
    ),
  },
  {
    id: 'app_promotion',
    label: '应用推广',
    desc: '增加应用安装量和活跃用户',
    icon: (
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <rect x="5" y="2" width="14" height="20" rx="2" ry="2"/><line x1="12" y1="18" x2="12.01" y2="18"/>
      </svg>
    ),
  },
  {
    id: 'conversions',
    label: '转化',
    desc: '促使用户在网站或应用上完成特定行动',
    icon: (
      <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round">
        <polyline points="20 12 20 22 4 22 4 12"/><rect x="2" y="7" width="20" height="5"/>
        <line x1="12" y1="22" x2="12" y2="7"/><path d="M12 7H7.5a2.5 2.5 0 0 1 0-5C11 2 12 7 12 7z"/>
        <path d="M12 7h4.5a2.5 2.5 0 0 0 0-5C13 2 12 7 12 7z"/>
      </svg>
    ),
  },
]

const AD_FORMATS = [
  {
    id: 'single',
    label: '单图',
    desc: '一张图片或视频',
    icon: (
      <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round">
        <rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/>
        <polyline points="21 15 16 10 5 21"/>
      </svg>
    ),
  },
  {
    id: 'carousel',
    label: '轮播',
    desc: '多张可滑动的图片或视频',
    icon: (
      <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round">
        <rect x="2" y="6" width="14" height="14" rx="2"/><rect x="8" y="2" width="14" height="14" rx="2"/>
      </svg>
    ),
  },
  {
    id: 'video',
    label: '视频',
    desc: '单个视频广告',
    icon: (
      <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round">
        <polygon points="23 7 16 12 23 17 23 7"/><rect x="1" y="5" width="15" height="14" rx="2" ry="2"/>
      </svg>
    ),
  },
]

const CTA_OPTIONS = ['了解详情', '立即购买', '注册', '获取报价', '联系我们', '下载', '预约']

const PLACEMENTS = ['Facebook 动态', 'Instagram 动态', 'Facebook Stories', 'Instagram Stories', 'Reels', 'Audience Network']

interface FormData {
  objective: string
  campaignName: string
  budgetType: 'daily' | 'lifetime'
  budget: string
  ageMin: string
  ageMax: string
  gender: 'all' | 'male' | 'female'
  locations: string
  interests: string
  placements: string[]
  adFormat: string
  primaryText: string
  headline: string
  cta: string
}

function StepIndicator({ current, steps }: { current: number; steps: string[] }) {
  return (
    <div className="flex items-center gap-0">
      {steps.map((step, i) => (
        <div key={step} className="flex items-center">
          <div className="flex items-center gap-2">
            <div
              className="w-7 h-7 rounded-full flex items-center justify-center text-xs font-bold transition-all"
              style={i <= current
                ? { backgroundColor: META_BLUE, color: '#fff', boxShadow: i === current ? `0 0 0 3px ${META_BLUE}30` : 'none' }
                : { backgroundColor: '#ecedf7', color: '#414754' }
              }
            >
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
            <div className="mx-3 h-0.5 w-12 transition-colors" style={{ backgroundColor: i < current ? META_BLUE : '#DADCE0' }} />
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
        <h3 className="text-base font-semibold text-text-primary-dark mb-1">选择活动目标</h3>
        <p className="text-sm text-on-surface-variant mb-4">根据您的业务目标选择合适的广告目标类型</p>
        <div className="grid grid-cols-3 gap-3">
          {OBJECTIVES.map(o => (
            <button
              key={o.id}
              onClick={() => onChange({ objective: o.id })}
              className={`flex flex-col items-start gap-2 p-3.5 rounded-xl border-2 text-left transition-all`}
              style={data.objective === o.id
                ? { borderColor: META_BLUE, backgroundColor: `${META_BLUE}08` }
                : { borderColor: '#DADCE0', backgroundColor: '#fff' }
              }
            >
              <span style={{ color: data.objective === o.id ? META_BLUE : '#414754' }}>{o.icon}</span>
              <div>
                <p className="font-medium text-sm text-text-primary-dark">{o.label}</p>
                <p className="text-xs text-on-surface-variant mt-0.5 leading-relaxed">{o.desc}</p>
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
          placeholder="例：2024 品牌认知 – 夏季活动"
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">预算</label>
        <div className="flex gap-2 mb-3">
          {(['daily', 'lifetime'] as const).map(t => (
            <button
              key={t}
              onClick={() => onChange({ budgetType: t })}
              className="px-4 py-1.5 rounded-full text-sm font-medium transition-all border"
              style={data.budgetType === t
                ? { backgroundColor: META_BLUE, color: '#fff', borderColor: META_BLUE }
                : { backgroundColor: '#ecedf7', color: '#414754', borderColor: '#DADCE0' }
              }
            >
              {t === 'daily' ? '每日预算' : '活动总预算'}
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
            className="w-full pl-7 pr-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
          />
        </div>
        <p className="text-xs text-on-surface-variant mt-1.5">
          {data.budgetType === 'daily' ? '每天大约花费此金额，实际支出可能略有浮动' : '整个活动期间的总花费上限'}
        </p>
      </div>
    </div>
  )
}

function Step2({ data, onChange }: { data: FormData; onChange: (d: Partial<FormData>) => void }) {
  const togglePlacement = (p: string) => {
    const next = data.placements.includes(p)
      ? data.placements.filter(x => x !== p)
      : [...data.placements, p]
    onChange({ placements: next })
  }

  return (
    <div className="space-y-6">
      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">年龄范围</label>
          <div className="flex items-center gap-2">
            <input
              type="number"
              value={data.ageMin}
              onChange={e => onChange({ ageMin: e.target.value })}
              placeholder="18"
              min={18}
              max={65}
              className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
            />
            <span className="text-on-surface-variant text-sm">–</span>
            <input
              type="number"
              value={data.ageMax}
              onChange={e => onChange({ ageMax: e.target.value })}
              placeholder="65+"
              min={18}
              max={65}
              className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
            />
          </div>
        </div>
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">性别</label>
          <div className="flex gap-2">
            {([['all', '全部'], ['male', '男性'], ['female', '女性']] as const).map(([val, label]) => (
              <button
                key={val}
                onClick={() => onChange({ gender: val })}
                className="flex-1 py-2 rounded-lg border text-sm font-medium transition-all"
                style={data.gender === val
                  ? { backgroundColor: META_BLUE, color: '#fff', borderColor: META_BLUE }
                  : { borderColor: '#DADCE0', color: '#414754' }
                }
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">目标地区</label>
        <input
          type="text"
          value={data.locations}
          onChange={e => onChange({ locations: e.target.value })}
          placeholder="例：中国, 新加坡, 台湾"
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">
          兴趣标签
          <span className="text-on-surface-variant text-xs font-normal ml-1.5">逗号分隔</span>
        </label>
        <input
          type="text"
          value={data.interests}
          onChange={e => onChange({ interests: e.target.value })}
          placeholder="例：数字营销, SaaS, 企业软件, 创业"
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
        />
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-2">投放版位</label>
        <div className="grid grid-cols-3 gap-2">
          {PLACEMENTS.map(p => (
            <button
              key={p}
              onClick={() => togglePlacement(p)}
              className="px-3 py-2 rounded-lg border text-sm font-medium transition-all text-left"
              style={data.placements.includes(p)
                ? { borderColor: META_BLUE, backgroundColor: `${META_BLUE}08`, color: META_BLUE }
                : { borderColor: '#DADCE0', color: '#414754' }
              }
            >
              {p}
            </button>
          ))}
        </div>
        <p className="text-xs text-on-surface-variant mt-1.5">已选 {data.placements.length} 个版位</p>
      </div>
    </div>
  )
}

function Step3({ data, onChange }: { data: FormData; onChange: (d: Partial<FormData>) => void }) {
  return (
    <div className="space-y-6">
      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-2">广告格式</label>
        <div className="grid grid-cols-3 gap-3">
          {AD_FORMATS.map(f => (
            <button
              key={f.id}
              onClick={() => onChange({ adFormat: f.id })}
              className="flex flex-col items-center gap-2 p-4 rounded-xl border-2 transition-all"
              style={data.adFormat === f.id
                ? { borderColor: META_BLUE, backgroundColor: `${META_BLUE}08` }
                : { borderColor: '#DADCE0' }
              }
            >
              <span style={{ color: data.adFormat === f.id ? META_BLUE : '#414754' }}>{f.icon}</span>
              <div className="text-center">
                <p className="font-medium text-sm text-text-primary-dark">{f.label}</p>
                <p className="text-xs text-on-surface-variant">{f.desc}</p>
              </div>
            </button>
          ))}
        </div>
      </div>

      <div>
        <label className="block text-sm font-medium text-text-primary-dark mb-1.5">
          主要文案 <span className="text-error">*</span>
          <span className="text-on-surface-variant text-xs font-normal ml-1.5">最多 125 个字符</span>
        </label>
        <textarea
          rows={3}
          value={data.primaryText}
          onChange={e => onChange({ primaryText: e.target.value })}
          maxLength={125}
          placeholder="向用户展示您的品牌故事或产品价值主张…"
          className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors resize-none"
        />
        <p className="text-xs text-on-surface-variant mt-1 text-right">{data.primaryText.length}/125</p>
      </div>

      <div className="grid grid-cols-2 gap-4">
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">
            广告标题
            <span className="text-on-surface-variant text-xs font-normal ml-1.5">最多 40 字符</span>
          </label>
          <div className="relative">
            <input
              type="text"
              value={data.headline}
              onChange={e => onChange({ headline: e.target.value })}
              maxLength={40}
              placeholder="简短有力的标题"
              className="w-full px-3 py-2.5 pr-14 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
            />
            <span className="absolute right-3 top-1/2 -translate-y-1/2 text-xs text-on-surface-variant tabular-nums">
              {data.headline.length}/40
            </span>
          </div>
        </div>
        <div>
          <label className="block text-sm font-medium text-text-primary-dark mb-1.5">行动号召 (CTA)</label>
          <select
            value={data.cta}
            onChange={e => onChange({ cta: e.target.value })}
            className="w-full px-3 py-2.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm focus:outline-none focus:border-[#1877F2] focus:ring-2 focus:ring-[#1877F2]/20 transition-colors"
          >
            <option value="">选择 CTA 按钮</option>
            {CTA_OPTIONS.map(c => <option key={c} value={c}>{c}</option>)}
          </select>
        </div>
      </div>

      {/* Preview */}
      <div>
        <p className="text-sm font-medium text-text-primary-dark mb-2">广告预览</p>
        <div className="rounded-xl border border-border-subtle bg-surface-container-lowest overflow-hidden max-w-xs">
          <div className="flex items-center gap-2 px-3 py-2.5 border-b border-border-subtle">
            <div className="w-8 h-8 rounded-full flex items-center justify-center text-white text-xs font-bold" style={{ backgroundColor: META_BLUE }}>F</div>
            <div>
              <p className="text-xs font-semibold text-text-primary-dark">Falcon Ad Manager</p>
              <p className="text-xs text-on-surface-variant">赞助 ·</p>
            </div>
          </div>
          <div className="px-3 py-2">
            <p className="text-xs text-text-primary-dark mb-2">{data.primaryText || '这里将显示您的主要文案内容，介绍品牌或产品的核心价值。'}</p>
          </div>
          <div className="bg-surface-container h-24 flex items-center justify-center text-on-surface-variant text-xs">
            {data.adFormat === 'carousel' ? '[ 轮播图片 ]' : data.adFormat === 'video' ? '[ 视频预览 ]' : '[ 图片预览 ]'}
          </div>
          <div className="px-3 py-2.5 border-t border-border-subtle flex items-center justify-between">
            <div>
              <p className="text-xs font-semibold text-text-primary-dark">{data.headline || '广告标题'}</p>
            </div>
            {data.cta && (
              <button className="text-xs font-semibold px-3 py-1.5 rounded text-white" style={{ backgroundColor: META_BLUE }}>
                {data.cta}
              </button>
            )}
          </div>
        </div>
      </div>
    </div>
  )
}

export default function MetaAdsCreatePage() {
  const navigate = useNavigate()
  const [step, setStep] = useState(0)
  const [form, setForm] = useState<FormData>({
    objective: '',
    campaignName: '',
    budgetType: 'daily',
    budget: '',
    ageMin: '18',
    ageMax: '65',
    gender: 'all',
    locations: '',
    interests: '',
    placements: ['Facebook 动态', 'Instagram 动态'],
    adFormat: 'single',
    primaryText: '',
    headline: '',
    cta: '',
  })

  const update = (partial: Partial<FormData>) => setForm(prev => ({ ...prev, ...partial }))

  const handleSubmit = () => {
    alert('Meta Ads 活动已提交发布！（此为演示）')
    navigate('/meta-ads')
  }

  return (
    <div className="flex-1 overflow-auto">
      <div className="max-w-2xl mx-auto px-6 py-8">
        {/* Back */}
        <button
          onClick={() => navigate('/meta-ads')}
          className="flex items-center gap-1.5 text-sm text-on-surface-variant hover:text-on-surface mb-6 transition-colors"
        >
          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
            <polyline points="15 18 9 12 15 6"/>
          </svg>
          返回 Meta Ads
        </button>

        {/* Title */}
        <div className="flex items-center gap-3 mb-8">
          <div className="w-10 h-10 rounded-xl flex items-center justify-center" style={{ backgroundColor: `${META_BLUE}15` }}>
            <svg width="22" height="22" viewBox="0 0 24 24" fill="none" xmlns="http://www.w3.org/2000/svg">
              <path d="M24 12.073c0-6.627-5.373-12-12-12s-12 5.373-12 12c0 5.99 4.388 10.954 10.125 11.854v-8.385H7.078v-3.47h3.047V9.43c0-3.007 1.792-4.669 4.533-4.669 1.312 0 2.686.235 2.686.235v2.953H15.83c-1.491 0-1.956.925-1.956 1.874v2.25h3.328l-.532 3.47h-2.796v8.385C19.612 23.027 24 18.062 24 12.073z" fill={META_BLUE}/>
            </svg>
          </div>
          <div>
            <h1 className="text-2xl font-semibold text-text-primary-dark">新建 Meta Ads 活动</h1>
            <p className="text-sm text-on-surface-variant mt-0.5">在 Facebook、Instagram 及更多平台上投放广告</p>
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
            onClick={() => step > 0 ? setStep(s => s - 1) : navigate('/meta-ads')}
            className="px-5 py-2.5 rounded-lg border border-border-subtle text-sm font-medium text-on-surface-variant hover:bg-surface-container transition-colors"
          >
            {step === 0 ? '取消' : '上一步'}
          </button>
          <div className="flex items-center gap-2">
            {STEPS.map((_, i) => (
              <div
                key={i}
                className="w-2 h-2 rounded-full transition-all"
                style={{ backgroundColor: i === step ? META_BLUE : '#DADCE0' }}
              />
            ))}
          </div>
          {step < STEPS.length - 1 ? (
            <button
              onClick={() => setStep(s => s + 1)}
              className="px-5 py-2.5 rounded-lg text-sm font-medium hover:opacity-90 transition-opacity flex items-center gap-2 text-white"
              style={{ backgroundColor: META_BLUE }}
            >
              下一步
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                <polyline points="9 18 15 12 9 6"/>
              </svg>
            </button>
          ) : (
            <button
              onClick={handleSubmit}
              className="px-5 py-2.5 rounded-lg text-sm font-medium hover:opacity-90 transition-opacity flex items-center gap-2 text-white"
              style={{ backgroundColor: META_BLUE }}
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
