# Module 2 — Course Management API

Base path: `/02-courses`

This is the inter-module API for the Course Management module. Other modules use it to look up courses, check enrollment and waitlist state, and find out which instructor teaches a course.

**The JSON API is read-only today.** Write operations happen via Module 2's HTML form routes (documented below and in the interactive Swagger UI at `/02-courses/docs`).

**Data persists to SQLite** at `./src/modules/02-courses/db/courses.sqlite`. Seed courses (IDs `"1"` and `"2"`) are re-inserted on startup via `INSERT OR IGNORE`, so they survive restarts without duplicating.

## Interactive Docs

- **Swagger UI:** `GET /02-courses/docs`
- **Raw OpenAPI 3.0.3 spec (v1.2.0):** `GET /02-courses/openapi.yaml`

## JSON Endpoint

### `GET /api/courses`

Returns every course, active and archived.

Filter on `archived === false` to get active courses. A course is at capacity when `enrollments.length >= capacity`.

Response shape:

```json
{
  "courses": [
    {
      "id": "1",
      "code": "PROG2020",
      "title": "Advanced Software Development Tools",
      "description": "Learning Git, Bun, and web development.",
      "capacity": 30,
      "startDate": "2026-01-10",
      "section": "Section A",
      "enrollments": [],
      "waitlist": [],
      "instructorId": null,
      "archived": false
    },
    {
      "id": "2",
      "code": "CSCN72030",
      "title": "System Architecture",
      "description": "Designing backend systems and APIs.",
      "capacity": 35,
      "startDate": "2026-01-10",
      "section": "Section B",
      "enrollments": ["student-42"],
      "waitlist": ["student-77"],
      "instructorId": "inst-1",
      "archived": false
    }
  ]
}