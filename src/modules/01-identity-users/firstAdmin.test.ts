// Only ONE account may become the admin, even when two people register at the very same moment.
import { afterAll, describe, expect, test } from 'bun:test'
import { makeRouter } from './testKit'

const kit = makeRouter()
afterAll(kit.cleanup)

describe('the first admin', () => {
  test('two sign-ups at the same moment give one admin and one student', async () => {
    const [first, second] = await Promise.all([kit.register('Alice'), kit.register('Bob')])
    expect(first.response.status).toBe(200)
    expect(second.response.status).toBe(200)

    const roles = [
      (await kit.me(first.cookie)).body.user?.role,
      (await kit.me(second.cookie)).body.user?.role,
    ].sort()
    expect(roles).toEqual(['admin', 'student'])
  })
})
