import { useState } from 'react'

// ── Types ─────────────────────────────────────────────────────────────────────

export interface AttrPair {
  key: string
  value: string
}

export interface TagNode {
  id: number
  parentId: number | null
  name: string
  description?: string
  color?: string
  level: number
  attributes: AttrPair[]
  children?: TagNode[]
}

// ── Mock Data ─────────────────────────────────────────────────────────────────

export let nextTagId = 15

export const INITIAL_TAGS: TagNode[] = [
  {
    id: 1, parentId: null, name: '广告平台', color: '#6366f1', level: 0, attributes: [],
    children: [
      {
        id: 2, parentId: 1, name: 'Google Ads', color: '#4285F4', level: 1, attributes: [],
        children: [
          { id: 4, parentId: 2, name: '搜索广告', color: '#34A853', level: 2, attributes: [{ key: 'format', value: 'text' }, { key: 'platform', value: 'google' }] },
          { id: 5, parentId: 2, name: '展示广告', color: '#FBBC05', level: 2, attributes: [{ key: 'format', value: 'image' }, { key: 'platform', value: 'google' }] },
        ],
      },
      {
        id: 3, parentId: 1, name: 'Meta Ads', color: '#1877F2', level: 1, attributes: [],
        children: [
          { id: 6, parentId: 3, name: 'Feed 广告', color: '#42b72a', level: 2, attributes: [{ key: 'placement', value: 'feed' }, { key: 'platform', value: 'meta' }] },
          { id: 7, parentId: 3, name: '故事广告', color: '#e91e8c', level: 2, attributes: [{ key: 'placement', value: 'stories' }, { key: 'platform', value: 'meta' }] },
        ],
      },
    ],
  },
  {
    id: 8, parentId: null, name: '尺寸规格', color: '#f59e0b', level: 0, attributes: [],
    children: [
      { id: 9, parentId: 8, name: '横幅 16:9', color: '#f97316', level: 1, attributes: [{ key: 'ratio', value: '16:9' }, { key: 'min_width', value: '1200' }] },
      { id: 10, parentId: 8, name: '方形 1:1', color: '#84cc16', level: 1, attributes: [{ key: 'ratio', value: '1:1' }, { key: 'min_width', value: '1080' }] },
      { id: 11, parentId: 8, name: '竖版 9:16', color: '#06b6d4', level: 1, attributes: [{ key: 'ratio', value: '9:16' }, { key: 'min_width', value: '1080' }] },
    ],
  },
  {
    id: 12, parentId: null, name: '促销活动', color: '#ec4899', level: 0, attributes: [{ key: 'season', value: '2026' }],
    children: [
      { id: 13, parentId: 12, name: '夏季促销', color: '#f43f5e', level: 1, attributes: [{ key: 'period', value: 'summer' }] },
      { id: 14, parentId: 12, name: '新品发布', color: '#8b5cf6', level: 1, attributes: [{ key: 'period', value: 'launch' }] },
    ],
  },
]

// ── Helpers ───────────────────────────────────────────────────────────────────

export function flattenTagTree(nodes: TagNode[]): TagNode[] {
  const result: TagNode[] = []
  function walk(list: TagNode[]) {
    for (const n of list) {
      result.push(n)
      if (n.children?.length) walk(n.children)
    }
  }
  walk(nodes)
  return result
}

export function findTag(nodes: TagNode[], id: number): TagNode | undefined {
  return flattenTagTree(nodes).find(t => t.id === id)
}

export function insertTagNode(nodes: TagNode[], tag: TagNode): TagNode[] {
  if (tag.parentId === null) return [...nodes, { ...tag, children: [] }]
  return nodes.map(n => {
    if (n.id === tag.parentId) return { ...n, children: [...(n.children ?? []), { ...tag, children: [] }] }
    if (n.children?.length) return { ...n, children: insertTagNode(n.children, tag) }
    return n
  })
}

export function updateTagNode(nodes: TagNode[], updated: TagNode): TagNode[] {
  return nodes.map(n => {
    if (n.id === updated.id) return { ...updated, children: n.children }
    if (n.children?.length) return { ...n, children: updateTagNode(n.children, updated) }
    return n
  })
}

export function deleteTagNode(nodes: TagNode[], id: number): TagNode[] {
  return nodes
    .filter(n => n.id !== id)
    .map(n => n.children?.length ? { ...n, children: deleteTagNode(n.children, id) } : n)
}

