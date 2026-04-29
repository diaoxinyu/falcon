import { useState, useRef, useCallback } from 'react'
import { Link } from 'react-router-dom'
import { INITIAL_TAGS, flattenTagTree, TagNode } from './TagManagerPage'

// ── Types ─────────────────────────────────────────────────────────────────────

interface ResourceTag {
  id: number
  name: string
  color?: string
}

interface Resource {
  id: number
  resourceType: 'Image' | 'Video' | 'Text'
  title: string
  description?: string
  imageUrl?: string
  imageThumbnailUrl?: string
  imageWidth?: number
  imageHeight?: number
  imageSize?: number
  imageFormat?: string
  textContent?: string
  videoUrl?: string
  videoThumbnailUrl?: string
  videoDuration?: number
  videoFormat?: string
  videoWidth?: number
  videoHeight?: number
  createdAt: string
  tags: ResourceTag[]
}

type ResourceType = 'All' | 'Image' | 'Video' | 'Text'

// ── Mock Data ─────────────────────────────────────────────────────────────────

let nextResourceId = 9

const INITIAL_RESOURCES: Resource[] = [
  {
    id: 1, resourceType: 'Image', title: '夏季促销横幅', description: '用于 Google 展示广告',
    imageUrl: 'https://picsum.photos/seed/banner1/1200/675',
    imageThumbnailUrl: 'https://picsum.photos/seed/banner1/400/225',
    imageWidth: 1200, imageHeight: 675, imageSize: 256000, imageFormat: 'jpg',
    createdAt: '2026-04-20',
    tags: [{ id: 5, name: '展示广告', color: '#FBBC05' }, { id: 9, name: '横幅 16:9', color: '#f97316' }, { id: 13, name: '夏季促销', color: '#f43f5e' }],
  },
  {
    id: 2, resourceType: 'Image', title: '产品方形主图', description: '适用于 Meta Feed',
    imageUrl: 'https://picsum.photos/seed/product1/1080/1080',
    imageThumbnailUrl: 'https://picsum.photos/seed/product1/360/360',
    imageWidth: 1080, imageHeight: 1080, imageSize: 198000, imageFormat: 'png',
    createdAt: '2026-04-21',
    tags: [{ id: 6, name: 'Feed 广告', color: '#42b72a' }, { id: 10, name: '方形 1:1', color: '#84cc16' }],
  },
  {
    id: 3, resourceType: 'Image', title: '新品发布故事图', description: '竖版故事广告素材',
    imageUrl: 'https://picsum.photos/seed/story1/1080/1920',
    imageThumbnailUrl: 'https://picsum.photos/seed/story1/225/400',
    imageWidth: 1080, imageHeight: 1920, imageSize: 312000, imageFormat: 'jpg',
    createdAt: '2026-04-22',
    tags: [{ id: 7, name: '故事广告', color: '#e91e8c' }, { id: 11, name: '竖版 9:16', color: '#06b6d4' }, { id: 14, name: '新品发布', color: '#8b5cf6' }],
  },
  {
    id: 4, resourceType: 'Image', title: '品牌 Logo 白底',
    imageUrl: 'https://picsum.photos/seed/logo1/800/800',
    imageThumbnailUrl: 'https://picsum.photos/seed/logo1/280/280',
    imageWidth: 800, imageHeight: 800, imageSize: 88000, imageFormat: 'png',
    createdAt: '2026-04-23',
    tags: [{ id: 10, name: '方形 1:1', color: '#84cc16' }],
  },
  {
    id: 5, resourceType: 'Video', title: '30秒产品展示视频',
    videoThumbnailUrl: 'https://picsum.photos/seed/video1/640/360',
    videoDuration: 30, videoFormat: 'mp4', videoWidth: 1920, videoHeight: 1080,
    createdAt: '2026-04-24',
    tags: [{ id: 6, name: 'Feed 广告', color: '#42b72a' }, { id: 9, name: '横幅 16:9', color: '#f97316' }],
  },
  {
    id: 6, resourceType: 'Video', title: '故事视频 - 夏季限定',
    videoThumbnailUrl: 'https://picsum.photos/seed/video2/540/960',
    videoDuration: 15, videoFormat: 'mp4', videoWidth: 1080, videoHeight: 1920,
    createdAt: '2026-04-25',
    tags: [{ id: 7, name: '故事广告', color: '#e91e8c' }, { id: 13, name: '夏季促销', color: '#f43f5e' }],
  },
  {
    id: 7, resourceType: 'Text', title: '搜索广告文案 - 主标题',
    textContent: '限时特惠！全场8折起，品质之选尽在此处。立即探索，发现专属优惠，满足您的每一个需求。',
    createdAt: '2026-04-26',
    tags: [{ id: 4, name: '搜索广告', color: '#34A853' }, { id: 13, name: '夏季促销', color: '#f43f5e' }],
  },
  {
    id: 8, resourceType: 'Text', title: 'Meta 广告描述文案',
    textContent: '发现本季最受欢迎的新品。精选系列，专为追求品质的您而设计。',
    createdAt: '2026-04-27',
    tags: [{ id: 6, name: 'Feed 广告', color: '#42b72a' }, { id: 14, name: '新品发布', color: '#8b5cf6' }],
  },
]

