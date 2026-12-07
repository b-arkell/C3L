// index.test.ts
// Very small tests for module 2. Bun has a built-in test runner so we don't
// need jest or anything - just import test and expect from 'bun:test'.
//
// `mod.router.handle(...)` runs the router as if a real request came in, so we
// can check status codes and the HTML that comes back.

import { expect, test } from 'bun:test'
import mod from './index'

import { beforeEach } from 'bun:test'
import { db } from './db/database'

// SQLite persists to disk, unlike the old in-memory array. Without this reset,
// test 1's archive call pollutes test 14's expectations.
beforeEach(() => {
    db.exec('DELETE FROM waitlist; DELETE FROM enrollments; DELETE FROM courses;')

    db.prepare(`
    INSERT INTO courses (id, code, title, description, capacity, startDate, section, instructorId, archived)
    VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
  `).run('1', 'PROG2020', 'Advanced Software Development Tools', 'Learning Git, Bun, and web development.', 30, '2026-01-10', 'Section A', null, 0)

    db.prepare(`
    INSERT INTO courses (id, code, title, description, capacity, startDate, section, instructorId, archived)
    VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?)
  `).run('2', 'CSCN72030', 'System Architecture', 'Designing backend systems and APIs.', 35, '2026-01-10', 'Section B', null, 0)
})

// Shortcut so I don't have to write the full Request each time.
// Reminder: inside the tests, routes start at "/" - the /02-courses part is
// added by the main app, so we don't include it here.
const get = (path: string) =>
    mod.router.handle(new Request(`http://localhost${path}`))

test('Module 2 dashboard loads', async () => {
    const response = await get('/')
    expect(response.status).toBe(200)
    // Just check it contains the heading - I don't want to lock the test to
    // the exact HTML in case I change the layout later.
    expect(await response.text()).toContain('Course Management')
})

test('Course catalog loads', async () => {
    const response = await get('/catalog')
    expect(response.status).toBe(200)
    expect(await response.text()).toContain('Course Catalog')
})

test('JSON API works', async () => {
    const response = await get('/api/courses')
    expect(response.status).toBe(200)

    const data = (await response.json()) as {
        courses: Array<{ id: string; code: string; title: string }>
    }
    expect(Array.isArray(data.courses)).toBe(true)
    expect(data.courses.length).toBeGreaterThan(0)
})
// ---- Instructor assignment ----
// Helpers for the assign-instructor tests. The course data lives in memory, so
// these tests use the seeded course '1' and read the result back through the
// JSON API to check the data really changed (not just the page text).

const postForm = (path: string, fields: Record<string, string>) =>
    mod.router.handle(
        new Request(`http://localhost${path}`, {
            method: 'POST',
            body: new URLSearchParams(fields),
        }),
    )

type ApiCourse = { id: string; instructorId: string | null }

const instructorOf = async (id: string) => {
    const data = (await (await get('/api/courses')).json()) as { courses: ApiCourse[] }
    return data.courses.find((c) => c.id === id)?.instructorId
}

test('Edit page shows the instructor picker', async () => {
    const response = await get('/1/edit')
    expect(response.status).toBe(200)
    const html = await response.text()
    expect(html).toContain('name="instructorId"')
    expect(html).toContain('/1/assign-instructor')
    expect(html).toContain('Unassigned')
    expect(html).toContain('Dr. Ada Lovelace')
})

test('Assigning an instructor saves it on the course', async () => {
    const response = await postForm('/1/assign-instructor', { instructorId: 'inst-2' })
    expect(response.status).toBe(200)
    expect(await response.text()).toContain('Instructor Assigned Successfully')
    expect(await instructorOf('1')).toBe('inst-2')

    // the edit page now pre-selects that instructor
    const html = await (await get('/1/edit')).text()
    expect(html).toContain('value="inst-2" selected')
})