// ── Icons ─────────────────────────────────────────────────────────────────────

function TagsIcon() {
  return (
    <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round" className="text-primary-container">
      <path d="M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z"/>
      <line x1="7" y1="7" x2="7.01" y2="7"/>
    </svg>
  )
}

// ── Main Page ─────────────────────────────────────────────────────────────────

export default function TagManagerPage() {
  const [tags, setTags] = useState<TagNode[]>(INITIAL_TAGS)
  const [editing, setEditing] = useState<(Partial<TagNode> & { attrPairs: AttrPair[] }) | null>(null)
  const [error, setError] = useState<string | null>(null)
  
  const flatTags = flattenTagTree(tags)

  function startCreate() { setEditing({ name: '', color: '#1a73e8', description: '', parentId: null, attrPairs: [] }); setError(null) }
  function startEdit(tag: TagNode) { setEditing({ ...tag, attrPairs: tag.attributes ?? [] }); setError(null) }
  function cancel() { setEditing(null); setError(null) }

  function save() {
    if (!editing?.name?.trim()) { setError('标签名称不能为空'); return }
    const attrPairs = editing.attrPairs.filter(p => p.key.trim())
    if (editing.id) {
      const updated: TagNode = {
        id: editing.id, parentId: editing.parentId ?? null, name: editing.name.trim(),
        description: editing.description, color: editing.color, level: editing.level ?? 0,
        attributes: attrPairs, children: findTag(tags, editing.id)?.children ?? [],
      }
      setTags(updateTagNode(tags, updated))
    } else {
      const parentNode = editing.parentId ? findTag(tags, editing.parentId) : null
      const newTag: TagNode = {
        id: nextTagId++, parentId: editing.parentId ?? null, name: editing.name.trim(),
        description: editing.description, color: editing.color,
        level: parentNode ? parentNode.level + 1 : 0, attributes: attrPairs, children: [],
      }
      setTags(insertTagNode(tags, newTag))
    }
    cancel()
  }

  function deleteTag(id: number) {
    if (!confirm('确认删除此标签？子标签也会一并删除。')) return
    setTags(deleteTagNode(tags, id))
  }

  function addAttr() { if (!editing) return; setEditing({ ...editing, attrPairs: [...editing.attrPairs, { key: '', value: '' }] }) }
  function updateAttr(i: number, field: 'key' | 'value', val: string) {
    if (!editing) return
    setEditing({ ...editing, attrPairs: editing.attrPairs.map((p, idx) => idx === i ? { ...p, [field]: val } : p) })
  }
  function removeAttr(i: number) { if (!editing) return; setEditing({ ...editing, attrPairs: editing.attrPairs.filter((_, idx) => idx !== i) }) }

  return (
    <div className="flex flex-col flex-1 min-h-0 bg-bg-basic">
      {/* Page Header */}
      <div className="shrink-0 px-(--spacing-container-margin) py-5 border-b border-border-subtle bg-surface-container-lowest">
        <div className="flex items-start justify-between">
          <div className="flex items-center gap-3">
            <TagsIcon />
            <div>
              <h1 className="text-[28px] font-semibold leading-[36px] tracking-[-0.02em] text-text-primary-dark">
                标签管理
              </h1>
              <p className="text-xs text-on-surface-variant mt-0.5">
                管理素材库的标签分类体系与扩展属性
              </p>
            </div>
          </div>
          <div className="flex items-center gap-2 pt-1">
            <button onClick={startCreate}
              className="flex items-center gap-2 px-4 py-2.5 bg-primary-container text-on-primary-container rounded-lg text-sm font-medium hover:opacity-90 transition-opacity">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
                <path d="M5 12h14"/><path d="M12 5v14"/>
              </svg>
              新建标签
            </button>
          </div>
        </div>
      </div>

      {/* Body */}
      <div className="flex flex-1 min-h-0 p-(--spacing-container-margin) gap-(--spacing-gutter)">
        
        {/* Tag list */}
        <div className="flex-1 rounded-xl border border-border-subtle bg-surface-container-lowest overflow-hidden flex flex-col">
          <div className="px-5 py-4 border-b border-border-subtle bg-surface-container-low flex items-center justify-between">
            <h2 className="text-base font-semibold text-text-primary-dark">全部标签</h2>
            <span className="text-xs text-on-surface-variant">共 {flatTags.length} 个标签</span>
          </div>
          
          <div className="flex-1 overflow-y-auto">
            {flatTags.length === 0 ? (
              <div className="flex flex-col items-center justify-center h-full gap-4 text-center px-8">
                <div className="w-16 h-16 rounded-xl border border-border-subtle bg-surface-container-lowest flex items-center justify-center">
                  <svg width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" className="text-on-surface-variant/40">
                    <path d="M20.59 13.41l-7.17 7.17a2 2 0 0 1-2.83 0L2 12V2h10l8.59 8.59a2 2 0 0 1 0 2.82z"/>
                    <line x1="7" y1="7" x2="7.01" y2="7"/>
                  </svg>
                </div>
                <div>
                  <p className="text-sm font-semibold text-text-primary-dark">暂无标签</p>
                  <p className="text-xs text-on-surface-variant mt-1">点击右上角「新建标签」开始创建分类体系</p>
                </div>
              </div>
            ) : (
              <table className="w-full text-sm">
                <thead>
                  <tr className="border-b border-border-subtle bg-surface-container-lowest">
                    <th className="text-left px-5 py-3 text-xs font-semibold text-on-surface-variant uppercase tracking-wider">标签名称</th>
                    <th className="text-left px-3 py-3 text-xs font-semibold text-on-surface-variant uppercase tracking-wider">描述</th>
                    <th className="text-left px-3 py-3 text-xs font-semibold text-on-surface-variant uppercase tracking-wider">扩展属性</th>
                    <th className="px-3 py-3 w-20" />
                  </tr>
                </thead>
                <tbody>
                  {flatTags.map(tag => (
                    <tr key={tag.id} className="border-b border-border-subtle last:border-b-0 hover:bg-surface-container-low/50 transition-colors group">
                      <td className="px-5 py-3" style={{ paddingLeft: `${tag.level * 20 + 20}px` }}>
                        <div className="flex items-center gap-2">
                          {tag.color && <span className="w-2.5 h-2.5 rounded-full shrink-0 shadow-sm" style={{ backgroundColor: tag.color }} />}
                          <span className="font-medium text-text-primary-dark">{tag.name}</span>
                        </div>
                      </td>
                      <td className="px-3 py-3 text-on-surface-variant truncate max-w-[200px]">
                        {tag.description || <span className="text-on-surface-variant/40">—</span>}
                      </td>
                      <td className="px-3 py-3">
                        {tag.attributes.length > 0 ? (
                          <div className="flex flex-wrap gap-1">
                            {tag.attributes.map((a, i) => (
                              <span key={i} className="text-[10px] font-medium px-1.5 py-0.5 rounded bg-surface-container-high text-on-surface-variant border border-border-subtle/50" title={`${a.key}: ${a.value}`}>
                                {a.key}
                              </span>
                            ))}
                          </div>
                        ) : (
                          <span className="text-xs text-on-surface-variant/40">—</span>
                        )}
                      </td>
                      <td className="px-3 py-3">
                        <div className="flex gap-1 opacity-0 group-hover:opacity-100 transition-opacity justify-end">
                          <button onClick={() => startEdit(tag)}
                            className="p-1.5 rounded-lg text-on-surface-variant hover:text-primary hover:bg-primary/8 transition-colors" title="编辑">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                              <path d="M11 4H4a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-7"/>
                              <path d="M18.5 2.5a2.121 2.121 0 0 1 3 3L12 15l-4 1 1-4 9.5-9.5z"/>
                            </svg>
                          </button>
                          <button onClick={() => deleteTag(tag.id)}
                            className="p-1.5 rounded-lg text-on-surface-variant hover:text-error hover:bg-error-container/30 transition-colors" title="删除">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                              <polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/>
                              <path d="M10 11v6M14 11v6"/>
                            </svg>
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            )}
          </div>
        </div>

        {/* Edit panel */}
        {editing && (
          <div className="w-80 shrink-0 rounded-xl border border-border-subtle bg-surface-container-lowest overflow-hidden flex flex-col shadow-sm">
            <div className="px-5 py-4 border-b border-border-subtle bg-surface-container-low flex items-center justify-between">
              <h2 className="text-base font-semibold text-text-primary-dark">
                {editing.id ? '编辑标签' : '新建标签'}
              </h2>
              <button onClick={cancel} className="p-1 rounded-lg text-on-surface-variant hover:bg-surface-container transition-colors">
                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                  <line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/>
                </svg>
              </button>
            </div>
            
            <div className="p-5 flex flex-col gap-4 overflow-y-auto">
              <div className="flex flex-col gap-1.5">
                <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">
                  标签名称 <span className="text-error normal-case tracking-normal">*</span>
                </label>
                <input type="text" value={editing.name ?? ''} onChange={e => setEditing({ ...editing, name: e.target.value })}
                  placeholder="如：Google Ads"
                  className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:border-primary/60 transition-colors" />
              </div>
              
              <div className="flex flex-col gap-1.5">
                <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">描述</label>
                <input type="text" value={editing.description ?? ''} onChange={e => setEditing({ ...editing, description: e.target.value })}
                  placeholder="可选描述"
                  className="px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm text-text-primary-dark placeholder:text-on-surface-variant/50 focus:outline-none focus:border-primary/60 transition-colors" />
              </div>

              <div className="flex gap-4 items-end">
                <div className="flex flex-col gap-1.5">
                  <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">颜色</label>
                  <input type="color" value={editing.color || '#1a73e8'} onChange={e => setEditing({ ...editing, color: e.target.value })}
                    className="w-10 h-10 rounded-lg cursor-pointer border border-border-subtle p-0.5 bg-surface-container-lowest" />
                </div>
                <div className="flex flex-col gap-1.5 flex-1 min-w-0">
                  <label className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">父标签</label>
                  <select value={editing.parentId ?? ''} onChange={e => setEditing({ ...editing, parentId: e.target.value ? Number(e.target.value) : null })}
                    className="w-full px-3 py-2 rounded-lg border border-border-subtle bg-surface-container-lowest text-sm text-text-primary-dark focus:outline-none focus:border-primary/60 transition-colors">
                    <option value="">无（根节点）</option>
                    {flatTags.filter(t => t.id !== editing.id).map(t => (
                      <option key={t.id} value={t.id}>{'\u00A0'.repeat(t.level * 2)}{t.name}</option>
                    ))}
                  </select>
                </div>
              </div>

              {/* Extension attributes */}
              <div className="flex flex-col gap-2 pt-2 border-t border-border-subtle">
                <div className="flex items-center justify-between">
                  <span className="text-xs font-semibold text-on-surface-variant uppercase tracking-wide">扩展属性</span>
                  <button onClick={addAttr} className="text-xs font-medium text-primary hover:underline flex items-center gap-1">
                    <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
                    添加属性
                  </button>
                </div>
                {editing.attrPairs.length === 0 && (
                  <div className="text-center py-4 bg-surface-container-low rounded-lg border border-border-subtle border-dashed">
                    <p className="text-xs text-on-surface-variant/60">暂无扩展属性</p>
                  </div>
                )}
                {editing.attrPairs.map((pair, i) => (
                  <div key={i} className="flex gap-2 items-center">
                    <input type="text" value={pair.key} onChange={e => updateAttr(i, 'key', e.target.value)} placeholder="键 (如 platform)"
                      className="flex-1 min-w-0 px-2.5 py-1.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-xs text-text-primary-dark placeholder:text-on-surface-variant/40 focus:outline-none focus:border-primary/60" />
                    <span className="text-on-surface-variant text-xs">:</span>
                    <input type="text" value={pair.value} onChange={e => updateAttr(i, 'value', e.target.value)} placeholder="值 (如 google)"
                      className="flex-1 min-w-0 px-2.5 py-1.5 rounded-lg border border-border-subtle bg-surface-container-lowest text-xs text-text-primary-dark placeholder:text-on-surface-variant/40 focus:outline-none focus:border-primary/60" />
                    <button onClick={() => removeAttr(i)} className="shrink-0 p-1.5 rounded-lg text-on-surface-variant hover:text-error hover:bg-error-container/30 transition-colors">
                      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
                        <polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6M14 11v6"/>
                      </svg>
                    </button>
                  </div>
                ))}
              </div>

              {error && <p className="text-sm text-error bg-error-container/50 px-3 py-2 rounded-lg">{error}</p>}
              
              <div className="flex gap-2 justify-end pt-4 mt-auto">
                <button onClick={cancel}
                  className="px-4 py-2 rounded-lg text-sm font-medium text-on-surface-variant border border-border-subtle hover:bg-surface-container transition-colors">
                  取消
                </button>
                <button onClick={save}
                  className="px-4 py-2 rounded-lg text-sm font-semibold bg-primary-container text-on-primary-container hover:opacity-90 transition-opacity">
                  保存
                </button>
              </div>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