// ── Helpers ───────────────────────────────────────────────────────────────────

function formatFileSize(bytes?: number): string {
  if (!bytes) return ''
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(0)} KB`
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`
}

function formatDuration(s?: number): string {
  if (!s) return ''
  const m = Math.floor(s / 60)
  const sec = s % 60
  return `${m}:${sec.toString().padStart(2, '0')}`
}

// ── Icons ─────────────────────────────────────────────────────────────────────

function AssetsLibIcon() {
  return (
    <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round" className="text-primary-container">
      <rect x="3" y="3" width="18" height="18" rx="2"/>
      <circle cx="8.5" cy="8.5" r="1.5"/>
      <polyline points="21 15 16 10 5 21"/>
    </svg>
  )
}

// ── Tag Tree Node ─────────────────────────────────────────────────────────────

function TagTreeNode({
  node, selectedId, onSelect,
}: {
  node: TagNode; selectedId: number | null; onSelect: (id: number | null) => void
}) {
  const [open, setOpen] = useState(true)
  const hasChildren = !!node.children?.length
  const isSelected = selectedId === node.id

  return (
    <div>
      <div
        className={`flex items-center gap-1.5 px-2 py-1.5 rounded-lg cursor-pointer select-none transition-colors ${
          isSelected ? 'bg-primary-container/10 text-primary-container font-medium' : 'text-on-surface-variant hover:bg-surface-container hover:text-on-surface'
        }`}
        style={{ marginLeft: `${node.level * 12}px` }}
        onClick={() => onSelect(isSelected ? null : node.id)}
      >
        <button
          className={`shrink-0 w-4 h-4 flex items-center justify-center rounded hover:bg-surface-container-highest transition-colors ${!hasChildren && 'invisible'}`}
          onClick={e => { e.stopPropagation(); if (hasChildren) setOpen(v => !v) }}
        >
          <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round"
            className={`transition-transform duration-200 ${open ? 'rotate-90' : ''}`}>
            <polyline points="9 18 15 12 9 6"/>
          </svg>
        </button>
        
        {node.color ? (
          <span className="w-2 h-2 rounded-full shrink-0 shadow-sm" style={{ backgroundColor: node.color }} />
        ) : (
          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" className="shrink-0 opacity-60">
            <path d="M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z"/>
            <line x1="7" y1="7" x2="7.01" y2="7"/>
          </svg>
        )}
        
        <span className="truncate flex-1">{node.name}</span>
      </div>
      
      {hasChildren && open && (
        <div className="mt-0.5 flex flex-col gap-0.5">
          {node.children!.map(child => (
            <TagTreeNode key={child.id} node={child} selectedId={selectedId} onSelect={onSelect} />
          ))}
        </div>
      )}
    </div>
  )
}

// ── Asset Card ────────────────────────────────────────────────────────────────

const TYPE_BADGE: Record<string, string> = {
  Image: 'bg-blue-50 text-blue-600',
  Video: 'bg-red-50 text-red-600',
  Text: 'bg-outline-variant/30 text-on-surface-variant',
}

const TYPE_LABEL: Record<string, string> = {
  Image: '图片', Video: '视频', Text: '文本',
}

