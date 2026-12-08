// The name rule (1 to 100 characters) must hold on every route that can set a name, not only on
// PATCH /api/me: Better Auth's own sign-up and update-user routes are open to everyone.
import { afterAll, describe, expect, test } from 'bun:test'
import { makeRouter } from './testKit'

const kit = makeRouter()
afterAll(kit.cleanup)

describe('names on the Better Auth routes', () => {
  test('sign-up refuses empty, blank and over-long names', async () => {
    expect((await kit.register('', 'empty@example.com')).response.status).toBe(400)
    expect((await kit.register('   ', 'blank@example.com')).response.status).toBe(400)
    expect((await kit.register('x'.repeat(101), 'long@example.com')).response.status).toBe(400)
  })

  test('a 100 character name is fine and is stored without surrounding spaces', async () => {
    const exactly100 = await kit.register('y'.repeat(100), 'hundred@example.com')
    expect(exactly100.response.status).toBe(200)

    const padded = await kit.register('  Carol  ', 'carol@example.com')
    expect(padded.response.status).toBe(200)
    expect((await kit.me(padded.cookie)).body.user?.name).toBe('Carol')
  })

  test('update-user cannot be used to get around the limit', async () => {
    const dave = await kit.register('Dave', 'dave@example.com')
    const tooLong = await kit.call('POST', '/api/auth/update-user', {
      cookie: dave.cookie,
      body: { name: 'z'.repeat(5000) },
    })
    expect(tooLong.status).toBe(400)
    const blank = await kit.call('POST', '/api/auth/update-user', {
      cookie: dave.cookie,
      body: { name: '  ' },
    })
    expect(blank.status).toBe(400)
    expect((await kit.me(dave.cookie)).body.user?.name).toBe('Dave')

    const fine = await kit.call('POST', '/api/auth/update-user', {
      cookie: dave.cookie,
      body: { name: 'David' },
    })
    expect(fine.status).toBe(200)
    expect((await kit.me(dave.cookie)).body.user?.name).toBe('David')
  })
})
