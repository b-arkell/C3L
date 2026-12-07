// Better Auth, set up for this school project.
//
//   - Email + password only (no Google/GitHub login).
//   - No database: users and password hashes live in a .json file (see jsonFile.ts).
//   - "Stateless" sessions: a signed-in user is remembered by an encrypted cookie, so the server
//     keeps no session list. After a server restart people are still signed in.
//   - Every account has a `role` (student, instructor, admin) and an `active` flag.
import { betterAuth } from 'better-auth'
import { memoryAdapter } from 'better-auth/adapters/memory'
import { APIError } from 'better-auth/api'
import { createSaver, loadTables, withAutoSave } from './jsonFile'

// School project, so the secret lives right here in the file on purpose. It signs and encrypts
// the login cookies. Anyone who knows it can forge a login, so for a real website this would
// move to an environment variable.
const SECRET = 'c02e3c3aa7d6dc122e05de14d63b97619941f20d61a2b4f8'

const SEVEN_DAYS = 60 * 60 * 24 * 7

// The same rule PATCH /api/me uses. Better Auth's own sign-up and update-user routes are open to
// everyone, so the rule is checked here, where every new or changed user passes through.
const MAX_NAME_LENGTH = 100

function cleanName(name: unknown): string {
  const trimmed = typeof name === 'string' ? name.trim() : ''
  if (trimmed === '' || trimmed.length > MAX_NAME_LENGTH) {
    throw APIError.from('BAD_REQUEST', {
      message: `"name" must be between 1 and ${MAX_NAME_LENGTH} characters.`,
      code: 'INVALID_NAME',
    })
  }
  return trimmed
}

export interface ResetLink {
  email: string
  url: string
  token: string
}

export interface AuthOptions {
  /** Where this module is mounted, for example "/01-identity-users" (empty in tests). */
  mountPath: string
  /** The .json file that holds the users and their password hashes. */
  usersFile: string
  /** The website's address. Default: http://localhost:<PORT, or 3000>. */
  baseURL?: string
  /** Called when someone asks for a password reset. Default: print the link in the console. */
  onResetLink?: (link: ResetLink) => void
}

/** The "database" Better Auth uses: its memory adapter, saved to the .json file on each change. */
function createJsonFileDatabase(file: string) {
  const tables = loadTables(file)
  const save = createSaver(file, tables)
  const memory = memoryAdapter(tables)
  return (options: Parameters<typeof memory>[0]) => withAutoSave(memory(options), save)
}

/** There is no email service, so the reset link is printed where the server runs. */
function printResetLink({ email, url, token }: ResetLink): void {
  console.log(`[identity] Password reset for ${email}`)
  console.log(`[identity]   token: ${token}`)
  console.log(`[identity]   link:  ${url}`)
}

export function createAuth(options: AuthOptions) {
  const onResetLink = options.onResetLink ?? printResetLink
  // Two sign-ups at the same moment can both see "no users yet". The first one to get here keeps
  // the admin role for itself, so the other one becomes a student. (Starts over on a restart.)
  let adminGiven = false

  return betterAuth({
    appName: 'C3L',
    secret: SECRET,
    baseURL: options.baseURL ?? `http://localhost:${process.env.PORT ?? 3000}`,
    // Better Auth answers under /<module folder>/api/auth/...
    basePath: `${options.mountPath}/api/auth`,
    database: createJsonFileDatabase(options.usersFile),
    telemetry: { enabled: false },

    emailAndPassword: {
      enabled: true,
      minPasswordLength: 8,
      sendResetPassword: async ({ user, url, token }) => {
        onResetLink({ email: user.email, url, token })
      },
    },

    // Extra columns on every user. `input: false` means nobody can set them while registering
    // or editing their own profile. Only the admin endpoints in router.ts change them.
    user: {
      additionalFields: {
        role: { type: 'string', required: false, defaultValue: 'student', input: false },
        active: { type: 'boolean', required: false, defaultValue: true, input: false },
      },
    },

    session: {
      expiresIn: SEVEN_DAYS,
      // The whole session is stored in an encrypted cookie ("jwe") and trusted for 7 days.
      cookieCache: { enabled: true, strategy: 'jwe', maxAge: SEVEN_DAYS },
    },

    databaseHooks: {
      user: {
        create: {
          // Runs when someone registers. The very first account becomes the admin (otherwise
          // nobody could ever promote anybody). Everybody after that is a student.
          async before(user, context) {
            const name = cleanName(user.name)
            const total = context ? await context.context.internalAdapter.countTotalUsers() : 1
            const becomesAdmin = total === 0 && !adminGiven
            if (becomesAdmin) adminGiven = true
            return { data: { name, role: becomesAdmin ? 'admin' : 'student', active: true } }
          },
        },
        update: {
          // Runs when a user is changed. A new name has to follow the name rule.
          async before(data) {
            return 'name' in data ? { data: { name: cleanName(data.name) } } : { data }
          },
        },
      },
      session: {
        create: {
          // Runs on every sign-in. Deactivated accounts are turned away here.
          async before(session, context) {
            if (!context) return
            const user = await context.context.internalAdapter.findUserById(session.userId)
            if (user && (user as { active?: unknown }).active === false) {
              throw APIError.from('FORBIDDEN', {
                message: 'This account has been deactivated.',
                code: 'ACCOUNT_DEACTIVATED',
              })
            }
          },
        },
      },
    },
  })
}

export type Auth = ReturnType<typeof createAuth>