function AssetCard({
  resource, onDelete, onTagClick,
}: {
  resource: Resource; onDelete: (id: number) => void; onTagClick: (id: number) => void
}) {
  const [hovered, setHovered] = useState(false)

  return (
    <div
      className="flex flex-col rounded-xl border border-border-subtle bg-surface-container-lowest overflow-hidden hover:shadow-md transition-shadow"
      onMouseEnter={() => setHovered(true)}
      onMouseLeave={() => setHovered(false)}
    >
      {/* Thumbnail */}
      <div className="relative aspect-[4/3] bg-surface-container-low flex items-center justify-center overflow-hidden">
        {resource.resourceType === 'Image' && resource.imageUrl ? (
          <img src={resource.imageThumbnailUrl || resource.imageUrl} alt={resource.title} className="w-full h-full object-cover" />
        ) : resource.resourceType === 'Video' && resource.videoThumbnailUrl ? (
          <div className="relative w-full h-full">
            <img src={resource.videoThumbnailUrl} alt={resource.title} className="w-full h-full object-cover" />
            <div className="absolute inset-0 flex items-center justify-center">
              <div className="w-9 h-9 rounded-full bg-black/50 flex items-center justify-center backdrop-blur-sm">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="white"><polygon points="5 3 19 12 5 21 5 3"/></svg>
              </div>
            </div>
            {resource.videoDuration !== undefined && (
              <span className="absolute bottom-2 right-2 px-1.5 py-0.5 rounded text-[10px] font-semibold bg-black/60 text-white tabular-nums">
                {formatDuration(resource.videoDuration)}
              </span>
            )}
          </div>
        ) : resource.resourceType === 'Text' ? (
          <div className="w-full h-full p-3.5 flex items-start overflow-hidden">
            <p className="text-xs text-on-surface-variant leading-relaxed line-clamp-5">{resource.textContent}</p>
          </div>
        ) : (
          <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" className="text-on-surface-variant/30">
            <rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/><polyline points="21 15 16 10 5 21"/>
          </svg>
        )}

        {/* Type badge */}
        <span className={`absolute top-2 left-2 px-1.5 py-0.5 rounded text-[10px] font-semibold ${TYPE_BADGE[resource.resourceType]}`}>
          {TYPE_LABEL[resource.resourceType]}
        </span>

        {/* Delete overlay */}
        {hovered && (
          <div className="absolute inset-0 bg-black/40 flex items-center justify-center">
            <button onClick={() => onDelete(resource.id)}
              className="p-2 rounded-lg bg-error text-on-error hover:opacity-90 transition-opacity"
              title="删除素材">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/>
                <path d="M10 11v6M14 11v6"/><path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2"/>
              </svg>
            </button>
          </div>
        )}
      </div>

      {/* Info */}
      <div className="p-3 flex flex-col gap-1.5">
        <p className="text-sm font-medium text-text-primary-dark truncate" title={resource.title}>{resource.title}</p>
        <p className="text-xs text-on-surface-variant tabular-nums">
          {resource.resourceType === 'Image' && [
            resource.imageWidth && `${resource.imageWidth}×${resource.imageHeight}`,
            formatFileSize(resource.imageSize),
          ].filter(Boolean).join(' · ')}
          {resource.resourceType === 'Video' && [
            resource.videoWidth && `${resource.videoWidth}×${resource.videoHeight}`,
            resource.videoDuration !== undefined && formatDuration(resource.videoDuration),
          ].filter(Boolean).join(' · ')}
          {resource.resourceType === 'Text' && `${resource.textContent?.length ?? 0} 字符`}
        </p>
        {resource.tags.length > 0 && (
          <div className="flex flex-wrap gap-1 pt-0.5">
            {resource.tags.slice(0, 3).map(tag => (
              <button key={tag.id} onClick={() => onTagClick(tag.id)}
                className="inline-flex items-center gap-1 px-1.5 py-0.5 rounded-full text-[10px] font-semibold bg-primary/8 text-primary hover:bg-primary/15 transition-colors">
                {tag.color && <span className="w-1.5 h-1.5 rounded-full shrink-0" style={{ backgroundColor: tag.color }} />}
                {tag.name}
              </button>
            ))}
            {resource.tags.length > 3 && (
              <span className="px-1.5 py-0.5 rounded-full text-[10px] font-semibold bg-surface-container-high text-on-surface-variant">
                +{resource.tags.length - 3}
              </span>
            )}
          </div>
        )}
      </div>
    </div>
  )
}

// ── Upload Modal ──────────────────────────────────────────────────────────────

