// A deactivated account must be locked out of Better Auth's own routes too, not only /api/me.
// (Other modules might call /api/auth/get-session, and the login cookie lasts 7 days.)
import { afterAll, describe, expect, test } from 'bun:test'
import { makeRouter } from './testKit'

const kit = makeRouter()
afterAll(kit.cleanup)

describe('deactivated accounts and the /api/auth routes', () => {
  test('the old cookie of a deactivated account is refused everywhere', async () => {
    const admin = await kit.register('Alice')
    const student = await kit.register('Bob')
    const studentId = String((await kit.me(student.cookie)).body.user?.id)

    // Before deactivation the student's cookie works on a Better Auth route.
    expect(
      (await kit.call('GET', '/api/auth/get-session', { cookie: student.cookie })).status,
    ).toBe(200)

    await kit.call('PUT', `/api/users/${studentId}/active`, {
      cookie: admin.cookie,
      body: { active: false },
    })

    expect((await kit.me(student.cookie)).status).toBe(401)
    const session = await kit.call('GET', '/api/auth/get-session', { cookie: student.cookie })
    expect(session.status).toBe(403)
    const change = await kit.call('POST', '/api/auth/change-password', {
      cookie: student.cookie,
      body: { currentPassword: 'correct-horse-battery', newPassword: 'another-long-password' },
    })
    expect(change.status).toBe(403)
    const update = await kit.call('POST', '/api/auth/update-user', {
      cookie: student.cookie,
      body: { name: 'Still here' },
    })
    expect(update.status).toBe(403)

    // Signing out stays possible, and an active account is not affected.
    expect((await kit.call('POST', '/api/auth/sign-out', { cookie: student.cookie })).status).toBe(
      200,
    )
    expect((await kit.call('GET', '/api/auth/get-session', { cookie: admin.cookie })).status).toBe(
      200,
    )

    // Activating the account again gives the cookie its power back.
    await kit.call('PUT', `/api/users/${studentId}/active`, {
      cookie: admin.cookie,
      body: { active: true },
    })
    expect(
      (await kit.call('GET', '/api/auth/get-session', { cookie: student.cookie })).status,
    ).toBe(200)
  })
})
