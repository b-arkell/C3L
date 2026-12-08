import { Elysia, t } from "elysia";
import { auth } from "../auth";
import { EVENT_TYPES } from "./eventTypes";
import { checkEventRules } from "./eventRules";
import { unmuteCategories } from "./subscribe";
import { muteCategories } from "./unsubscribe";
import { getAnnouncements } from "./announcements";
import { courseExists, enrolledCourses, courseMembers, resolveCourseId } from "./courses";
import { preferencesPage } from "./preferencesPage";
import { getPreferences } from "./preferences";
import { storeNotification } from "./storeNotification";
import { removeMutedUsers } from "./muteFilter";
import { getNotifications } from "./getNotifications";
import { markNotificationRead } from "./markNotificationRead";
import { bellWidget } from "./bellWidget";
import { inboxPage } from "./inboxPage";

export const notificationRoutes = new Elysia()
  .get("/assets/logo.png", () =>
    Bun.file(`${import.meta.dir}/../assets/logo.png`),
  )
  .onError(({ code, set }) => {
    if (code === "VALIDATION") {
      set.status = 400;
      return { error: "Request body does not match the expected format" };
    }
  })
  .get("api/courses/:course_id/announcements", async ({ params, set }) => {
    if (!(await courseExists(params.course_id))) {
      set.status = 404;
      return { error: `Course "${params.course_id}" does not exist` };
    }
    return getAnnouncements(params.course_id);
  })
  .post(
    "api/notifications/events",
    async ({ body, set }) => {
      const problem = checkEventRules(body);
      if (problem) {
        set.status = 400;
        return { error: problem };
      }
      // a course code and a course id mean the same course, so always use the id
      body.course_id = await resolveCourseId(body.course_id);
      const recipients = removeMutedUsers(
        // remove any muted users from the list
        body.user_ids ?? (await courseMembers(body.course_id)), // get the users in the course
        body.course_id,
        body.event_type,
      );
      storeNotification(body, recipients); // store the notification in db and the recipients
      set.status = 204;
    },
    {
      body: t.Object({
        event_type: t.UnionEnum(EVENT_TYPES),
        course_id: t.String(),
        user_ids: t.Optional(t.Array(t.String())),
        content: t.Object({
          subject: t.String({ minLength: 1, maxLength: 50 }),
          message: t.String({ minLength: 1, maxLength: 280 }),
        }),
      }),
    },
  )
  // Everything above is public: the logo, and the API other modules call (no signed-in user).
  // Everything below needs a signed-in user (Module 1 login); see ../auth.ts.
  .use(auth)
  .get("/inbox", ({ user }) => inboxPage(user.name))
  .get("/preferences", ({ user }) => preferencesPage(user.user_id))
  .get("/bellWidget", ({ user }) => bellWidget(user.user_id),)
  .post(
    "api/notifications/subscribe",
    async ({ body, set, user }) => {
      body.course_id = await resolveCourseId(body.course_id);
      console.log("Received subscribe request to event:", body.event_type);
      unmuteCategories(user.user_id, body);
      set.status = 204;
    },
    {
      body: t.Object({
        course_id: t.String({ minLength: 1 }),
        event_type: t.Array(t.UnionEnum(EVENT_TYPES), { minItems: 1 }),
      }),
    },
  )
  .patch(
    "api/notifications/unsubscribe",
    async ({ body, set, user }) => {
      body.course_id = await resolveCourseId(body.course_id);
      console.log("Received unsubscribe request to event:", body.event_type);
      muteCategories(user.user_id, body);
      set.status = 204;
    },
    {
      body: t.Object({
        course_id: t.String({ minLength: 1 }),
        event_type: t.Array(t.UnionEnum(EVENT_TYPES), { minItems: 1 }),
      }),
    },
  )
  .get("api/users/me/notificationPreferences", async ({ user }) => {
    return getPreferences(user.user_id, await enrolledCourses(user.user_id));
  })
  .get(
    "api/users/me/notifications",
    ({ user, query }) => getNotifications(user.user_id, query.limit),
    {
      query: t.Object({
        limit: t.Optional(
          t.Number({
            minimum: 1,
            maximum: 100,
          }),
        ),
      }),
    },
  )
  .patch(
    "api/notifications/:notificationId",
    ({ user, params, set }) => {
      const result = markNotificationRead(user.user_id, params.notificationId);

      if (result === "not-found") {
        set.status = 404;
        return { error: "Notification not found" };
      }
      if (result === "forbidden") {
        set.status = 403;
        return { error: "Notification does not belong to the current user" };
      }

      set.status = 204;
    },
    {
      body: t.Object({
        read: t.Literal(true),
      }),
    },
  );
