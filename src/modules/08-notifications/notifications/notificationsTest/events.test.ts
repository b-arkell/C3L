import { expect, test } from 'bun:test'
import mod from '../../index'
import { db } from '../../db/database'
import { courseMembers, setCourseSource } from '../courses'

// Fake Module 2 data so tests don't need the server running
setCourseSource(async () => [
  { id: 'course-123', code: 'TEST123', instructorId: null, enrollments: ['user_test'] },
  { id: 'course-store-1', code: 'STORE1', instructorId: 'inst-1', enrollments: ['user_test', 'user_2'] },
])

// Sends a POST to the events route, like the curl command did
const postEvent = (body: unknown) =>
  mod.router.handle(
    new Request('http://localhost/api/notifications/events', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    }),
  )

test('accepts a valid event with 204', async () => {
  const res = await postEvent({
    event_type: 'quiz',
    course_id: 'course-123',
    content: { subject: 'Quiz 3 posted', message: 'Due Friday.' },
  })
  expect(res.status).toBe(204)
})

test('rejects an unknown event type', async () => {
  const res = await postEvent({
    event_type: 'banana',
    course_id: 'course-123',
    content: { subject: 'Hi', message: 'Hello' },
  })
  expect(res.status).toBe(400)
})

test('rejects a body missing content', async () => {
  const res = await postEvent({ event_type: 'quiz', course_id: 'course-123' })
  expect(res.status).toBe(400)
})

test('rejects a subject longer than 50 characters', async() => {
  const res = await postEvent({
    event_type: 'quiz',
    course_id: 'course-123',
    content: { subject: 'x'.repeat(51), message: 'Hello'},
  })
  expect(res.status).toBe(400)
})

test('rejects a grade event without user_ids', async () => {
  const res = await postEvent({
    event_type: 'grade',
    course_id: 'course-123',
    content: {subject: 'A2 graded', message: 'your grade is posted.'},
  })
  expect(res.status).toBe(400)
  expect(await res.json()).toEqual({error: 'user_ids is required for grade events'})
})

test('stores a valid event with one recipient row per user', async () => {
  const res = await postEvent({
    event_type: 'quiz',
    course_id: 'course-store-1',
    content: { subject: 'Quiz 4 posted', message: 'Due Monday.' },
  })
  expect(res.status).toBe(204)

  const stored = db
    .query('SELECT notification_id FROM notifications WHERE course_id = ?')
    .all('course-store-1') as { notification_id: string }[]
  expect(stored.length).toBe(1)

  const recipients = db
    .query('SELECT user_id FROM notification_recipients WHERE notification_id = ?')
    .all(stored[0].notification_id)
  expect(recipients.length).toBe((await courseMembers('course-store-1')).length)
})
