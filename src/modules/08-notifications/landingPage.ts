// Module 8 front page: a notifications home for the signed-in user.
// Signed out: sign in / create account (through Module 1).
// Signed in: Inbox, Preferences and Messages cards, recent notifications,
// and a "Post to a course" panel for instructors and admins.
import { escapeHtml } from '../../core/pages'
import type { CurrentUser } from './auth'
import { bellWidget } from './notifications/bellWidget'
import { EVENT_TYPES } from './notifications/eventTypes'

const IDENTITY = '/01-identity-users'
const CAN_POST = ['instructor', 'admin'] // spec: only instructors/admins (or other modules) send events

// Same dark / gold / light colours as the preferences and inbox pages
function shell(base: string, headerRight: string, body: string): string {
    return `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Notifications &amp; Messaging</title>
<style>
  :root { --gold: #bd8f4d; --dark: #262626; --panel: #2f2f2f; --light: #ececea; }
  * { box-sizing: border-box; }
  body { margin: 0; min-height: 100vh; display: flex; flex-direction: column;
         background: var(--dark); color: var(--gold); font-family: system-ui, sans-serif; }
  header { display: flex; align-items: center; gap: 14px; background: var(--light);
           padding: 8px 20px; border-bottom: 2px solid #bbb; color: #222; }
  header img { height: 36px; display: block; }
  header .right { margin-left: auto; display: flex; align-items: center; gap: 14px; }
  header button, header a.icon { background: none; border: 0; padding: 4px; cursor: pointer;
                                  color: #222; font: inherit; display: flex; }
  main { flex: 1; width: 100%; max-width: 960px; margin: 0 auto; padding: 36px 24px; }
  h1 { font-weight: 500; font-size: 1.5rem; margin: 0 0 24px; }
  h2 { font-weight: 500; font-size: 1.1rem; margin: 32px 0 12px; }
  a { color: var(--gold); }
  .btn { background: var(--gold); color: var(--dark); border: 0; border-radius: 4px;
         padding: 9px 20px; font: inherit; font-weight: 600; cursor: pointer; }
  .btn.secondary { background: none; color: var(--gold); border: 1px solid var(--gold); }
  .btn:disabled { opacity: 0.5; cursor: default; }
  .status { font-size: 0.85rem; min-height: 1.2em; }
  input, select, textarea { width: 100%; padding: 8px 10px; border-radius: 4px; border: 1px solid #555;
                            background: #1e1e1e; color: #eee; font: inherit; }
  label { display: block; font-size: 0.8rem; margin-bottom: 4px; }
  footer { display: flex; flex-wrap: wrap; gap: 16px; padding: 16px 24px 28px;
           max-width: 960px; width: 100%; margin: 0 auto; font-size: 0.85rem; }
</style>
</head>
<body>
<header>
  <a href="${base}"><img src="${base}/assets/logo.png" alt="C3L"></a>
  <div class="right">${headerRight}</div>
</header>
${body}
</body>
</html>`
}

function signedOutPage(base: string): string {
    return shell(
        base,
        '',
        `<style>
  .auth { max-width: 360px; margin: 8vh auto 0; background: var(--panel); border-radius: 8px;
          padding: 28px; display: grid; gap: 14px; }
  .auth h1 { margin: 0; text-align: center; }
  .auth p { margin: 0; text-align: center; color: #ccc; font-size: 0.9rem; }
  .row { display: flex; gap: 10px; }
  .row .btn { flex: 1; }
</style>
<main>
  <form class="auth" id="auth">
    <h1>Notifications</h1>
    <p>Sign in to see your notifications and messages.</p>
    <div><label for="name">Name (new accounts only)</label><input id="name" autocomplete="name"></div>
    <div><label for="email">Email</label><input id="email" type="email" required autocomplete="email"></div>
    <div><label for="password">Password</label>
      <input id="password" type="password" required minlength="8" autocomplete="current-password"></div>
    <div class="row">
      <button class="btn" type="submit" data-action="sign-in">Sign in</button>
      <button class="btn secondary" type="submit" data-action="sign-up">Create account</button>
    </div>
    <p class="status" id="status"></p>
  </form>
</main>
<script>
  const form = document.getElementById('auth')
  const status = document.getElementById('status')

  // Both buttons go through Module 1, which sets the login cookie on success
  form.addEventListener('submit', async (event) => {
    event.preventDefault()
    const signUp = event.submitter.dataset.action === 'sign-up'
    const email = document.getElementById('email').value
    const password = document.getElementById('password').value
    const name = document.getElementById('name').value.trim() || email.split('@')[0]
    status.textContent = signUp ? 'Creating account...' : 'Signing in...'

    const res = await fetch('${IDENTITY}/api/auth/' + (signUp ? 'sign-up' : 'sign-in') + '/email', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(signUp ? { name, email, password } : { email, password }),
    })
    if (res.ok) {
      location.reload()
    } else {
      const body = await res.json().catch(() => ({}))
      status.textContent = body.message ?? body.error ?? 'That did not work (' + res.status + ').'
    }
  })
</script>`,
    )
}

