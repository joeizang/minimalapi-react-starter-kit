import { FormEvent, useState } from 'react'
import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query'
import { api } from '../../lib/api'

type Todo = { id: string; title: string; isDone: boolean }

export function TodosPage() {
  const qc = useQueryClient()
  const { data } = useQuery<Todo[]>({ queryKey: ['todos'], queryFn: () => api('/api/v1/todos') })
  const [title, setTitle] = useState('')

  const create = useMutation({
    mutationFn: (title: string) => api('/api/v1/todos', { method: 'POST', body: JSON.stringify({ title }) }),
    onSuccess: () => { qc.invalidateQueries({ queryKey: ['todos'] }); setTitle('') }
  })

  const toggle = useMutation({
    mutationFn: (t: Todo) => api(`/api/v1/todos/${t.id}`, { method: 'PUT', body: JSON.stringify({ title: t.title, isDone: !t.isDone }) }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['todos'] })
  })

  const del = useMutation({
    mutationFn: (id: string) => api(`/api/v1/todos/${id}`, { method: 'DELETE' }),
    onSuccess: () => qc.invalidateQueries({ queryKey: ['todos'] })
  })

  function onSubmit(e: FormEvent) {
    e.preventDefault()
    if (!title.trim()) return
    create.mutate(title.trim())
  }

  return (
    <div className="max-w-lg mx-auto">
      <h1 className="text-xl font-semibold mb-4">Todos</h1>
      <form onSubmit={onSubmit} className="flex gap-2 mb-4">
        <input className="flex-1 rounded border px-3 py-2" placeholder="Add a todo..." value={title} onChange={e => setTitle(e.target.value)} />
        <button className="rounded bg-black text-white px-3 py-2">Add</button>
      </form>
      <ul className="space-y-2">
        {(data ?? []).map(t => (
          <li key={t.id} className="flex items-center gap-2 border rounded px-3 py-2 bg-white">
            <input type="checkbox" checked={t.isDone} onChange={() => toggle.mutate(t)} />
            <span className={t.isDone ? 'line-through text-gray-500' : ''}>{t.title}</span>
            <button className="ml-auto text-sm underline" onClick={() => del.mutate(t.id)}>Delete</button>
          </li>
        ))}
      </ul>
    </div>
  )
}
