# Master Workbench — Plan

A personal, gamified command centre: chores, habits, workouts, runs, meals, Spanish, and exam study, with reminders pushed to a Pixel.

## Decisions

| Area | Decision |
|---|---|
| Stack | ASP.NET Core (.NET 10 LTS) API hosting a Blazor WebAssembly PWA, Postgres on Railway |
| Users | Single user, Google sign-in restricted to `Auth:AllowedEmail` |
| Notifications | Web push to the installed PWA (Android / Chrome). VAPID keys generated on first startup and stored in Postgres |
| Scheduler | In-process `BackgroundService` ticking every minute (Railway runs one always-on instance). `NotificationLog` unique keys make each reminder fire at most once. Hangfire deferred until jobs need retries or a dashboard |
| Email | Gmail API rules turn emails (Chewy Autoship, bills) into reminders |
| Fitness | Strava import via webhook for runs. Strength workouts are logged in the app (per set: weight, reps, effort 1–10) |
| Home gym | Bench + kettlebells 15 / 20 / 30 lb. The coach only suggests exercises this equipment allows |
| Strength plan | Beginner full-body kettlebell circuits, progressed with double progression (add reps, then a heavier bell) |
| Workout recap | After each session: front/back body heatmap (volume per muscle), why each muscle group matters, and a "what your body is doing now" timeline (0–2 h, 24–72 h, weeks 1–6, 6+). Plus a weekly heatmap that flags neglected muscles |
| Calendar | Two-way Google Calendar sync |
| Game | XP + levels per skill, streaks + heatmap, rewards shop, quests / achievements |
| Meals | Recipes for 2, ≤30 min, calorie + protein targets for weight gain, partner preferences, weekly grocery list |
| Meal delivery | Sunday: week of dinners + grocery list. Each morning: today's recipe + why it fits |
| Races | Added on a Races page; a race within 7 days triggers the carb-load rule |
| Spanish | Mexican Spanish flashcards, SM-2 spaced repetition |
| Exam | Optimizely CMS PaaS Core study tracker, exam week of 2027-01-04 |
| AI coach | Claude Code `/coach-week` command (subscription, run from the terminal). The app depends on `ICoach`, so a scheduled routine or the Claude API can replace it later |

## Core design: one event table

Every completed thing (chore, Strava run, study session, flashcard review, cooked meal) is one `ActivityEvent`. XP, streaks, quests and the heatmap only read from it.

## Coach loop (Claude Code)

1. `GET /api/coach/context` returns the weekly template, races, the last 7 days of Strava, unread notes, and recipe ratings.
2. Claude Code writes the week's plan, recipes, grocery list and new flashcards.
3. `POST /api/coach/plan` stores it. The reminder service and web push deliver it during the week with no AI calls.

## Phases

| Phase | Ships | Status |
|---|---|---|
| 0 | Solution, Google login, Postgres, Railway deploy, installable PWA | ✅ live 2026-11-30 |
| 1 | Tasks, chores, habits, `ActivityEvent`, XP + streaks, exam study tracker | 🔵 deployed 2026-11-30, verifying |
| 2 | Web push, morning digest, per-task reminders, streak saver, Settings page | 🔵 deployed 2026-11-30, verifying |
| 3 | Strava import + workout log | |
| 4 | Meal coach: weekly template, races, recipes, grocery list, `/coach-week` | |
| 5 | Gmail rules (Chewy, bills / subscriptions) | |
| 6 | Two-way Google Calendar sync | |
| 7 | Spanish flashcards, rewards shop, quests, weekly review, journal / mood | |

## Known gotchas

- Google OAuth consent screen must be **In production** (unverified is fine). In **Testing**, refresh tokens expire after 7 days and Gmail / Calendar sync silently stops.
- The published service worker serves cached `index.html` for page navigations; `/auth/*` and `/signin-*` are excluded so sign-in reaches the server.
- Blazor assets are fingerprinted in .NET 10; the host must use `MapStaticAssets()` (not `UseStaticFiles()`) and `index.html` must reference plain names.
- Railway terminates HTTPS at its proxy; forwarded headers are enabled so Google receives an `https://` redirect URI.
- Login-cookie keys are stored in Postgres so redeploys don't sign you out.
