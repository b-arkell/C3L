// TEST TOOLS: helpers behind the "Test tools" drawer on the front page.
// Not part of the spec. Remove this folder (and its .use in index.ts) before a real release.
import { Elysia, t } from 'elysia'
import { auth } from '../auth'
import { createConversation, sendMessage } from '../messages/service'
import { EVENT_TYPES, type EventType } from '../notifications/eventTypes'
import { removeMutedUsers } from '../notifications/muteFilter'
import { storeNotification } from '../notifications/storeNotification'

const CLASSMATE = 'demo-classmate' // fake second user, since Module 1 has no shared test users

// Default text for each type when the caller doesn't give a subject/message
const SAMPLES: Record<EventType, [string, string]> = {
    grade: ['Assignment 2 graded', 'Your grade for Assignment 2 is posted.'],
    quiz: ['Quiz 3 opens tomorrow', 'Quiz 3 opens at 9am and closes Friday.'],
    discussion: ['New reply in Week 5 thread', 'Someone replied to your post.'],
    assignment: ['Assignment 4 posted', 'Assignment 4 is due in two weeks.'],
    announcement: ['Class cancelled Friday', 'No lecture this Friday.'],
    content: ['New lecture notes', 'Week 6 slides have been uploaded.'],
}

export const testToolRoutes = new Elysia()
    .use(auth)
    // Opens (or reuses) a 1:1 chat with the fake classmate and posts a message from them
    .post('/api/test-tools/classmate-message', ({ user, set }) => {
        const chat = createConversation(CLASSMATE, undefined, [user.user_id])
        if (chat.status === 'self_conversation') {
            set.status = 400
            return { error: 'Cannot message yourself' }
        }
        const sent = sendMessage(
            chat.conversationId,
            CLASSMATE,
            `Hey! Did you finish the lab? (${new Date().toLocaleTimeString()})`,
        )
        if (sent.status !== 'success') {
            set.status = 500
            return { error: sent.status }
        }
        set.status = 201
        return { conversation_id: chat.conversationId }
    })
    // Sends the signed-in user 1-20 notifications of one type for one course.
    // Uses the same mute filter and storage as the real events route, so mutes still apply.
    .post(
        '/api/test-tools/notifications',
        ({ body, user }) => {
            const count = body.count ?? 1
            const [sampleSubject, sampleMessage] = SAMPLES[body.event_type]
            let delivered = 0

            for (let i = 1; i <= count; i++) {
                const suffix = count > 1 ? ` (#${i})` : ''
                // keep the numbered subject inside the 50-character limit
                const subject = (body.subject ?? sampleSubject).slice(0, 50 - suffix.length) + suffix
                const recipients = removeMutedUsers([user.user_id], body.course_id, body.event_type)
                const stored = storeNotification(
                    {
                        event_type: body.event_type,
                        course_id: body.course_id,
                        content: { subject, message: body.message ?? sampleMessage },
                    },
                    recipients,
                )
                if (stored) delivered++
            }

            return { sent: count, delivered }
        },
        {
            body: t.Object({
                event_type: t.UnionEnum(EVENT_TYPES),
                course_id: t.String({ minLength: 1 }),
                count: t.Optional(t.Number({ minimum: 1, maximum: 20 })),
                subject: t.Optional(t.String({ minLength: 1, maxLength: 50 })),
                message: t.Optional(t.String({ minLength: 1, maxLength: 280 })),
            }),
        },
    )