test('Choosing "Unassigned" clears the instructor', async () => {
    await postForm('/1/assign-instructor', { instructorId: 'inst-1' })
    expect(await instructorOf('1')).toBe('inst-1')

    const response = await postForm('/1/assign-instructor', { instructorId: '' })
    expect(response.status).toBe(200)
    expect(await instructorOf('1')).toBeNull()
})

test('Assigning an unknown instructor is rejected and changes nothing', async () => {
    await postForm('/1/assign-instructor', { instructorId: 'inst-3' })

    const response = await postForm('/1/assign-instructor', { instructorId: 'nobody' })
    expect(response.status).toBe(400)
    expect(await response.text()).toContain('Instructor not found')
    expect(await instructorOf('1')).toBe('inst-3')
})

test('Assigning an instructor to a missing course returns 404', async () => {
    const response = await postForm('/does-not-exist/assign-instructor', { instructorId: 'inst-1' })
    expect(response.status).toBe(404)
    expect(await response.text()).toContain('Course not found')
})

test('Editing course details does not wipe the assigned instructor', async () => {
    await postForm('/2/assign-instructor', { instructorId: 'inst-1' })

    await postForm('/2/edit', {
        code: 'CSCN72030',
        title: 'System Architecture',
        description: 'Designing backend systems and APIs.',
        capacity: '40',
    })
    expect(await instructorOf('2')).toBe('inst-1')
})

test('Edit page form has every course field, so saving it keeps them', async () => {
    const html = await (await get('/2/edit')).text()
    // only look at the first form (the course form), not the instructor picker
    const courseForm = html.split('</form>')[0] ?? ''

    for (const name of ['code', 'title', 'description', 'capacity', 'startDate', 'section']) {
        expect(courseForm).toContain(`name="${name}"`)
    }

    // Submit the form the way a browser would: send exactly the fields the HTML
    // contains. If an input is missing from the page, it is missing here too,
    // and the course would lose that value.
    const fields: Record<string, string> = {}
    for (const m of courseForm.matchAll(/<input[^>]*name="(\w+)"[^>]*value="([^"]*)"/g)) {
        fields[m[1] as string] = m[2] as string
    }
    const textarea = courseForm.match(/<textarea name="description"[^>]*>([^<]*)<\/textarea>/)
    if (textarea) fields.description = textarea[1] as string

    const response = await postForm('/2/edit', fields)
    expect(response.status).toBe(200)

    const data = (await (await get('/api/courses')).json()) as {
        courses: Array<{ id: string; title: string; description: string }>
    }
    const course = data.courses.find((c) => c.id === '2')
    expect(course?.title).toBe('System Architecture')
    expect(course?.description).toBe('Designing backend systems and APIs.')
})

// ---- Archive ----

// Helper so I don't repeat the API-read boilerplate for every archive test.
const getCourse = async (id: string) => {
    const data = (await (await get('/api/courses')).json()) as {
        courses: Array<{
            id: string
            archived: boolean
            capacity: number
            enrollments: string[]
            waitlist: string[]
        }>
    }
    return data.courses.find((c) => c.id === id)
}

test('Archiving a course sets archived=true', async () => {
    const response = await postForm('/2/archive', {})
    expect(response.status).toBe(200)
    expect((await getCourse('2'))?.archived).toBe(true)
})

test('Unarchiving a course sets archived=false', async () => {
    await postForm('/2/archive', {})
    const response = await postForm('/2/unarchive', {})
    expect(response.status).toBe(200)
    expect((await getCourse('2'))?.archived).toBe(false)
})

test('Archiving an unknown course returns 404', async () => {
    const response = await postForm('/does-not-exist/archive', {})
    expect(response.status).toBe(404)
})

test('Archived courses are hidden from the dashboard by default', async () => {
    await postForm('/2/archive', {})
    const html = await (await get('/')).text()
    // course 1 is active, course 2 is archived - only course 1 should be visible
    expect(html).toContain('PROG2020')   // active course 1
    expect(html).not.toContain('CSCN72030')  // archived course 2
})