// "Post to a course": only rendered for instructors and admins
function postPanel(courses: string[]): string {
    const courseOptions = courses
        .map((c) => `<option value="${escapeHtml(c)}">${escapeHtml(c)}</option>`)
        .join('')
    const typeOptions = EVENT_TYPES.map(
        (t) => `<option value="${t}"${t === 'announcement' ? ' selected' : ''}>${t}</option>`,
    ).join('')

    return `<h2>Post to a course</h2>
<form class="panel post" id="post">
  <div><label for="course">Course</label><select id="course">${courseOptions}</select></div>
  <div><label for="type">Type</label><select id="type">${typeOptions}</select></div>
  <div class="wide"><label for="recipients">Recipients (user IDs, comma separated; blank = whole course; required for grades)</label>
    <input id="recipients" placeholder="e.g. user_2, user_3"></div>
  <div class="wide"><label for="subject">Subject</label><input id="subject" maxlength="50" required></div>
  <div class="wide"><label for="body">Message</label><textarea id="body" rows="3" maxlength="280" required></textarea></div>
  <label class="check"><input type="checkbox" id="copy" checked> Send me a copy</label>
  <div class="actions"><span class="status" id="post-status"></span><button class="btn" type="submit">Post</button></div>
</form>`
}

function signedInPage(base: string, user: CurrentUser, courses: string[]): string {
    const canPost = CAN_POST.includes(user.role)
    const courseOptions = courses
        .map((c) => `<option value="${escapeHtml(c)}">${escapeHtml(c)}</option>`)
        .join('')
    const typeOptions = EVENT_TYPES.map((t) => `<option value="${t}">${t}</option>`).join('')

    return shell(
        base,
        `<span id="greeting">${escapeHtml(user.role)}</span>
     ${bellWidget(base)}
     <a class="icon" href="${base}/preferences" aria-label="Notification settings" title="Notification settings">
       <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>
     </a>
     <button type="button" id="sign-out">Sign out</button>`,
        `<style>
  .cards { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 16px; }
  .card { position: relative; display: block; background: var(--panel); border: 1px solid #444;
          border-radius: 8px; padding: 20px; text-decoration: none; color: var(--gold); }
  .card:hover { border-color: var(--gold); }
  .card strong { display: block; font-size: 1.15rem; margin-bottom: 6px; }
  .card span { color: #bbb; font-size: 0.85rem; }
  .badge { position: absolute; top: 14px; right: 14px; background: var(--gold); color: var(--dark);
           border-radius: 999px; padding: 2px 9px; font-size: 0.75rem; font-weight: 700; }
  .badge[hidden] { display: none; }
  .panel { background: var(--panel); border: 1px solid #444; border-radius: 8px; padding: 16px 20px; }
  .recent .item { padding: 10px 0; border-bottom: 1px solid #444; }
  .recent .item:last-child { border-bottom: 0; }
  .recent .item.unread .subject { font-weight: 700; }
  .recent .meta { color: #999; font-size: 0.75rem; margin-top: 3px; }
  .recent .empty { color: #bbb; }
  .post { display: grid; grid-template-columns: 1fr 1fr; gap: 12px; }
  .post .wide, .post .actions { grid-column: 1 / -1; }
  .post .check { display: flex; align-items: center; gap: 8px; font-size: 0.85rem; }
  .post .check input { width: auto; }
  .post .actions { display: flex; align-items: center; justify-content: flex-end; gap: 12px; }
  details summary { cursor: pointer; }
  details .panel { margin-top: 10px; display: grid; gap: 12px; }
  .tool { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; }
  .tool select { width: auto; }
  .tool input { width: auto; flex: 1; min-width: 160px; }
</style>
<main>
  <h1>Notifications &amp; Messaging</h1>

  <div class="cards">
    <a class="card" href="${base}/inbox"><strong>Inbox</strong><span>Course notifications</span>
      <b class="badge" id="unread-notifications" hidden></b></a>
    <a class="card" href="${base}/preferences"><strong>Preferences</strong><span>Choose what you hear about</span></a>
    <a class="card" href="${base}/messages"><strong>Messages</strong><span>Direct and group chats</span>
      <b class="badge" id="unread-chats" hidden></b></a>
  </div>

  <h2>Recent notifications <a href="${base}/inbox" style="font-size:0.8rem; margin-left:8px">View all</a></h2>
  <div class="panel recent" id="recent"><p class="empty">Loading...</p></div>

  ${canPost ? postPanel(courses) : ''}
</main>
<footer>
  <a href="/">Site home</a>
  <a href="${base}/docs">API docs</a>
  <details>
    <summary>Test tools</summary>
    <div class="panel">
      <div class="tool">
        <select id="tool-type" aria-label="Notification type">${typeOptions}</select>
        <select id="tool-course" aria-label="Course">${courseOptions}</select>
        <button class="btn secondary" type="button" id="notify-me">Send me a notification</button>
        <button class="btn secondary" type="button" id="notify-all-types">Send one of each type</button>
      </div>
      <div class="tool">
        <input id="tool-subject" placeholder="Subject" maxlength="50" aria-label="Subject">
        <input id="tool-message" placeholder="Message" maxlength="280" aria-label="Message">
        <button class="btn secondary" type="button" id="notify-custom">Send custom</button>
      </div>
      <div class="tool">
        <button class="btn secondary" type="button" id="notify-burst">Send 10 at once</button>
        <button class="btn secondary" type="button" id="notify-long">Send max-length</button>
        <button class="btn secondary" type="button" id="classmate">Get a message from a classmate</button>
      </div>
      <span class="status" id="tools-status"></span>
    </div>
  </details>
</footer>
<script>
  const BASE = '${base}'
  const ME = ${JSON.stringify(user.user_id).replace(/</g, '\\u003c')}

  function setBadge(id, count) {
    const badge = document.getElementById(id)
    badge.textContent = count
    badge.hidden = count === 0
  }

  // Greeting with the user's name from Module 1 (falls back to the role already shown)
  fetch('${IDENTITY}/api/me')
    .then((res) => (res.ok ? res.json() : null))
    .then((body) => { if (body?.user?.name) document.getElementById('greeting').textContent = 'Hi, ' + body.user.name })
    .catch(() => {})

  // Unread badges + the three newest notifications
  async function loadSummary() {
    const recent = document.getElementById('recent')
    try {
      const res = await fetch(BASE + '/api/users/me/notifications?limit=100', { cache: 'no-store' })
      if (!res.ok) throw new Error()
      const notifications = await res.json()
      setBadge('unread-notifications', notifications.filter((n) => n.read_at === null).length)
      recent.innerHTML = ''
      if (notifications.length === 0) {
        recent.innerHTML = '<p class="empty">Nothing yet. New course activity shows up here.</p>'
      }
      for (const n of notifications.slice(0, 3)) {
        const item = document.createElement('div')
        item.className = 'item' + (n.read_at === null ? ' unread' : '')
        const subject = document.createElement('div')
        subject.className = 'subject'
        subject.textContent = n.content.subject
        const meta = document.createElement('div')
        meta.className = 'meta'
        meta.textContent = n.event_type + ' · ' + (n.course_id ?? 'no course') + ' · ' + new Date(n.created_at).toLocaleString()
        item.append(subject, meta)
        recent.appendChild(item)
      }
    } catch {
      recent.innerHTML = '<p class="empty">Could not load notifications.</p>'
    }

    const chats = await fetch(BASE + '/api/me/conversations', { cache: 'no-store' }).catch(() => null)
    if (chats?.ok) setBadge('unread-chats', (await chats.json()).filter((c) => c.has_unread).length)
  }

  document.getElementById('sign-out').addEventListener('click', async () => {
    await fetch('${IDENTITY}/api/auth/sign-out', {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: '{}',
    })
    location.reload()
  })

  // Test tools: a fake classmate sends you a direct message
  document.getElementById('classmate').addEventListener('click', async () => {
    const status = document.getElementById('tools-status')
    const res = await fetch(BASE + '/api/test-tools/classmate-message', { method: 'POST' })
    status.textContent = res.ok ? 'Message received. Check Messages.' : 'Failed (' + res.status + ').'
    loadSummary()
  })

  // Test tools: the server sends to you, applies your mutes, and reports what was delivered
  const toolType = () => document.getElementById('tool-type').value
  const toolCourse = () => document.getElementById('tool-course').value
  const ALL_TYPES = [...document.getElementById('tool-type').options].map((o) => o.value)

  async function sendTest(body) {
    const res = await fetch(BASE + '/api/test-tools/notifications', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ event_type: toolType(), course_id: toolCourse(), ...body }),
    })
    return res.ok ? res.json() : { sent: 0, delivered: 0, failed: true }
  }

  function report(sent, delivered, failed) {
    document.getElementById('tools-status').textContent = failed
      ? 'Send failed.'
      : delivered + ' of ' + sent + ' delivered' + (delivered < sent ? ' (the rest are muted).' : '.')
    loadSummary()
  }

  async function runTool(body) {
    const r = await sendTest(body)
    report(r.sent, r.delivered, r.failed)
  }

  document.getElementById('notify-me').addEventListener('click', () => runTool({}))
  document.getElementById('notify-burst').addEventListener('click', () => runTool({ count: 10 }))
  document.getElementById('notify-long').addEventListener('click', () =>
    runTool({
      subject: 'Max-length subject test '.padEnd(50, '.'),
      message: 'Max-length message test. '.repeat(12).slice(0, 280),
    }))
  document.getElementById('notify-custom').addEventListener('click', () => {
    const subject = document.getElementById('tool-subject').value.trim()
    const message = document.getElementById('tool-message').value.trim()
    if (!subject || !message) {
      document.getElementById('tools-status').textContent = 'Enter a subject and a message.'
      return
    }
    runTool({ subject, message })
  })
  document.getElementById('notify-all-types').addEventListener('click', async () => {
    let sent = 0
    let delivered = 0
    let failed = false
    for (const type of ALL_TYPES) {
      const r = await sendTest({ event_type: type })
      sent += r.sent
      delivered += r.delivered
      failed = failed || Boolean(r.failed)
    }
    report(sent, delivered, failed)
  })

  // Post to a course (instructors/admins): the same events API other modules call
  const post = document.getElementById('post')
  if (post) {
    function sendEvent(userIds) {
      return fetch(BASE + '/api/notifications/events', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          event_type: document.getElementById('type').value,
          course_id: document.getElementById('course').value,
          ...(userIds ? { user_ids: userIds } : {}),
          content: {
            subject: document.getElementById('subject').value,
            message: document.getElementById('body').value,
          },
        }),
      })
    }

    post.addEventListener('submit', async (event) => {
      event.preventDefault()
      const status = document.getElementById('post-status')
      const copy = document.getElementById('copy').checked
      const recipients = document.getElementById('recipients').value
        .split(',').map((id) => id.trim()).filter(Boolean)

      // Named recipients: one event (plus me if copying). Blank: whole course, then a copy to me.
      const res = recipients.length > 0
        ? await sendEvent(copy && !recipients.includes(ME) ? [...recipients, ME] : recipients)
        : await sendEvent(null)
      if (res.ok && recipients.length === 0 && copy) await sendEvent([ME])

      if (res.ok) {
        status.textContent = 'Posted.'
        post.reset()
      } else {
        const body = await res.json().catch(() => ({}))
        status.textContent = body.error ?? 'Post failed (' + res.status + ').'
      }
      loadSummary()
    })
  }

  loadSummary()

  // Coming back with the Back button shows a cached copy of this page, so the
  // unread badges would be stale. Reload them whenever the page is shown again.
  window.addEventListener('pageshow', (event) => { if (event.persisted) loadSummary() })
  document.addEventListener('visibilitychange', () => { if (!document.hidden) loadSummary() })
</script>`,
    )
}

export function landingPage(base: string, user: CurrentUser | null, courses: string[]): string {
    return user ? signedInPage(base, user, courses) : signedOutPage(base)
}