import { Elysia } from 'elysia'
import { defineModule, moduleBase } from '../../core/defineModule'
import { getCurrentUser } from './auth'
import { landingPage } from './landingPage'
import { messageRoutes } from './messages/routes'
import { enrolledCourses } from './notifications/courses'
import { notificationRoutes } from './notifications/routes'
import { testToolRoutes } from './testTools/routes'

const base = moduleBase(import.meta.dir)

export default defineModule({
  name: 'Module 8: Notifications & Messaging',
  description: 'Announcements, notifications, direct messages',

  router: new Elysia()
    // Front page: sign-in prompt when signed out, notifications home when signed in
    .get('/', async ({ request }) => {
        const user = await getCurrentUser(request)
        return landingPage(base, user, user ? await enrolledCourses(user.user_id) : [])
    })
    // The API spec file
    .get(
      '/openapi.yaml',
      () =>
        new Response(Bun.file(`${import.meta.dir}/openapi.yaml`), {
          headers: { 'Content-Type': 'application/yaml' },
        }),
    )
    // Interactive API docs
    .get(
      '/docs',
      () => `
        <link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css">
        <div id="swagger"></div>
        <script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
        <script>SwaggerUIBundle({ url: '${base}/openapi.yaml', dom_id: '#swagger' })</script>
      `,
    )
    .use(notificationRoutes)
    .use(messageRoutes)
    .use(testToolRoutes), // TEST TOOLS: remove with the testTools/ folder
})