function UploadModal({
  allTags, onClose, onAdd,
}: {
  allTags: TagNode[]; onClose: () => void; onAdd: (r: Resource) => void
}) {
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [selectedTagIds, setSelectedTagIds] = useState<number[]>([])
  const [file, setFile] = useState<File | null>(null)
  const [preview, setPreview] = useState<string | null>(null)
  const [fileType, setFileType] = useState<'Image' | 'Video' | null>(null)
  const [error, setError] = useState<string | null>(null)
  const fileInputRef = useRef<HTMLInputElement>(null)
  const flatTags = flattenTagTree(allTags)

  function handleFileChange(e: React.ChangeEvent<HTMLInputElement>) {
    const f = e.target.files?.[0]
    if (!f) return
    setFile(f)
    if (!title) setTitle(f.name.replace(/\.[^.]+$/, ''))
    const isVideo = f.type.startsWith('video/')
    setFileType(isVideo ? 'Video' : 'Image')
    const reader = new FileReader()
    reader.onload = ev => setPreview(ev.target?.result as string)
    reader.readAsDataURL(f)
  }

  function toggleTag(id: number) {
    setSelectedTagIds(prev => prev.includes(id) ? prev.filter(t => t !== id) : [...prev, id])
  }

  function handleAdd() {
    if (!title.trim()) { setError('请填写标题'); return }
    if (!file) { setError('请选择文件'); return }
    const tags = flatTags.filter(t => selectedTagIds.includes(t.id)).map(t => ({ id: t.id, name: t.name, color: t.color }))
    const localUrl = URL.createObjectURL(file)
    const resource: Resource = {
      id: nextResourceId++,
      resourceType: fileType ?? 'Image',
      title: title.trim(),
      description: description.trim() || undefined,
      ...(fileType === 'Image'
        ? { imageUrl: localUrl, imageThumbnailUrl: localUrl, imageSize: file.size, imageFormat: file.name.split('.').pop() }
        : { videoUrl: localUrl, videoSize: file.size, videoFormat: file.name.split('.').pop() }),
      createdAt: new Date().toISOString().slice(0, 10),
      tags,
    }
    onAdd(resource)
  }

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50" onClick={onClose}>
      <div className="bg-surface-container-lowest rounded-xl shadow-xl w-full max-w-lg mx-4 max-h-[90vh] overflow-y-auto border border-border-subtle"
        onClick={e => e.stopPropagation()}>
        {/* Header */}
        <div className="flex items-center justify-between px-6 py-4 border-b border-border-subtle">
          <h2 className="text-base font-semibold text-text-primary-dark">上传素材</h2>
          <button onClick={onClose} className="p-1.5 rounded-lg text-on-surface-variant hover:bg-surface-container transition-colors">
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
              <line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>
            </svg>
          </button>
        </div>

        <div className="px-6 py-5 flex flex-col gap-4">
          {/* Drop zone */}
          <div
            className="border-2 border-dashed border-border-subtle rounded-xl flex flex-col items-center justify-center gap-2 py-6 cursor-pointer hover:border-primary/50 hover:bg-surface-container-low transition-colors"
            onClick={() => fileInputRef.current?.click()}
          >
            {preview && fileType === 'Image' ? (
              <img src={preview} alt="preview" className="max-h-36 rounded-lg object-contain" />
            ) : preview && fileType === 'Video' ? (
              <div className="flex flex-col items-center gap-2">
                <svg width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" className="text-primary-container">
                  <polygon points="5 3 19 12 5 21 5 3"/>
                </svg>
                <p className="text-xs text-on-surface-variant">{file?.name}</p>
              </div>
            ) : (
              <>
                <svg width="32" height="32" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" className="text-on-surface-variant">
                  <path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/>
                  <polyline points="17 8 12 3 7 8"/><line x1="12" y1="3" x2="12" y2="15"/>
                </svg>
                <p className="text-sm text-on-surface-variant">点击选择图片或视频文件</p>
                <p className="text-xs text-on-surface-variant/60">JPG、PNG、GIF、WebP · MP4、WebM</p>
              </>
            )}
            <input ref={fileInputRef} type="file" accept="image/*,video/*" className="hidden" onChange={handleFileChange} />
          </div>

          {/* Title */}
          <div className="flex flex-col gap-1.5">
            <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">
              标题 <span className="text-error normal-case tracking-normal">*</span>
            </label>
            <input type="text" value={title} onChange={e => setTitle(e.target.value)} placeholder="输入素材标题"
              className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:border-primary/60 transition-colors" />
          </div>

          {/* Description */}
          <div className="flex flex-col gap-1.5">
            <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">描述</label>
            <textarea value={description} onChange={e => setDescription(e.target.value)} placeholder="可选描述" rows={2}
              className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:border-primary/60 transition-colors resize-none" />
          </div>

          {/* Tags */}
          {flatTags.length > 0 && (
            <div className="flex flex-col gap-1.5">
              <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">添加标签</label>
              <div className="flex flex-wrap gap-1.5 p-3 rounded-lg border border-border-subtle bg-surface-container max-h-28 overflow-y-auto">
                {flatTags.map(tag => (
                  <button key={tag.id} type="button" onClick={() => toggleTag(tag.id)}
                    className={`inline-flex items-center gap-1 px-2 py-1 rounded-full text-xs font-semibold transition-colors ${
                      selectedTagIds.includes(tag.id)
                        ? 'bg-primary-container text-on-primary-container'
                        : 'bg-surface-container-high text-on-surface-variant hover:bg-surface-container-highest'
                    }`}>
                    {tag.color && <span className="w-1.5 h-1.5 rounded-full shrink-0" style={{ backgroundColor: tag.color }} />}
                    {tag.name}
                  </button>
                ))}
              </div>
            </div>
          )}

          {error && <p className="text-sm text-error">{error}</p>}

          <div className="flex gap-2 justify-end pt-1">
            <button onClick={onClose}
              className="px-4 py-2 rounded-lg text-sm font-medium text-on-surface-variant border border-border-subtle hover:bg-surface-container transition-colors">
              取消
            </button>
            <button onClick={handleAdd}
              className="px-4 py-2.5 rounded-lg text-sm font-medium bg-primary-container text-on-primary-container hover:opacity-90 transition-opacity">
              添加到素材库
            </button>
          </div>
        </div>
      </div>
    </div>
  )
}

