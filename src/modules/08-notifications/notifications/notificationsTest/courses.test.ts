import { beforeEach, describe, expect, test } from 'bun:test'
import { courseExists, courseMembers, enrolledCourses, resolveCourseId, setCourseSource } from '../courses'

// Same shape as Module 2's GET /02-courses/api/courses
beforeEach(() => {
    setCourseSource(async () => [
        { id: '1', code: 'PROG2020', instructorId: 'inst-1', enrollments: ['user_test', 'user_2'] },
        { id: '2', code: 'CSCN72030', instructorId: null, enrollments: ['user_test'] },
        { id: '3', code: 'EMPTY100', instructorId: null, enrollments: [] },
    ])
})

describe('courseExists', () => {
    test('finds a course by Module 2 id', async () => {
        expect(await courseExists('1')).toBe(true)
    })
    test('finds a course by course code', async () => {
        expect(await courseExists('PROG2020')).toBe(true)
    })
    test('rejects an unknown course', async () => {
        expect(await courseExists('course-999')).toBe(false)
    })
    test('rejects an empty course ID', async () => {
        expect(await courseExists('')).toBe(false)
    })
})

describe('enrolledCourses', () => {
    test('returns every course a student is enrolled in', async () => {
        expect(await enrolledCourses('user_test')).toEqual(['1', '2'])
    })
    test('includes courses the user teaches', async () => {
        expect(await enrolledCourses('inst-1')).toEqual(['1'])
    })
    test('returns nothing for a user in no courses', async () => {
        expect(await enrolledCourses('nobody')).toEqual([])
    })
})

describe('courseMembers', () => {
    test('returns enrolled students plus the instructor', async () => {
        expect(await courseMembers('1')).toEqual(['user_test', 'user_2', 'inst-1'])
    })
    test('returns an empty list for an empty or unknown course', async () => {
        expect(await courseMembers('3')).toEqual([])
        expect(await courseMembers('course-999')).toEqual([])
    })
})

describe('resolveCourseId', () => {
    test('turns a course code into the Module 2 id', async () => {
        expect(await resolveCourseId('PROG2020')).toBe('1')
    })
    test('keeps an id as it is', async () => {
        expect(await resolveCourseId('2')).toBe('2')
    })
    test('returns unknown courses unchanged', async () => {
        expect(await resolveCourseId('course-999')).toBe('course-999')
    })
})
