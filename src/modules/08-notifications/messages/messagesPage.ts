// FR-19c: Direct messaging HTML page
// Same header and dark / gold colours as the inbox, preferences and front pages.
import { bellWidget } from '../notifications/bellWidget'

const BASE = '/08-notifications'

export function messagesPage(userId: string): string {
    return `<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Messages</title>
<style>
  :root { --gold: #bd8f4d; --dark: #262626; --panel: #2f2f2f; --light: #ececea; }
  * { box-sizing: border-box; }
  body { margin: 0; min-height: 100vh; display: flex; flex-direction: column;
         background: var(--dark); color: var(--gold); font-family: system-ui, sans-serif; }
  body > header { display: flex; align-items: center; gap: 14px; background: var(--light);
           padding: 8px 20px; border-bottom: 2px solid #bbb; color: #222; }
  body > header img { height: 36px; display: block; }
  body > header .right { margin-left: auto; display: flex; align-items: center; gap: 14px; }
  body > header button, body > header a.icon { background: none; border: 0; padding: 4px; cursor: pointer; color: #222; display: flex; }
  main { flex: 1; width: 100%; max-width: 1100px; margin: 0 auto; padding: 32px 24px 0; }
  h1 { font-weight: 500; font-size: 1.4rem; margin: 0 0 20px; }
  footer { max-width: 1100px; width: 100%; margin: 0 auto; padding: 16px 24px 28px; }
  footer a { color: var(--gold); margin-right: 16px; font-size: 0.85rem; }

  .dm-layout { display: grid; grid-template-columns: 260px minmax(0, 1fr); min-height: 65vh;
               border: 1px solid #444; border-radius: 8px; overflow: hidden; background: var(--panel); }
  .dm-sidebar { border-right: 1px solid #444; }
  .dm-sidebar h2 { margin: 0; padding: 16px 18px; font-size: 1rem; font-weight: 500; border-bottom: 1px solid #444; }
  .dm-conversations { display: flex; flex-direction: column; }
  .dm-conversation { width: 100%; display: flex; align-items: center; justify-content: space-between; gap: 8px;
                     padding: 13px 18px; border: 0; border-left: 3px solid transparent; background: transparent;
                     color: #ddd; text-align: left; cursor: pointer; font: inherit; }
  .dm-conversation:hover { background: #383838; }
  .dm-conversation[aria-current="true"] { background: #383838; border-left-color: var(--gold); color: var(--gold); }
  .dm-conversation-name { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
  .dm-unread { width: 9px; height: 9px; flex: 0 0 9px; border-radius: 50%; background: var(--gold); }
  .dm-main { display: flex; flex-direction: column; min-width: 0; background: var(--dark); }
  .dm-heading { padding: 16px 20px; font-size: 1.05rem; font-weight: 500; border-bottom: 1px solid #444;
                background: var(--panel); }
  .dm-messages { display: flex; flex: 1; flex-direction: column; gap: 10px; padding: 20px;
                 overflow-y: auto; max-height: 60vh; min-height: 300px; color: #ccc; }
  .dm-message { max-width: min(75%, 600px); padding: 10px 14px; border-radius: 14px; background: #3a3a3a;
                color: #eee; overflow-wrap: anywhere; align-self: flex-start; }
  .dm-message.mine { align-self: flex-end; background: var(--gold); color: var(--dark); }
  .dm-sender { display: block; font-size: 0.72rem; font-weight: 600; margin-bottom: 4px; opacity: 0.75; }
  .dm-compose { display: flex; gap: 10px; align-items: flex-end; padding: 14px; border-top: 1px solid #444;
                background: var(--panel); }
  .dm-compose textarea { width: 100%; min-height: 48px; max-height: 160px; resize: vertical; padding: 10px 12px;
                         border-radius: 6px; border: 1px solid #555; background: #1e1e1e; color: #eee; font: inherit; }
  .dm-compose button { border: 0; border-radius: 4px; background: var(--gold); color: var(--dark);
                       font: inherit; font-weight: 600; padding: 11px 20px; cursor: pointer; }
  .dm-compose button:disabled { opacity: 0.5; cursor: not-allowed; }
  .dm-notice { padding: 12px 18px; color: #bbb; }
  .dm-new { border-bottom: 1px solid #444; padding: 12px 18px; }
  .dm-new summary { cursor: pointer; font-weight: 600; }
  .dm-new form { display: grid; gap: 10px; margin-top: 10px; }
  .dm-new select, .dm-new input[type="text"] { width: 100%; padding: 7px 8px; border-radius: 4px;
                  border: 1px solid #555; background: #1e1e1e; color: #eee; font: inherit; }
  .dm-new .people { display: grid; gap: 6px; max-height: 180px; overflow: auto; color: #ddd; font-size: 0.9rem; }
  .dm-new .people label { display: flex; gap: 8px; align-items: center; }
  .dm-new button { border: 0; border-radius: 4px; background: var(--gold); color: var(--dark);
                   font: inherit; font-weight: 600; padding: 8px 14px; cursor: pointer; }
  .dm-new .status { font-size: 0.85rem; color: #bbb; }
  .dm-error { color: #ffb9b9; }
  @media (max-width: 650px) {
    .dm-layout { grid-template-columns: 1fr; }
    .dm-sidebar { border-right: 0; border-bottom: 1px solid #444; }
    .dm-conversations { max-height: 200px; overflow: auto; }
  }
</style>
</head>
<body>
<header>
  <a href="${BASE}"><img src="${BASE}/assets/logo.png" alt="C3L"></a>
  <div class="right">
    ${bellWidget(BASE)}
    <a class="icon" href="${BASE}/preferences" aria-label="Notification settings" title="Notification settings">
      <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.830-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>
    </a>
  </div>
</header>
<main>
  <h1>Messages</h1>
  <section class="dm-layout" aria-label="Direct messages">
    <aside class="dm-sidebar" aria-label="Conversations">
      <h2>Conversations</h2>
      <details class="dm-new" id="dm-new">
        <summary>+ New chat</summary>
        <form id="dm-new-form">
          <select id="dm-new-course" aria-label="Course"><option value="">Loading your courses...</option></select>
          <div class="people" id="dm-new-people"></div>
          <input type="text" id="dm-new-name" maxlength="50" placeholder="Group name (needed for 2+ people)" aria-label="Group name">
          <button type="submit">Start chat</button>
          <span class="status" id="dm-new-status"></span>
        </form>
      </details>
      <div id="dm-conversations" class="dm-conversations"><p class="dm-notice">Loading conversations...</p></div>
    </aside>
    <section class="dm-main" aria-label="Selected conversation">
      <header id="dm-heading" class="dm-heading">Select a conversation</header>
      <div id="dm-messages" class="dm-messages" role="log" aria-live="polite">
        <p>Select a conversation on the left to view its messages.</p>
      </div>
      <form id="dm-compose" class="dm-compose">
        <textarea id="dm-input" maxlength="280" required placeholder="Type a message (up to 280 characters)..." aria-label="Message" disabled></textarea>
        <button id="dm-send" type="submit" disabled>Send</button>
      </form>
    </section>
  </section>
</main>
<footer>
  <a href="${BASE}">Notifications home</a>
  <a href="/">Site home</a>
</footer>
<script>
(() => {
  const ME = ${JSON.stringify(userId).replace(/</g, '\\u003c')};
  const listElement = document.getElementById('dm-conversations');
  const heading = document.getElementById('dm-heading');
  const messagesElement = document.getElementById('dm-messages');
  const form = document.getElementById('dm-compose');
  const input = document.getElementById('dm-input');
  const sendButton = document.getElementById('dm-send');
  let conversations = [];
  let activeId = null;
  let activeRequest = 0;

  function showMessage(text, isError = false) {
    messagesElement.replaceChildren();
    const p = document.createElement('p');
    p.textContent = text;
    if (isError) p.className = 'dm-error';
    messagesElement.appendChild(p);
  }

  async function requestJson(url, options) {
    const response = await fetch(url, options);
    if (!response.ok) {
      throw new Error('Request failed (' + response.status + ')');
    }
    return response.json();
  }

  // Names come from Module 1 (any signed-in user can look up one person).
  // Each id is looked up once and remembered; falls back to the id.
  const nameCache = new Map();
  function displayName(userId) {
    if (!nameCache.has(userId)) {
      nameCache.set(userId, requestJson('/01-identity-users/api/users/' + encodeURIComponent(userId))
        .then(body => body.user?.name || body.name || userId)
        .catch(() => userId));
    }
    return nameCache.get(userId);
  }
  const knownNames = new Map(); // filled in as lookups finish, so rendering stays simple

  async function loadNames(userIds) {
    const missing = [...new Set(userIds)].filter(id => id && id !== ME && !knownNames.has(id));
    const names = await Promise.all(missing.map(displayName));
    missing.forEach((id, i) => knownNames.set(id, names[i]));
  }

  function otherMembers(conversation) {
    return (conversation.member_ids || '').split(',').filter(id => id && id !== ME);
  }

  function conversationLabel(conversation) {
    // Group chats have a name. 1:1 chats don't, so show the other person's name instead.
    if (conversation.name) return conversation.name;
    const others = otherMembers(conversation).map(id => knownNames.get(id) || id);
    return others.length ? others.join(', ') : 'Direct conversation ' + conversation.id.slice(0, 8);
  }

  function renderConversations() {
    listElement.replaceChildren();
    if (!conversations.length) {
      const p = document.createElement('p');
      p.className = 'dm-notice';
      p.textContent = 'No conversations yet.';
      listElement.appendChild(p);
      return;
    }
    for (const conversation of conversations) {
      const button = document.createElement('button');
      button.type = 'button';
      button.className = 'dm-conversation';
      button.setAttribute('aria-current', String(conversation.id === activeId));
      const name = document.createElement('span');
      name.className = 'dm-conversation-name';
      name.textContent = conversationLabel(conversation);
      button.appendChild(name);
      if (conversation.has_unread === 1) {
        const indicator = document.createElement('span');
        indicator.className = 'dm-unread';
        indicator.title = 'Unread messages';
        indicator.setAttribute('aria-label', 'Unread messages');
        button.appendChild(indicator);
      }
      button.addEventListener('click', () => openConversation(conversation.id));
      listElement.appendChild(button);
    }
  }

  async function refreshConversations() {
    conversations = await requestJson('/08-notifications/api/me/conversations');
    await loadNames(conversations.flatMap(otherMembers));
    renderConversations();
  }

  async function renderMessages(messages) {
    await loadNames(messages.map(m => m.sender_id));
    messagesElement.replaceChildren();
    if (!messages.length) {
      showMessage('No messages yet. Start the conversation!');
      return;
    }
    // The API returns newest first; display oldest first.
    for (const message of [...messages].reverse()) {
      const bubble = document.createElement('div');
      bubble.className = 'dm-message' + (message.sender_id === ME ? ' mine' : '');
      const sender = document.createElement('span');
      sender.className = 'dm-sender';
      sender.textContent = message.sender_id === ME ? 'You' : (knownNames.get(message.sender_id) || message.sender_id);
      const body = document.createElement('span');
      body.textContent = message.body;
      bubble.append(sender, body);
      messagesElement.appendChild(bubble);
    }
    messagesElement.scrollTop = messagesElement.scrollHeight;
  }

  async function openConversation(id) {
    activeId = id;
    const requestId = ++activeRequest;
    const selected = conversations.find(c => c.id === id);
    heading.textContent = selected ? conversationLabel(selected) : 'Conversation';
    input.disabled = false;
    sendButton.disabled = false;
    renderConversations();
    showMessage('Loading messages...');
    try {
      const messages = await requestJson('/08-notifications/api/me/conversations/' + encodeURIComponent(id));
      if (requestId !== activeRequest) return;
      await renderMessages(messages);
      await requestJson('/08-notifications/api/me/conversations/' + encodeURIComponent(id) + '/read', { method: 'PATCH' });
      if (requestId !== activeRequest) return;
      await refreshConversations();
    } catch (error) {
      if (requestId === activeRequest) showMessage('Could not open conversation: ' + error.message, true);
    }
  }

  form.addEventListener('submit', async event => {
    event.preventDefault();
    const text = input.value.trim();
    if (!activeId || !text || text.length > 280) return;
    const conversationId = activeId;
    sendButton.disabled = true;
    try {
      await requestJson('/08-notifications/api/directMessage/' + encodeURIComponent(conversationId), {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message: text })
      });
      input.value = '';
      if (activeId === conversationId) await openConversation(conversationId);
      else await refreshConversations();
    } catch (error) {
      showMessage('Could not send message: ' + error.message, true);
    } finally {
      sendButton.disabled = !activeId;
    }
  });

  // ---- New chat: pick a course, tick classmates (from Module 2), create the chat ----
  const newBox = document.getElementById('dm-new');
  const newForm = document.getElementById('dm-new-form');
  const courseSelect = document.getElementById('dm-new-course');
  const peopleBox = document.getElementById('dm-new-people');
  const groupName = document.getElementById('dm-new-name');
  const newStatus = document.getElementById('dm-new-status');
  let coursesLoaded = false;

  async function loadCourses() {
    coursesLoaded = true;
    try {
      // My courses (Module 8 already asks Module 2 for these) + their codes/titles from Module 2
      const mine = await requestJson('/08-notifications/api/users/me/notificationPreferences');
      const all = await requestJson('/02-courses/api/courses').then(b => b.courses).catch(() => []);
      courseSelect.replaceChildren(new Option(mine.length ? 'Choose a course' : 'You are not in any courses', ''));
      for (const { course_id } of mine) {
        const course = all.find(c => c.id === course_id);
        courseSelect.appendChild(new Option(course ? course.code + ' - ' + course.title : course_id, course_id));
      }
    } catch (error) {
      newStatus.textContent = 'Could not load courses: ' + error.message;
    }
  }

  async function loadPeople() {
    peopleBox.replaceChildren();
    newStatus.textContent = '';
    if (!courseSelect.value) return;
    newStatus.textContent = 'Loading classmates...';
    try {
      const ids = await requestJson('/08-notifications/api/courses/' + encodeURIComponent(courseSelect.value) + '/members');
      const names = await Promise.all(ids.map(displayName));
      ids.forEach((id, i) => {
        const label = document.createElement('label');
        const box = document.createElement('input');
        box.type = 'checkbox';
        box.value = id;
        label.append(box, document.createTextNode(names[i]));
        peopleBox.appendChild(label);
      });
      newStatus.textContent = ids.length ? '' : 'Nobody else is in this course yet.';
    } catch (error) {
      newStatus.textContent = 'Could not load classmates: ' + error.message;
    }
  }

  newBox.addEventListener('toggle', () => { if (newBox.open && !coursesLoaded) loadCourses(); });
  courseSelect.addEventListener('change', loadPeople);

  newForm.addEventListener('submit', async event => {
    event.preventDefault();
    const picked = [...peopleBox.querySelectorAll('input:checked')].map(box => box.value);
    const name = groupName.value.trim();
    if (!picked.length) { newStatus.textContent = 'Tick at least one person.'; return; }
    if (picked.length > 1 && !name) { newStatus.textContent = 'Give the group a name.'; return; }
    try {
      const result = await requestJson('/08-notifications/api/directMessageCreation', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ recipients_emails: picked, ...(picked.length > 1 ? { group_name: name } : {}) })
      });
      newForm.reset();
      peopleBox.replaceChildren();
      newStatus.textContent = '';
      newBox.open = false;
      await refreshConversations();
      await openConversation(result.conversation_id);
    } catch (error) {
      newStatus.textContent = 'Could not start chat: ' + error.message;
    }
  });

  refreshConversations().catch(error => {
    listElement.textContent = 'Could not load conversations: ' + error.message;
  });
})();
</script>
</body>
</html>`
}