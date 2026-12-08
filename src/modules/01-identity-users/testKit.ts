// Small helpers for the extra Module 1 tests (each test file makes its own router and users file).
import { mkdtempSync, rmSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { createRouter } from './router'

export const ORIGIN = 'http://localhost:3000'
export const PASSWORD = 'correct-horse-battery'

export function makeRouter() {
  const folder = mkdtempSync(join(tmpdir(), 'c3l-identity-extra-'))
  const router = createRouter({
    mountPath: '',
    usersFile: join(folder, 'users.json'),
    baseURL: ORIGIN,
    onResetLink: () => {},
  })

  const call = (
    method: string,
    path: string,
    options: { body?: unknown; cookie?: string } = {},
  ) => {
    const headers = new Headers({ origin: ORIGIN })
    if (options.body !== undefined) headers.set('content-type', 'application/json')
    if (options.cookie) headers.set('cookie', options.cookie)
    return router.handle(
      new Request(`${ORIGIN}${path}`, {
        method,
        headers,
        body: options.body === undefined ? undefined : JSON.stringify(options.body),
      }),
    )
  }

  const cookieOf = (response: Response) =>
    response.headers
      .getSetCookie()
      .map((cookie) => cookie.split(';')[0])
      .join('; ')

  async function register(
    name: string,
    email = `${name.toLowerCase().replace(/\W/g, '')}@example.com`,
  ) {
    const response = await call('POST', '/api/auth/sign-up/email', {
      body: { name, email, password: PASSWORD },
    })
    return { response, cookie: cookieOf(response) }
  }

  async function me(cookie: string) {
    const response = await call('GET', '/api/me', { cookie })
    return {
      status: response.status,
      body: (await response.json()) as { user?: Record<string, unknown> },
    }
  }

  return { call, register, me, cleanup: () => rmSync(folder, { recursive: true, force: true }) }
}