test('Archived courses appear with ?archived=1', async () => {
    await postForm('/2/archive', {})
    const html = await (await get('/?archived=1')).text()
    expect(html).toContain('PROG2020')   // active course 1 still shown
    expect(html).toContain('CSCN72030')  // archived course 2 now visible
    expect(html).toContain('ARCHIVED')   // the badge
})

test('Archived courses do not appear in the catalog', async () => {
    await postForm('/2/archive', {})
    const html = await (await get('/catalog')).text()
    expect(html).not.toContain('CSCN72030')
})

test('Archiving does not delete or change enrollments', async () => {
    // enroll a student first
    await postForm('/1/enroll', { studentId: 'student-x' })
    const before = await getCourse('1')
    expect(before?.enrollments).toEqual(['student-x'])

    await postForm('/1/archive', {})
    const after = await getCourse('1')
    expect(after?.archived).toBe(true)
    expect(after?.enrollments).toEqual(['student-x'])   // still there
})

// ---- Catalog search ----

test('Catalog search by code', async () => {
    // lowercase on purpose: the search is case-insensitive
    const html = await (await get('/catalog?q=prog2020')).text()
    expect(html).toContain('PROG2020')
    expect(html).not.toContain('CSCN72030')
})

test('Catalog search by title', async () => {
    const html = await (await get('/catalog?q=architecture')).text()
    expect(html).toContain('CSCN72030')
    expect(html).not.toContain('PROG2020')
})

test('Empty catalog search returns all courses', async () => {
    const html = await (await get('/catalog?q=')).text()
    expect(html).toContain('PROG2020')
    expect(html).toContain('CSCN72030')
})

// ---- API shape (docs parity) ----
// The Sprint 3 SQLite migration added startDate and section. Assert they're
// actually on the JSON payload, so the OpenAPI spec and API.md can't silently
// drift from the code again.

test('JSON API returns startDate and section on every course', async () => {
    const data = (await (await get('/api/courses')).json()) as {
        courses: Array<{ id: string; startDate: string; section: string }>
    }
    expect(data.courses.length).toBeGreaterThan(0)
    for (const c of data.courses) {
        expect(typeof c.startDate).toBe('string')
        expect(typeof c.section).toBe('string')
    }
    const one = data.courses.find((c) => c.id === '1')
    expect(one?.startDate).toBe('2026-01-10')
    expect(one?.section).toBe('Section A')
})

// ---- Dashboard instructor display ----

test('Dashboard card shows "Unassigned" when no instructor is set', async () => {
    const html = await (await get('/')).text()
    expect(html).toContain('Instructor: Unassigned')
})

test('Dashboard card shows the instructor name after assignment', async () => {
    await postForm('/1/assign-instructor', { instructorId: 'inst-2' })
    const html = await (await get('/')).text()
    expect(html).toContain('Instructor: Prof. Alan Turing')
})

// ---- Dashboard search ----

test('Dashboard search by code', async () => {
    const html = await (await get('/?q=prog2020')).text()
    expect(html).toContain('PROG2020')
    expect(html).not.toContain('CSCN72030')
})

test('Dashboard search by title', async () => {
    const html = await (await get('/?q=architecture')).text()
    expect(html).toContain('CSCN72030')
    expect(html).not.toContain('PROG2020')
})

test('Dashboard search with no matches shows empty state', async () => {
    const html = await (await get('/?q=zzznomatch')).text()
    expect(html).toContain('No courses match your search')
})

test('Dashboard search preserves archived toggle', async () => {
    await postForm('/2/archive', {})
    const html = await (await get('/?q=sys&archived=1')).text()
    expect(html).toContain('CSCN72030')       // archived still visible
    expect(html).toContain('ARCHIVED')        // badge still shown
    expect(html).toContain('name="archived" value="1"')  // hidden input preserved
})