// ── Main Page ─────────────────────────────────────────────────────────────────

export default function AssetLibraryPage() {
  const [tags] = useState<TagNode[]>(INITIAL_TAGS)
  const [resources, setResources] = useState<Resource[]>(INITIAL_RESOURCES)
  const [selectedTagId, setSelectedTagId] = useState<number | null>(null)
  const [search, setSearch] = useState('')
  const [typeFilter, setTypeFilter] = useState<ResourceType>('All')
  const [showUpload, setShowUpload] = useState(false)

  const handleDeleteResource = useCallback((id: number) => {
    if (!confirm('确认删除此素材？')) return
    setResources(prev => prev.filter(r => r.id !== id))
  }, [])

  const handleAddResource = useCallback((r: Resource) => {
    setResources(prev => [r, ...prev])
    setShowUpload(false)
  }, [])

  const flatTags = flattenTagTree(tags)
  const selectedTagName = selectedTagId ? flatTags.find(t => t.id === selectedTagId)?.name : null

  const filtered = resources.filter(r => {
    const matchTag = selectedTagId === null || r.tags.some(t => t.id === selectedTagId)
    const matchSearch = !search || r.title.toLowerCase().includes(search.toLowerCase())
    const matchType = typeFilter === 'All' || r.resourceType === typeFilter
    return matchTag && matchSearch && matchType
  })

  const typeOptions: { value: ResourceType; label: string }[] = [
    { value: 'All', label: '全部' },
    { value: 'Image', label: '图片' },
    { value: 'Video', label: '视频' },
    { value: 'Text', label: '文本' },
  ]

  return (
    <div className="flex flex-col flex-1 min-h-0 bg-bg-basic">
      {/* Page Header */}
      <div className="shrink-0 px-(--spacing-container-margin) py-5 border-b border-border-subtle bg-surface-container-lowest">
        <div className="flex items-start justify-between">
          <div className="flex items-center gap-3">
            <AssetsLibIcon />
            <div>
              <h1 className="text-[28px] font-semibold leading-[36px] tracking-[-0.02em] text-text-primary-dark">
                素材库
              </h1>
              <p className="text-xs text-on-surface-variant mt-0.5">
                管理图片、视频与文本素材，统一支持 Google Ads 与 Meta Ads
              </p>
            </div>
          </div>
          <div className="flex items-center gap-2 pt-1">
            <Link to="/tags"
              className="flex items-center gap-1.5 px-3 py-1.5 rounded-lg text-sm font-medium text-on-surface-variant border border-border-subtle bg-surface-container-low hover:bg-surface-container transition-colors">
              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z"/>
                <line x1="7" y1="7" x2="7.01" y2="7"/>
              </svg>
              管理标签
            </Link>
            <button onClick={() => setShowUpload(true)}
              className="flex items-center gap-2 px-4 py-2.5 bg-primary-container text-on-primary-container rounded-lg text-sm font-medium hover:opacity-90 transition-opacity">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                <path d="M5 12h14"/><path d="M12 5v14"/>
              </svg>
              上传素材
            </button>
          </div>
        </div>

        {/* Secondary toolbar */}
        <div className="flex items-center gap-3 mt-4">
          {/* Search */}
          <div className="flex items-center gap-2 px-3 py-1.5 rounded-lg border border-border-subtle bg-surface-container-low text-sm text-on-surface-variant w-56">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" className="shrink-0">
              <circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/>
            </svg>
            <input type="text" value={search} onChange={e => setSearch(e.target.value)} placeholder="搜索素材…"
              className="bg-transparent outline-none text-sm w-full placeholder:text-on-surface-variant/50" />
          </div>

          {/* Type filter */}
          <div className="flex rounded-lg border border-border-subtle overflow-hidden">
            {typeOptions.map(opt => (
              <button key={opt.value} onClick={() => setTypeFilter(opt.value)}
                className={`px-3 py-1.5 text-xs font-semibold transition-colors ${
                  typeFilter === opt.value
                    ? 'bg-primary-container text-on-primary-container'
                    : 'bg-surface-container-low text-on-surface-variant hover:bg-surface-container'
                }`}>
                {opt.label}
              </button>
            ))}
          </div>

          <span className="text-xs text-on-surface-variant ml-1">
            {selectedTagName
              ? `标签「${selectedTagName}」· ${filtered.length} 项`
              : `共 ${filtered.length} 项`}
          </span>
        </div>
      </div>

      {/* Body */}
      <div className="flex flex-1 min-h-0">
        {/* Tag tree panel */}
        <aside className="w-60 shrink-0 border-r border-border-subtle bg-surface-container-lowest flex flex-col overflow-hidden">
          <div className="px-4 py-3 border-b border-border-subtle shrink-0">
            <p className="text-xs font-semibold text-on-surface-variant uppercase tracking-wider">标签筛选</p>
          </div>
          <div className="flex-1 overflow-y-auto p-3 flex flex-col gap-1">
            {/* All */}
            <button onClick={() => setSelectedTagId(null)}
              className={`w-full flex items-center gap-2 px-2.5 py-2 rounded-lg text-sm transition-colors ${
                selectedTagId === null
                  ? 'bg-primary-container/10 text-primary-container font-medium'
                  : 'text-on-surface-variant hover:bg-surface-container hover:text-on-surface'
              }`}>
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                <rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/><polyline points="21 15 16 10 5 21"/>
              </svg>
              全部素材
            </button>
            
            <div className="my-1 border-t border-border-subtle/50" />
            
            <div className="flex flex-col gap-0.5">
              {tags.map(tag => (
                <TagTreeNode key={tag.id} node={tag} selectedId={selectedTagId} onSelect={setSelectedTagId} />
              ))}
            </div>
          </div>
        </aside>

        {/* Grid */}
        <main className="flex-1 overflow-y-auto bg-surface-container-low">
          {filtered.length === 0 ? (
            <div className="flex flex-col items-center justify-center h-full gap-4 text-center px-8">
              <div className="w-16 h-16 rounded-xl border border-border-subtle bg-surface-container-lowest flex items-center justify-center">
                <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" className="text-on-surface-variant/40">
                  <rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/><polyline points="21 15 16 10 5 21"/>
                </svg>
              </div>
              <div>
                <p className="text-sm font-semibold text-text-primary-dark">
                  {search ? `未找到「${search}」相关素材` : '暂无素材'}
                </p>
                <p className="text-xs text-on-surface-variant mt-1">
                  {search ? '尝试修改搜索词或清除筛选条件' : '点击「上传素材」开始添加图片或视频'}
                </p>
              </div>
              {!search && (
                <button onClick={() => setShowUpload(true)}
                  className="flex items-center gap-2 px-4 py-2.5 bg-primary-container text-on-primary-container rounded-lg text-sm font-medium hover:opacity-90 transition-opacity">
                  <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                    <path d="M5 12h14"/><path d="M12 5v14"/>
                  </svg>
                  上传素材
                </button>
              )}
            </div>
          ) : (
            <div className="p-(--spacing-container-margin)">
              <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-5 xl:grid-cols-6 gap-(--spacing-gutter)">
                {filtered.map(r => (
                  <AssetCard key={r.id} resource={r} onDelete={handleDeleteResource} onTagClick={setSelectedTagId} />
                ))}
              </div>
            </div>
          )}
        </main>
      </div>

      {/* Modals */}
      {showUpload && (
        <UploadModal allTags={tags} onClose={() => setShowUpload(false)} onAdd={handleAddResource} />
      )}
    </div>
  )
}
