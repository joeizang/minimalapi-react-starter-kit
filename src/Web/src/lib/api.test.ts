import { describe, it, expect } from 'vitest'
import { api } from '../lib/api'

describe('api wrapper', () => {
  it('adds CSRF header on mutating requests', async () => {
    const oldFetch = global.fetch as any
    ;(global as any).document = { cookie: 'XSRF-TOKEN=abc' } as any
    let capturedHeaders: any = null
    ;(global as any).fetch = async (_: any, init?: any) => {
      capturedHeaders = init?.headers
      return { ok: true, json: async () => ({ ok: true }), status: 200 }
    }
    await api('/api/v1/todos', { method: 'POST', body: '{}' })
    expect(capturedHeaders.get('X-CSRF-TOKEN')).toBe('abc')
    ;(global as any).fetch = oldFetch
  })
})
