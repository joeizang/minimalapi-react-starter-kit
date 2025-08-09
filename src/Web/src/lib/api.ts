function getCookie(name: string): string | null {
  const match = document.cookie.match(new RegExp('(^| )' + name + '=([^;]+)'));
  return match ? decodeURIComponent(match[2]) : null;
}

async function ensureCsrf() {
  if (!getCookie('XSRF-TOKEN')) {
    await fetch('/api/v1/auth/csrf', { credentials: 'include' });
  }
}

export async function api<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers = new Headers(options.headers);
  if (!headers.has('Content-Type') && options.body) headers.set('Content-Type', 'application/json');

  const isMutating = ['POST','PUT','DELETE','PATCH'].includes((options.method ?? 'GET').toUpperCase());
  if (isMutating) {
    await ensureCsrf();
    const token = getCookie('XSRF-TOKEN');
    if (token) headers.set('X-CSRF-TOKEN', token);
  }

  const res = await fetch(path, { ...options, headers, credentials: 'include' });
  if (res.status === 401) {
    const r = await fetch('/api/v1/auth/refresh', { method: 'POST', credentials: 'include' });
    if (r.ok) {
      const retry = await fetch(path, { ...options, headers, credentials: 'include' });
      if (!retry.ok) throw new Error(await retry.text());
      return retry.json() as Promise<T>;
    }
  }
  if (!res.ok) throw new Error((await res.text()) || res.statusText);
  return res.json() as Promise<T>;
}
