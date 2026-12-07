// TEST TOOLS: helpers behind the "Test tools" drawer on the front page.
// Not part of the spec. Remove this folder (and its .use in index.ts) before a real release.
import { Elysia } from 'elysia'
import { auth } from '../auth'
import { createConversation, sendMessage } from '../messages/service'

const CLASSMATE = 'demo-classmate' // fake second user, since Module 1 has no shared test users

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