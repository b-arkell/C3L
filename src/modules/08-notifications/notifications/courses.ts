// Course data belongs to Module 2 (Course Management). We read it through
// their JSON endpoint: GET /02-courses/api/courses
// It returns every course, so we filter on our side.

export type Course = {
    id: string
    code: string
    instructorId: string | null
    enrollments: string[]
}

const C3L_URL = process.env.C3L_URL ?? 'http://localhost:3000'

async function fetchCoursesFromModule2(): Promise<Course[]> {
    const res = await fetch(`${C3L_URL}/02-courses/api/courses`)
    if (!res.ok) throw new Error(`Module 2 returned HTTP ${res.status}`)
    const data = (await res.json()) as { courses?: Course[] }
    if (!Array.isArray(data.courses)) throw new Error('Module 2 sent an unexpected response')
    return data.courses
}

// Tests swap this out so they don't need the server running.
let courseSource = fetchCoursesFromModule2
export function setCourseSource(source: () => Promise<Course[]>) {
    courseSource = source
}

// If Module 2 can't be reached, act like there are no courses instead of crashing our pages.
async function loadCourses(): Promise<Course[]> {
    try {
        return await courseSource()
    } catch (error) {
        console.warn('[08-notifications] could not get courses from Module 2:', error)
        return []
    }
}

// Other modules may send Module 2's id ("1") or the course code ("PROG2020").
async function findCourse(courseId: string): Promise<Course | undefined> {
    const courses = await loadCourses()
    return courses.find((c) => c.id === courseId || c.code === courseId)
}

// Turns a course code ("PROG2020") into Module 2's course id, so mutes and stored
// notifications always use the same id the preferences page uses.
// Unknown courses are returned unchanged.
export async function resolveCourseId(courseId: string): Promise<string> {
    return (await findCourse(courseId))?.id ?? courseId
}

export async function courseExists(courseId: string): Promise<boolean> {
    if (courseId.length === 0) return false
    return (await findCourse(courseId)) !== undefined
}

// Courses the user is enrolled in (or teaches).
export async function enrolledCourses(userId: string): Promise<string[]> {
    const courses = await loadCourses()
    return courses
        .filter((c) => c.enrollments.includes(userId) || c.instructorId === userId)
        .map((c) => c.id)
}

// Students enrolled in the course, plus the instructor if one is assigned.
// Waitlisted students are not members.
export async function courseMembers(courseId: string): Promise<string[]> {
    const course = await findCourse(courseId)
    if (!course) return []
    return course.instructorId ? [...course.enrollments, course.instructorId] : [...course.enrollments]
}
