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
    const post = (path: string, body: unknown) =>
        mod.router.handle(
            new Request(`http://localhost${path}`, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(body),
            }),
        )

    test('test notifications arrive and are counted', async () => {
        const res = await post('/api/test-tools/notifications?user_id=tools-2', {
            event_type: 'quiz', course_id: 'course-101', count: 3,
        })
        expect(await res.json()).toEqual({ sent: 3, delivered: 3 })
    })

    test('muted test notifications are not delivered', async () => {
        await mod.router.handle(
            new Request('http://localhost/api/notifications/unsubscribe?user_id=tools-3', {
                method: 'PATCH',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ course_id: 'course-101', event_type: ['quiz'] }),
            }),
        )
        const res = await post('/api/test-tools/notifications?user_id=tools-3', {
            event_type: 'quiz', course_id: 'course-101',
        })
        expect(await res.json()).toEqual({ sent: 1, delivered: 0 })
    })
})