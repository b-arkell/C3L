import { beforeAll, expect, test } from 'bun:test'
import { useFakeUserForTests } from '../auth'
import mod from '../index'

// pick the user with ?user_id= instead of signing in through Module 1
beforeAll(useFakeUserForTests)

test('classmate message arrives in a chat with the classmate', async () => {
    const res = await mod.router.handle(
        new Request('http://localhost/api/test-tools/classmate-message?user_id=tools-1', { method: 'POST' }),
    )
    expect(res.status).toBe(201)

    const chats = await mod.router.handle(
        new Request('http://localhost/api/me/conversations?user_id=tools-1'),
    )
    const list = (await chats.json()) as unknown[]
    expect(list.length).toBe(1)
})