// ---- Waitlist schema ----

test('JSON API includes waitlist array on every course', async () => {
    const data = (await (await get('/api/courses')).json()) as {
        courses: Array<{ id: string; waitlist: string[] }>
    }
    expect(data.courses.length).toBeGreaterThan(0)
    for (const c of data.courses) {
        expect(Array.isArray(c.waitlist)).toBe(true)
        expect(c.waitlist).toEqual([])   // nobody waitlisted yet
    }
})

// ---- Waitlist flow ----

// Helper to spin up a capacity-1 course for waitlist tests.
const makeTinyCourse = async (code: string): Promise<string> => {
    await postForm('/create', {
        code,
        title: `Tiny ${code}`,
        description: 'capacity-one course',
        capacity: '1',
        startDate: '2026-01-10',
        section: 'Section T',
    })
    const data = (await (await get('/api/courses')).json()) as {
        courses: Array<{ id: string; code: string }>
    }
    return data.courses.find((c) => c.code === code)!.id
}

test('Waitlist positions increment in order', async () => {
    const id = await makeTinyCourse('WL101')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    const r1 = await postForm(`/${id}/enroll`, { studentId: 'b' })
    const r2 = await postForm(`/${id}/enroll`, { studentId: 'c' })
    expect(await r1.text()).toContain('position 1')
    expect(await r2.text()).toContain('position 2')
})

test('Duplicate waitlist attempt is rejected', async () => {
    const id = await makeTinyCourse('WL102')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    await postForm(`/${id}/enroll`, { studentId: 'b' })
    const dup = await postForm(`/${id}/enroll`, { studentId: 'b' })
    expect(dup.status).toBe(404)
    expect(await dup.text()).toContain('already on the waitlist')
})

test('Waitlist count shows on enrollment page', async () => {
    const id = await makeTinyCourse('WL103')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    await postForm(`/${id}/enroll`, { studentId: 'b' })
    const html = await (await get('/enroll')).text()
    expect(html).toContain('Waitlisted: 1')
})

test('Unenroll promotes oldest waitlist entry', async () => {
    const id = await makeTinyCourse('WL104')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    await postForm(`/${id}/enroll`, { studentId: 'b' })  // waitlist 1
    await postForm(`/${id}/enroll`, { studentId: 'c' })  // waitlist 2

    await postForm(`/${id}/unenroll`, { studentId: 'a' })
    const after = await getCourse(id)
    expect(after?.enrollments).toEqual(['b'])
    expect(after?.waitlist).toEqual(['c'])
})

test('Unenroll with empty waitlist just removes', async () => {
    const id = await makeTinyCourse('WL105')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    const response = await postForm(`/${id}/unenroll`, { studentId: 'a' })
    expect(response.status).toBe(200)
    const after = await getCourse(id)
    expect(after?.enrollments).toEqual([])
    expect(after?.waitlist).toEqual([])
})

test('Unenroll a non-enrolled student returns 404', async () => {
    const id = await makeTinyCourse('WL106')
    const response = await postForm(`/${id}/unenroll`, { studentId: 'nobody' })
    expect(response.status).toBe(404)
})

test('Leave-waitlist removes from waitlist only', async () => {
    const id = await makeTinyCourse('WL107')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    await postForm(`/${id}/enroll`, { studentId: 'b' })
    const response = await postForm(`/${id}/leave-waitlist`, { studentId: 'b' })
    expect(response.status).toBe(200)
    const after = await getCourse(id)
    expect(after?.enrollments).toEqual(['a'])
    expect(after?.waitlist).toEqual([])
})

test('Leave-waitlist on an enrolled student returns 404', async () => {
    const id = await makeTinyCourse('WL108')
    await postForm(`/${id}/enroll`, { studentId: 'a' })
    const response = await postForm(`/${id}/leave-waitlist`, { studentId: 'a' })
    expect(response.status).toBe(404)
})