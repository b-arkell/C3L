// MODULE 6: Gradebook System
//
// Scope from the project brief:
//   - Record grades
//   - Grade calculations
//   - Assignment weighting
//   - Final grade calculation
//   - Student grade viewing
//   - Instructor grading dashboard
//   - Grade reports

import { Elysia } from 'elysia'
import { defineModule, moduleBase } from '../../core/defineModule'
import { forwardRequest } from './forward'

const base = moduleBase(import.meta.dir)
const target = 'http://127.0.0.1:30600'

export default defineModule({
    name: 'Module 6: Gradebook System',
    description: 'Grades, weighting, reports',

    router: new Elysia()

        // Module landing page, independent of Docker.
        .get(
            '/',
            () => `
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <meta name="viewport"
          content="width=device-width, initial-scale=1.0">

    <title>Gradebook System - C3L</title>

    <style>
        * {
            box-sizing: border-box;
        }

        body {
            margin: 0;
            font-family: system-ui, -apple-system, sans-serif;
            background-color: #ffffff;
            color: #212529;
            line-height: 1.6;
        }

        nav {
            border-bottom: 1px solid #dee2e6;
            box-shadow: 0 2px 5px rgba(0, 0, 0, 0.05);
            padding: 16px 24px;
        }

        .nav-content {
            max-width: 1120px;
            margin: auto;
            display: flex;
            align-items: center;
            gap: 28px;
        }

        .brand {
            font-size: 20px;
            font-weight: 500;
        }

        nav a {
            color: #343a40;
            text-decoration: none;
        }

        nav a:hover {
            text-decoration: underline;
        }

        main {
            max-width: 1120px;
            margin: 48px auto;
            padding: 0 24px;
        }

        h1 {
            font-size: 36px;
            font-weight: 500;
            margin-bottom: 8px;
        }

        .subtitle {
            color: #6c757d;
            margin-top: 0;
            margin-bottom: 32px;
        }

        .cards {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 24px;
        }

        .card {
            border: 1px solid #dee2e6;
            border-radius: 8px;
            padding: 28px;
            display: flex;
            flex-direction: column;
            box-shadow: 0 2px 6px rgba(0, 0, 0, 0.04);
        }

        .card h2 {
            font-size: 24px;
            font-weight: 500;
            margin-top: 0;
            margin-bottom: 12px;
        }

        .card p {
            color: #6c757d;
            margin-top: 0;
        }

        .card ul {
            padding-left: 20px;
            margin-bottom: 28px;
        }

        .card li {
            margin-bottom: 8px;
        }

        .button {
            display: inline-block;
            align-self: flex-start;
            margin-top: auto;
            padding: 10px 18px;
            border-radius: 6px;
            background-color: #0d6efd;
            color: white;
            text-decoration: none;
        }

        .button:hover {
            background-color: #0b5ed7;
        }

        .module-label {
            color: #6c757d;
            font-size: 14px;
            margin-bottom: 4px;
        }

        footer {
            max-width: 1120px;
            margin: 48px auto 0;
            padding: 20px 24px;
            border-top: 1px solid #dee2e6;
            color: #6c757d;
            font-size: 14px;
        }

        @media (max-width: 700px) {
            .cards {
                grid-template-columns: 1fr;
            }

            main {
                margin-top: 24px;
            }

            h1 {
                font-size: 28px;
            }
        }
    </style>
</head>

<body>

    <nav>
        <div class="nav-content">
            <a class="brand" href="${base}">
                Gradebook System
            </a>

            <a href="/">LMS Home</a>
        </div>
    </nav>

    <main>

        <div class="module-label">
            C3L Learning Management System | Module 06
        </div>

        <h1>Gradebook System</h1>

        <p class="subtitle">
            Manage assessments, record grades and view
            academic performance.
        </p>

        <div class="cards">

            <section class="card">

                <h2>Instructor Gradebook</h2>

                <p>
                    Manage student grades and assessment
                    requirements for your courses.
                </p>

                <ul>
                    <li>Create and manage assessments</li>
                    <li>Record, edit and delete grades</li>
                    <li>Configure assessment and category weights</li>
                    <li>Calculate overall and final grades</li>
                    <li>Export course grade reports</li>
                </ul>

                <a class="button"
                   href="${base}/Instructor/Instructor">
                    Open Instructor Gradebook
                </a>

            </section>

            <section class="card">

                <h2>Student Gradebook</h2>

                <p>
                    View your assessment results and
                    monitor your academic performance.
                </p>

                <ul>
                    <li>View grades for enrolled courses</li>
                    <li>Review individual assessment scores</li>
                    <li>View assessment and category weights</li>
                    <li>Track your current overall grade</li>
                    <li>View your calculated final grade</li>
                </ul>

                <a class="button"
                   href="${base}/Student/Student">
                    View My Grades
                </a>

            </section>

        </div>

    </main>

    <footer>
        &copy; 2026 - C3L | Module 06 - Gradebook System
    </footer>

</body>
</html>
      `,
        )

        // Forward existing REST API requests.
        .all(
            '/api/*',
            ({ request }) =>
                forwardRequest(request, {
                    target,
                    stripPrefix: `${base}/api`,
                }),
            { parse: 'none' },
        )

        // Forward Razor Pages, form submissions and static assets.
        .all(
            '/*',
            ({ request }) =>
                forwardRequest(request, { target }),
            { parse: 'none' },
        ),
})