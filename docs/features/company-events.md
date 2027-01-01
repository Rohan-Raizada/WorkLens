# EVT: Company Events (EVT-01 .. EVT-07)

Conventions (ProblemDetails, warning acknowledgement, `rowVersion` concurrency, dates and time zones, shared component names) are defined in `work-logs.md` section 0. Scenario IDs `EVT-Snn` are the contract for the test suite.

## 0. Module model

- **Event** = title, activity type (CFG-02, supplies `CountsAsWork`, `Mandatory` default, event-backed flag), venue or online link, organizer display name, `officeId` (time zone source), `isMandatory`, `isAfterHours`, eligibility (ALL or a list of teams), optional `capacity`, `registrationDeadline` (default: first session start), `outcomeNote`, `recordingUrl`, status `DRAFT | PUBLISHED | CANCELLED | COMPLETED`.
- **EventSession** = one or more per event (`date`, `startTime`, `endTime`, local to the event office). Multi-day offsites and tournaments are several sessions. Fields: `status SCHEDULED | CANCELLED`, `attendanceLockedAt?`. Sessions of one event cannot overlap.
- **Participation** = (event, employee): `registrationStatus REGISTERED | OPTED_OUT | CANCELLED_BY_EVENT | REMOVED_INELIGIBLE | REMOVED_LEAVE`, `source SELF | MANDATORY | ADMIN`, `role` (EVT-07).
- **SessionAttendance** = (session, employee): `PENDING | PRESENT | PARTIAL | ABSENT | EXCUSED`, `actualMinutes`, `logStatus NONE | CREATED | BLOCKED_LOCKED | FAILED`, `markedBy`, `markedAt`.
- Enums: `EventStatus`, `SessionStatus`, `RegistrationStatus`, `AttendanceStatus`, `ParticipationRole`. Settings: `workday.start` [09:00], `workday.end` [18:00] (not yet in CFG-03, see report), `events.checkInOpensMinutesBefore` [15], `events.checkInClosesMinutesAfterEnd` [120].
- Auto-logs (EVT-05) use `EventDurationStrategy` and `WorkLogSource.EVENT`.

**Shared screen: Event detail** (`/events/{id}`) is wireframed once, in EVT-01, and referenced by EVT-03, EVT-04, EVT-06, EVT-07.

---

## EVT-01: Events calendar and list

**Purpose.** Let every employee see upcoming, ongoing and past company events, their own registration state, and conflicts with leave or holidays.

**Actors and permissions.** `events.view` (DEV, MGR, ADM, REV), scope all published events. DRAFT events are visible only with `events.manage`. Eligibility does not hide an event; it only blocks registration.

**Wireframe: Events (`/events`) and Event detail (`/events/{id}`)**

```text
+----------------------------------------------------------------------------------------+
| [PageHeader] Events                 [Calendar|List]  < Dec 2026 >   [+ New event][PermissionGate events.manage] |
| Filters: Type [All v]  Mandatory [ ]  My registrations [ ]  Status [Published v]  [Search]|
+--------------------------------- Calendar (month) ------------------------------------+
| Mon     | Tue     | Wed          | Thu     | Fri              | Sat | Sun               |
|         |         |              |         | 18 [L&C 15:00]*  |     |                   |
| 22      | 23      | 24 [Hackathon day1/2] | 25 (Holiday)  | 26 [Town hall] M |     |       |
| Legend: * registered   M mandatory   strike-through = cancelled   shaded = holiday/leave|
+--------------------------------- List view -------------------------------------------+
| [DataTable] Date | Time | Title | Type | Mandatory | Eligibility | Seats | My status   |
| 18 Dec | 15:00-17:00 | Clean Architecture | Learn&Code | No | All | 12/40 | [StatusBadge Registered] |
| [EmptyState] "No events in this range"   Pagination [<] 1 2 3 [>]                       |
+--------------------------------- Event detail ----------------------------------------+
| [PageHeader] Learn & Code: Clean Architecture  [StatusBadge Published] [Mandatory?]     |
| Sessions: 18 Dec 15:00-17:00 (IST)   Venue: Room 4 / link     Organizer: HR Team        |
| Eligibility: All | Capacity 12/40 | Deadline 18 Dec 14:00 | Counts as work: Yes          |
| Your status: [StatusBadge Registered] [Opt out] [Check in]   (EVT-03, EVT-04 actions)   |
| Tabs: Overview | Participants [PermissionGate events.manage] | Attendance | Outcome   |
+----------------------------------------------------------------------------------------+
```

**Flow**

```mermaid
flowchart TD
  A[Open /events] --> B[GET events for visible range]
  B --> C{Result}
  C -- error --> E[Error banner + Retry]
  C -- empty --> F[EmptyState]
  C -- items --> G[Render, overlay own leave and holidays from calendar API]
  G --> H[Click event]
  H --> I[GET event detail with my participation]
  I --> J{Allowed to see? DRAFT needs events.manage}
  J -- no --> K[404 EVENT_NOT_FOUND]
  J -- yes --> L[Render detail]
```

**Business rules and validations**
1. Range filters: `from`, `to` required for calendar; max 62 days (`RANGE_TOO_LARGE`). List view is paged (default 20, max 100), sorted by first session start.
2. Times are returned as local to the event office plus the UTC instant; the client shows them in the viewer's office zone and also the event zone when they differ.
3. DRAFT events are excluded unless the caller has `events.manage`; fetching one without it returns 404 (no existence leak).
4. `myStatus` is computed per caller: NOT_REGISTERED, REGISTERED, OPTED_OUT, ATTENDED, PARTIAL, ABSENT ("registered, absent"), CANCELLED. `seatsTaken` counts only REGISTERED.
5. Cancelled events remain visible to people who were registered (strike-through) and to admins; others do not see them in the default status filter.
6. Eligibility is shown, not hidden: an employee outside the team list sees "Not eligible" and no register button.
7. Participants and Attendance tabs need `events.manage` (or self attendance via EVT-04); participant lists are never returned to other roles.
8. Filter by type uses active and inactive types (old events keep their type).

**UI states.** Loading: calendar skeleton. Empty: `[EmptyState]`. Error: retry. Forbidden: not applicable to list (all roles); manage controls hidden by `[PermissionGate]`. Stale: detail fetched before cancel shows banner "This event was cancelled" on next refetch.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/events?from=&to=&type=&mandatory=&mine=&status=&page= | events.view | filters | paged events with myStatus | `RANGE_TOO_LARGE`, `EVENT_FILTER_INVALID` |
| GET | /api/v1/events/{id} | events.view | none | event, sessions, myParticipation | `EVENT_NOT_FOUND` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S01 | Given 3 published events in December, when listing Dec 1-31, then 3 returned sorted by start with myStatus | Integration |
| EVT-S02 | Given a DRAFT event, when an employee requests it, then 404 EVENT_NOT_FOUND; an admin gets 200 | Integration |
| EVT-S03 | Given range of 63 days, then 422 RANGE_TOO_LARGE | Unit |
| EVT-S04 | Given a cancelled event, then registered users still see it flagged cancelled and others do not in the default filter | Integration |
| EVT-S05 | Given an event in Berlin and a viewer in Mumbai, then both local times and the UTC instant are correct, including across a DST change | Unit |
| EVT-S06 | Given the viewer is outside eligible teams, then detail shows Not eligible and no Register action | Component |
| EVT-S07 | Given the viewer holds REV (no events.register), then register actions are hidden but the calendar renders | Component |
| EVT-S08 | Given registered but absent after the event, then myStatus is ABSENT (registered, absent) | Unit |
| EVT-S09 | Given a multi-day event, when viewing the calendar, then it appears on each session day | Component |
| EVT-S10 | Given the viewer has full-day leave on an event day, then the event cell shows a conflict marker | Component |
| EVT-S11 | Given no events in range, then EmptyState with admin-only New event button | Component |
| EVT-S12 | Given an API failure, then error banner with Retry and no stale cells | Component |
| EVT-S13 | Given a non-manager, when opening Participants tab by URL, then 403 FORBIDDEN | Integration |

---

## EVT-02: Create and edit event

**Purpose.** Let HR define events with sessions, mandatory flag, eligibility and capacity, then publish them.

**Actors and permissions.** `events.manage` (ADM), scope all.

**Wireframe: Event form (`/events/new`, `/events/{id}/edit`)**

```text
| [PageHeader] New event                                         [Save draft] [Publish]   |
| Title*        [FormField..............................................]  (3-150)       |
| Type*         [Activity type v]   Counts as work: Yes (from type)   Mandatory [ ]        |
| Venue / link  [..................]  Office* [Pune v] (time zone)  After-hours event [ ]|
| Sessions*     [DatePicker] [start] [end]  [Remove]    [+ Add session]                    |
| Eligibility   (o) All   ( ) Teams [multi-select teams]   Capacity [ ] (optional)         |
| Registration deadline [DateTime]   Organizer [text]    Description [rich text <= 4000]   |
| Errors inline; warning panel: "3 employees have leave on 18 Dec" (publish needs ack)     |
| Edit of PUBLISHED event: schedule fields show [Reschedule...] (EVT-06) instead of inputs  |
```

**Flow**

```mermaid
flowchart TD
  A[Fill form] --> B[Save draft or Publish]
  B --> C{Validate}
  C -- invalid --> E[422 field codes]
  C -- ok --> D{Publish?}
  D -- no --> F[Store DRAFT]
  D -- yes --> G[Compute conflicts: leave, holidays, overlapping mandatory]
  G --> H{Warnings acked?}
  H -- no --> W[409 WARNINGS_REQUIRE_ACK]
  H -- yes --> I[Tx: status PUBLISHED, auto-register eligible if mandatory, cancel overlapping optional registrations, audit]
  I --> J[Outbox: notify eligible employees]
```

**Business rules and validations**
1. `title` 3..150 (`EVENT_TITLE_INVALID`); `activityTypeId` active (`ACTIVITY_TYPE_INACTIVE`); at least 1 and at most 30 sessions (`EVENT_SESSIONS_INVALID`).
2. Each session: `end > start`, same local date; sessions of one event may not overlap (`EVENT_SESSIONS_OVERLAP`). Session dates cannot be in the past (`EVENT_DATE_IN_PAST`) at creation or publish.
3. Working-hours rule: each session must lie within `workday.start`..`workday.end` unless `isAfterHours=true`, else `EVENT_OUTSIDE_WORKING_HOURS`.
4. `isMandatory` defaults from the activity type's Mandatory flag and may be overridden by ADM. A mandatory event needs eligibility defined and cannot have capacity (`EVENT_MANDATORY_CAPACITY_INVALID`).
5. Eligibility teams must exist and be active (`EVENT_TEAM_INVALID`). Eligibility ALL means every active employee at publish and later joiners.
6. Capacity, if given, >= current registrations (`EVENT_CAPACITY_BELOW_REGISTRATIONS`) and between 1 and 10000.
7. `registrationDeadline` <= first session start (`EVENT_DEADLINE_INVALID`).
8. Publish: mandatory events auto-register all eligible employees (source MANDATORY); employees on full-day leave on a session date are registered and that session is EXCUSED. An existing optional registration that overlaps a newly published mandatory event is cancelled with a notification (mandatory wins).
9. Editing a PUBLISHED event: non-schedule fields editable. Shrinking eligibility removes registrations of newly ineligible employees without attendance (`REMOVED_INELIGIBLE`, notified). Changing session times or dates is only through EVT-06 (`EVENT_USE_RESCHEDULE`). CANCELLED or COMPLETED events cannot be edited except outcome fields (`EVENT_NOT_EDITABLE`).
10. Outcome fields (`outcomeNote` <= 2000, `recordingUrl` https <= 500) are editable by ADM after the last session ends; event becomes COMPLETED by a job after the last session end.
11. Stale edit gives `CONCURRENCY_CONFLICT`. Every create, edit and publish is audited.

**UI states.** Loading skeleton for the type and team pickers. Empty: n/a. Error: per-field plus banner. Forbidden: route guarded by `events.manage` (403 page). Stale: reload dialog.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/events | events.manage | event + sessions | 201 DRAFT | rules 1-7 codes |
| PUT | /api/v1/events/{id} | events.manage | fields, rowVersion | 200 | `EVENT_NOT_EDITABLE`, `EVENT_USE_RESCHEDULE`, `CONCURRENCY_CONFLICT` |
| POST | /api/v1/events/{id}/publish | events.manage | acknowledgedWarnings | 200 | `EVENT_ALREADY_PUBLISHED`, `WARNINGS_REQUIRE_ACK`, rules 1-7 |
| PATCH | /api/v1/events/{id}/outcome | events.manage | outcomeNote, recordingUrl | 200 | `EVENT_OUTCOME_TOO_EARLY` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S14 | Given valid fields, when saving draft, then 201 DRAFT and no notifications | Integration |
| EVT-S15 | Given a session 08:00-09:00 with workday 09:00-18:00, when not after-hours, then 422 EVENT_OUTSIDE_WORKING_HOURS; with isAfterHours it passes | Unit |
| EVT-S16 | Given session end before start, or two overlapping sessions, then 422 EVENT_SESSIONS_INVALID / EVENT_SESSIONS_OVERLAP | Unit |
| EVT-S17 | Given a past date, then 422 EVENT_DATE_IN_PAST | Unit |
| EVT-S18 | Given publish of a mandatory event, then all eligible employees are REGISTERED source MANDATORY and a notification outbox row exists per employee | Integration |
| EVT-S19 | Given an employee on full-day leave on the session day, when a mandatory event publishes, then registered with that session EXCUSED | Integration |
| EVT-S20 | Given an employee registered to an optional event that overlaps the new mandatory one, then the optional registration is cancelled and the employee notified | Integration |
| EVT-S21 | Given capacity 5 with 8 registrations, when editing, then 422 EVENT_CAPACITY_BELOW_REGISTRATIONS | Unit |
| EVT-S22 | Given deadline after first session start, then 422 EVENT_DEADLINE_INVALID | Unit |
| EVT-S23 | Given an edit that changes a session time of a published event, then 422 EVENT_USE_RESCHEDULE | Unit |
| EVT-S24 | Given eligibility shrunk to Team A, then Team B registrations without attendance become REMOVED_INELIGIBLE and notified; attended ones stay | Integration |
| EVT-S25 | Given a caller without events.manage, when creating, then 403 FORBIDDEN | Integration |
| EVT-S26 | Given two admins edit the same event, then the second gets 409 CONCURRENCY_CONFLICT | Integration |
| EVT-S27 | Given edit and publish, then audit rows hold old and new values | Integration |
| EVT-S28 | Given the last session ended, then the job sets COMPLETED and outcome fields become editable; earlier outcome edit gives EVENT_OUTCOME_TOO_EARLY | Integration |
| EVT-S29 | Given the form, when a session is added or removed, then validation messages update and Publish stays disabled while invalid | Component |
| EVT-S30 | Given an admin creates, publishes and an employee sees it in the calendar | E2E |

---

## EVT-03: Register and opt out

**Purpose.** Let employees sign up for optional events or leave them, while preventing clashes with other events and leave.

**Actors and permissions.** `events.register` (DEV, MGR, ADM), scope self. Admin adding others is EVT-07 (`events.manage`).

**Wireframe:** the actions sit on Event detail (see EVT-01).

```text
| Your status: [StatusBadge Not registered]   [Register]                                  |
| Conflict panel (when present): "Overlaps with 'Sprint Review' 18 Dec 15:30-16:30"       |
|   [View] -- Register is disabled, code EVENT_REGISTRATION_OVERLAP                        |
| Registered:  [Opt out] -> [ConfirmDialog] "Opt out of this event?" [Cancel][Opt out]     |
| Mandatory:   [StatusBadge Mandatory] "Registration is automatic" (no opt-out button)    |
```

**Flow**

```mermaid
flowchart TD
  A[Click Register] --> B{Published, deadline not passed, eligible?}
  B -- no --> E1[422 EVENT_NOT_OPEN / EVENT_NOT_ELIGIBLE]
  B -- yes --> C{Already registered?}
  C -- yes --> R[200 return existing: idempotent]
  C -- no --> D{Overlap with another registered event, approved leave, capacity?}
  D -- overlap --> E2[422 EVENT_REGISTRATION_OVERLAP]
  D -- leave --> E3[422 EVENT_CONFLICTS_WITH_LEAVE]
  D -- full --> E4[422 EVENT_CAPACITY_REACHED]
  D -- ok --> F[Tx: REGISTERED, audit, notify]
  F --> G[201]
```

**Business rules and validations**
1. Register only when event PUBLISHED and `now < registrationDeadline` and no session started (`EVENT_NOT_OPEN`).
2. Eligible by team or ALL (`EVENT_NOT_ELIGIBLE`); employee must be active.
3. Overlap: any session of this event intersecting any session (`a.start < b.end && b.start < a.end`, compared as UTC instants so zones cannot hide a clash) of another event the employee is REGISTERED for (including mandatory ones) gives `EVENT_REGISTRATION_OVERLAP`, naming the conflicting event.
4. Approved full-day leave, or half-day leave covering the session time, on any session date gives `EVENT_CONFLICTS_WITH_LEAVE`. Pending leave gives warning `EVENT_PENDING_LEAVE_CONFLICT` (ackable).
5. Capacity: seats = REGISTERED count; concurrent last-seat requests are serialized (`EVENT_CAPACITY_REACHED` for the loser).
6. Registering twice is idempotent (200, no second row, no second notification).
7. Opt-out: optional events only until the deadline (`EVENT_OPT_OUT_NOT_ALLOWED` for mandatory or after deadline; after deadline only `events.manage` via EVT-07). Not possible once attendance is marked (`EVENT_ATTENDANCE_ALREADY_MARKED`). Status becomes OPTED_OUT; re-registering before the deadline is allowed.
8. Registration is not allowed to a CANCELLED event (`EVENT_CANCELLED`).
9. REV has no `events.register`, 403.
10. Registrations and opt-outs are audited.

**UI states.** Loading: button spinner. Empty: n/a. Error: banner with code message. Forbidden: buttons hidden via `[PermissionGate]`. Stale: seat count changes; server result wins and detail refetches.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/events/{id}/registrations | events.register | acknowledgedWarnings | 201 / 200 existing | `EVENT_NOT_OPEN`, `EVENT_NOT_ELIGIBLE`, `EVENT_REGISTRATION_OVERLAP`, `EVENT_CONFLICTS_WITH_LEAVE`, `EVENT_CAPACITY_REACHED`, `EVENT_CANCELLED` |
| DELETE | /api/v1/events/{id}/registrations/me | events.register | none | 204 | `EVENT_OPT_OUT_NOT_ALLOWED`, `EVENT_ATTENDANCE_ALREADY_MARKED`, `EVENT_NOT_REGISTERED` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S31 | Given a published optional event, when registering, then 201 REGISTERED and seat count +1 | Integration |
| EVT-S32 | Given already registered, when registering again, then 200 with the same row and no duplicate notification | Integration |
| EVT-S33 | Given registered for 15:00-17:00, when registering for 16:30-17:30, then 422 EVENT_REGISTRATION_OVERLAP; for 17:00-18:00 then 201 | Unit |
| EVT-S34 | Given events in Pune 15:00 IST and London 09:30 GMT (same instant), then overlap is detected by UTC instants | Unit |
| EVT-S35 | Given approved full-day leave on the date, then 422 EVENT_CONFLICTS_WITH_LEAVE; pending leave gives ackable warning | Integration |
| EVT-S36 | Given half-day leave first half and a morning session, then 422; an afternoon session passes | Unit |
| EVT-S37 | Given the last seat and two simultaneous requests, then exactly one succeeds, the other 422 EVENT_CAPACITY_REACHED | Integration |
| EVT-S38 | Given an ineligible team, then 422 EVENT_NOT_ELIGIBLE | Unit |
| EVT-S39 | Given the deadline passed, then register and opt-out both fail (EVENT_NOT_OPEN / EVENT_OPT_OUT_NOT_ALLOWED) | Unit |
| EVT-S40 | Given a mandatory event, when opting out, then 422 EVENT_OPT_OUT_NOT_ALLOWED | Unit |
| EVT-S41 | Given an opted-out employee before the deadline, when registering again, then REGISTERED again | Integration |
| EVT-S42 | Given attendance already marked, when opting out, then 422 EVENT_ATTENDANCE_ALREADY_MARKED | Integration |
| EVT-S43 | Given a REV user, when registering, then 403 | Integration |
| EVT-S44 | Given a cancelled event, then 422 EVENT_CANCELLED | Unit |
| EVT-S45 | Given a conflict, when the detail renders, then Register is disabled with the conflicting event link | Component |
| EVT-S46 | Given an employee registers then opts out via the UI, then status chip and seat count update | E2E |

---

## EVT-04: Mark attendance (self check-in or organizer bulk marking)

**Purpose.** Confirm who actually attended, fully, partially or not at all, so logs are created from facts.

**Actors and permissions.** `events.attendance.mark`: scope self for DEV (check-in), scope all for ADM (bulk marking and locking). MGR holds no attendance permission in the catalog, so a manager cannot self check-in (see report).

**Wireframe: Attendance tab (admin) and check-in (employee)**

```text
Employee (Event detail, during window):
| Session 18 Dec 15:00-17:00   Check-in open (14:45-19:00)      [ Check in ]               |
| After check-in: [StatusBadge Present]  Partial? [DurationInput actual 1h 00m] [Save]     |
Admin (Attendance tab):
| Session [18 Dec 15:00-17:00 v]   Status: Open   [Lock attendance] [Unlock]               |
| [DataTable]  [ ]| Employee | Team | Role | Registered | Status v | Actual min | Log      |
|              [x]| A. Rao   | Core | Part.| Yes        | Present  | 120        | Created  |
|              [x]| B. Nair  | Core | Part.| Yes        | Partial  | 60         | Created  |
|              [ ]| C. Das   | Ops  | Part.| Yes        | Absent   | -          | None     |
| Bulk: [Mark selected Present] [Mark Absent] [Add walk-in employee]   [Save changes]      |
| Result panel: "38 saved, 2 failed: C. Das EVENT_ATTENDEE_ON_LEAVE" per-row errors        |
```

**Flow**

```mermaid
sequenceDiagram
  participant U as Employee or Admin
  participant API as AttendanceController
  participant A as AttendanceService
  participant L as EventLogService (EVT-05)
  U->>API: POST check-in or bulk attendance
  API->>A: validate window, lock, registration, leave
  alt validation fails
    A-->>U: error per row
  else ok
    A->>A: upsert SessionAttendance (idempotent)
    A->>L: AttendanceChanged(session, employee, status, minutes)
    L-->>A: logStatus CREATED / BLOCKED_LOCKED / FAILED
    A-->>U: 200 rows with logStatus
  end
```

**Business rules and validations**
1. Self check-in: only for yourself, only while REGISTERED, only inside `[sessionStart - 15 min, sessionEnd + 120 min]` (`ATTENDANCE_WINDOW_CLOSED`), only if attendance is not locked (`ATTENDANCE_LOCKED`). Check-in marks PRESENT with `actualMinutes` = session duration. Self may reduce to PARTIAL by entering actual minutes (1..session duration, in increments); a value above the session length is `ATTENDANCE_MINUTES_INVALID`.
2. Admin bulk marking: any time from session start; no window limit after the event (late marking is normal). Each row independent, result per row, HTTP 200 with `results[]`. Max 500 rows per call (`ATTENDANCE_BATCH_TOO_LARGE`).
3. Statuses allowed per row: PRESENT, PARTIAL (needs minutes), ABSENT, EXCUSED. `ABSENT` on a registered employee keeps registration ("registered, absent") and creates no log.
4. Not registered employees cannot self check-in (`EVENT_NOT_REGISTERED`). Admin can add a walk-in (creates registration source ADMIN, eligibility ignored but audited).
5. Marking PRESENT or PARTIAL for an employee with approved full-day leave (or half-day leave covering the session) is rejected for that row: `EVENT_ATTENDEE_ON_LEAVE`.
6. Marking is idempotent: same status and minutes again changes nothing and emits no second log event.
7. Changing PRESENT to ABSENT removes the log (EVT-05); PARTIAL minutes changes update the log.
8. Lock: an admin locks a session's attendance (`attendanceLockedAt`). After the lock developers cannot self check-in, change minutes or edit the event log (`WORKLOG_EVENT_LOG_LOCKED`). Only `events.attendance.mark` with scope all can unlock; unlock reason required (`ATTENDANCE_UNLOCK_REASON_REQUIRED`), audited.
9. Cancelled sessions cannot be marked (`EVENT_SESSION_CANCELLED`). Future sessions cannot be marked (`ATTENDANCE_SESSION_NOT_STARTED`).
10. Every change is audited (who, old and new status and minutes, marker).

**UI states.** Loading: table skeleton. Empty: "No registered participants" `[EmptyState]`. Error: row-level red marks with code. Forbidden: attendance tab hidden for non-admins; check-in card hidden without permission. Stale: lock set by another admin shows 409 `CONCURRENCY_CONFLICT`/`ATTENDANCE_LOCKED` and the table reloads.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/events/{id}/sessions/{sid}/check-in | events.attendance.mark (self) | actualMinutes? | 200 attendance | `ATTENDANCE_WINDOW_CLOSED`, `ATTENDANCE_LOCKED`, `EVENT_NOT_REGISTERED`, `ATTENDANCE_MINUTES_INVALID`, `EVENT_ATTENDEE_ON_LEAVE`, `EVENT_SESSION_CANCELLED` |
| PUT | /api/v1/events/{id}/sessions/{sid}/attendance | events.attendance.mark (all) | rows[{employeeId,status,minutes}] | 200 results[] | `ATTENDANCE_BATCH_TOO_LARGE`, `ATTENDANCE_SESSION_NOT_STARTED`, per-row codes |
| POST | /api/v1/events/{id}/sessions/{sid}/attendance/lock | events.attendance.mark (all) | none | 200 | `CONCURRENCY_CONFLICT` |
| DELETE | /api/v1/events/{id}/sessions/{sid}/attendance/lock | events.attendance.mark (all) | reason | 200 | `ATTENDANCE_UNLOCK_REASON_REQUIRED` |
| GET | /api/v1/events/{id}/sessions/{sid}/attendance | events.attendance.mark (all) | none | rows | `FORBIDDEN` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S47 | Given a registered employee at 14:50 for a 15:00 session, when checking in, then PRESENT with actualMinutes 120 and log CREATED | Integration |
| EVT-S48 | Given 14:30 or after sessionEnd+120, then 422 ATTENDANCE_WINDOW_CLOSED | Unit |
| EVT-S49 | Given check-in with actual 60 of 120, then PARTIAL with log of 60; actual 150 gives 422 ATTENDANCE_MINUTES_INVALID | Unit |
| EVT-S50 | Given an unregistered optional event attendee, when self check-in, then 422 EVENT_NOT_REGISTERED | Unit |
| EVT-S51 | Given an organizer bulk marks 40 rows with 2 on leave, then 38 saved, 2 rows EVENT_ATTENDEE_ON_LEAVE, HTTP 200 | Integration |
| EVT-S52 | Given the same bulk request sent twice, then one log per employee exists and no duplicate events are emitted | Integration |
| EVT-S53 | Given PRESENT changed to ABSENT, then the log is removed and registration stays (registered, absent) | Integration |
| EVT-S54 | Given attendance locked, when an employee checks in or edits the event log, then ATTENDANCE_LOCKED / WORKLOG_EVENT_LOG_LOCKED | Integration |
| EVT-S55 | Given unlock without reason, then 422 ATTENDANCE_UNLOCK_REASON_REQUIRED; with reason then unlocked and audited | Integration |
| EVT-S56 | Given a future session, then admin marking gives 422 ATTENDANCE_SESSION_NOT_STARTED | Unit |
| EVT-S57 | Given a cancelled session, then 422 EVENT_SESSION_CANCELLED | Unit |
| EVT-S58 | Given a walk-in added by an admin, then registration source ADMIN, attendance saved, audit row | Integration |
| EVT-S59 | Given a developer calling the admin bulk endpoint, then 403 | Integration |
| EVT-S60 | Given a manager (no attendance permission) at check-in, then 403 and the card is hidden | Integration |
| EVT-S61 | Given 501 rows, then 422 ATTENDANCE_BATCH_TOO_LARGE | Unit |
| EVT-S62 | Given the admin table, when selecting rows and bulk marking, then per-row results render and failed rows stay selected | Component |
| EVT-S63 | Given an employee registers, attends, and sees the activity log in My Day | E2E |

---

## EVT-05: Auto-create activity logs for attendees (X, backend)

**Purpose.** Turn confirmed attendance into activity work logs automatically, exactly once, and keep them correct when attendance, schedule or the event changes.

**Actors and permissions.** System (no direct caller). Triggered by EVT-04 attendance changes and EVT-06 cancel and reschedule. The log is owned by the attendee and carries `source=EVENT`, `eventSessionId`.

**Sequence diagram (no screen)**

```mermaid
sequenceDiagram
  participant AT as AttendanceService
  participant EL as EventLogService
  participant LK as Timesheet lock check
  participant WL as WorkLogService (system path)
  participant DB as work_logs (unique eventSessionId+employeeId)
  participant OB as Outbox
  AT->>EL: AttendanceChanged(session, emp, status, minutes)
  EL->>EL: desired = PRESENT: session minutes, PARTIAL: actual, else none
  EL->>DB: find log by (session, emp), including soft-deleted
  alt desired none and log exists
    EL->>LK: week locked?
    LK-->>EL: yes -> mark BLOCKED_LOCKED, stop
    EL->>WL: soft delete (SYSTEM actor)
  else desired and no log
    EL->>LK: locked?
    LK-->>EL: yes -> BLOCKED_LOCKED, notify manager
    EL->>WL: create (activity target, category from type, minutes, workDate)
    WL-->>EL: ok or FAILED with code
  else desired and log exists
    EL->>WL: update minutes/date only if different
  end
  EL->>OB: notification if FAILED or BLOCKED
```

**Business rules and validations**
1. Idempotency key: unique index on `(eventSessionId, employeeId)` for non-deleted EVENT logs. The operation is upsert. Reprocessing the same message, retries and double marking never create two logs. A soft-deleted log is revived (cleared `deletedAt`) instead of inserting a duplicate.
2. Minutes: PRESENT is the session duration (`EventDurationStrategy`), PARTIAL is `actualMinutes`; sessions longer than 24 h are impossible by EVT-02. Category comes from the activity type default; description is "Event: {title} ({session date})". `workDate` is the session local date.
3. A system log skips edit window, overlap and duplicate rules (it records facts), but obeys: week lock, daily hard cap and `CountsAsWork` flag copied from the type. If it would push the day over 1440 min the log is not created: `logStatus=FAILED`, code `WORKLOG_DAILY_LIMIT_EXCEEDED`, organizer and employee notified.
4. Day total above 10 h is allowed and raises no ack (the developer sees the usual indicator).
5. Overlap with the employee's own timed logs is not rejected; the log is flagged `overlapsManualLog=true` for display.
6. Locked week (SUBMITTED or APPROVED): no create, update or delete. `logStatus=BLOCKED_LOCKED`; manager of the employee is notified to return or unlock; a reconciliation job re-runs every hour for blocked rows and applies them once the week is open.
7. Mandatory events: the log is created only after attendance confirmation (not at registration).
8. Cancel (EVT-06): all EVENT logs of the session are soft-deleted (actor SYSTEM, reason EVENT_CANCELLED) in the same transaction as the cancellation, or the cancellation fails with `EVENT_LOGS_IN_LOCKED_PERIOD`.
9. Reschedule (EVT-06): logs are re-dated and re-timed by update (same row, same key); if the new date fails a rule for an attendee (leave, locked week, cap) that attendee's log is removed, attendance reset to PENDING and the attendee notified.
10. Employee deactivated after attendance: the log stays (history).
11. Every system change is audited with actor `SYSTEM` and the triggering attendance id.
12. Messages are processed in order per `(session, employee)` (per-key ordering) so a late PRESENT never overwrites a newer ABSENT.

**UI states.** No screen. Effects appear in My Day (event row with lock icon), Attendance tab Log column (Created, Blocked by timesheet lock, Failed) and notifications.

**API (internal contracts and admin read)**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| internal | `IEventLogService.Apply(AttendanceChanged)` | system | session, employee, status, minutes | logStatus | rule codes above |
| GET | /api/v1/events/{id}/sessions/{sid}/log-status | events.attendance.mark (all) | none | per employee logStatus, code | `FORBIDDEN` |
| POST | /api/v1/events/{id}/sessions/{sid}/logs/reconcile | events.attendance.mark (all) | none | counts | `EVENT_SESSION_CANCELLED` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S64 | Given PRESENT for a 120-min session, then exactly one EVENT log of 120 min on the session date with the type's category | Integration |
| EVT-S65 | Given the same AttendanceChanged message delivered 3 times, then still one log and one audit "created" row | Integration |
| EVT-S66 | Given PRESENT then ABSENT, then the log is soft-deleted by SYSTEM; PRESENT again revives the same row (no second row) | Integration |
| EVT-S67 | Given PARTIAL with 60 minutes, then log minutes 60; later changed to 90 updates the same row | Integration |
| EVT-S68 | Given the employee's week is APPROVED, when attendance is marked, then logStatus BLOCKED_LOCKED, no log, manager notified | Integration |
| EVT-S69 | Given BLOCKED_LOCKED and the week later unlocked, when the reconcile job runs, then the log is created once | Integration |
| EVT-S70 | Given 1400 min already logged and a 120-min event, then log not created, logStatus FAILED with WORKLOG_DAILY_LIMIT_EXCEEDED, notifications sent | Integration |
| EVT-S71 | Given 540 min already logged, when a 120-min event log is created, then it is created (no ack needed) and the day shows over-10h | Integration |
| EVT-S72 | Given an overlapping timed manual log, then the event log is created with overlapsManualLog=true | Unit |
| EVT-S73 | Given event cancelled, then all session logs soft-deleted in the same transaction; with one locked week the cancel fails EVENT_LOGS_IN_LOCKED_PERIOD and nothing changes | Integration |
| EVT-S74 | Given reschedule to a date on which one attendee has full-day leave, then that attendee's log is removed and notified, others re-dated | Integration |
| EVT-S75 | Given two messages for one key out of order (ABSENT then late PRESENT), then final state follows the later attendance version | Unit |
| EVT-S76 | Given a mandatory event with registration but no attendance, then no log exists | Integration |
| EVT-S77 | Given a multi-day offsite with 3 sessions, then three logs, one per date, each by session duration | Integration |
| EVT-S78 | Given an activity type with CountsAsWork=false, then the log carries the flag and does not count toward timesheet expected hours | Unit |
| EVT-S79 | Given an attendee deactivated after the event, then the log remains and reports keep it | Integration |

---

## EVT-06: Cancel and reschedule with log clean-up and notifications

**Purpose.** Change or cancel sessions after people registered, and keep registrations, logs and notifications consistent.

**Actors and permissions.** `events.manage` (ADM), scope all.

**Wireframe: Cancel / Reschedule dialogs on Event detail**

```text
| [Reschedule session v]  [Cancel session v]  [Cancel whole event]  (PermissionGate manage)|
+------------------------- [ConfirmDialog] Reschedule session ------------------------+
| Session: 18 Dec 15:00-17:00      New date [DatePicker] New start [..] New end [..]    |
| Impact preview: 40 registered | 3 conflict with other events | 2 on leave | 5 logs to move |
| Reason* [................................]   [x] Notify attendees                      |
| Warning list (ack): "2 employees have approved leave on the new date"   [Cancel][Confirm]|
+------------------------- [ConfirmDialog] Cancel -----------------------------------+
| Reason* [....]  "5 activity logs will be removed. This cannot be undone."  [Back][Cancel event]|
| Blocked state: "2 logs are in locked timesheets: ask managers to unlock" [list]        |
```

**Flow**

```mermaid
flowchart TD
  A[Admin opens dialog] --> B[GET impact preview]
  B --> C[Confirm with reason]
  C --> D{Session not already cancelled? reschedule: not past session end?}
  D -- no --> E[409/422 code]
  D -- yes --> F{Any affected log in locked week?}
  F -- yes --> G[422 EVENT_LOGS_IN_LOCKED_PERIOD list]
  F -- no --> H[Tx: update session/event, clean or move logs via EVT-05, registrations, audit]
  H --> I[Outbox: notify registrants, organizer]
  I --> J[200 + summary]
```

**Business rules and validations**
1. Reason required (3..500, `EVENT_REASON_REQUIRED`).
2. Cancel session: only SCHEDULED sessions (`EVENT_SESSION_CANCELLED` if repeated). If all sessions end up cancelled the event becomes CANCELLED; cancelling the whole event cancels every SCHEDULED session. A session that already ended with attendance marked cannot be cancelled (`EVENT_SESSION_ALREADY_HELD`); use attendance correction (EVT-04).
3. Reschedule: only SCHEDULED sessions; new times obey EVT-02 rules (past date, working hours, session overlap). A session whose attendance is locked cannot be rescheduled (`ATTENDANCE_LOCKED`).
4. On reschedule, for each registered employee the new slot is evaluated: overlap with another registered event, approved leave, holiday or weekly off. Those registrations are kept but marked `needsAttention`; the employee is told and may opt out until the deadline (a mandatory event keeps them; leave days are EXCUSED).
5. Reschedule where attendance already exists (rare: moved after start): logs are moved per EVT-05 rule 9.
6. Cancel removes logs (EVT-05 rule 8) and sets registrations `CANCELLED_BY_EVENT`. Locked-week logs block the operation entirely (atomic).
7. Notifications go through the outbox after commit (in-app and email), one per attendee per operation, deduplicated by `(operationId, employeeId)` so retries never double send.
8. Re-cancelling a cancelled event is `EVENT_ALREADY_CANCELLED` (409). Reschedule of a cancelled event is `EVENT_CANCELLED`.
9. After reschedule the registration deadline is shifted if it would fall after the new first session start.
10. Audit row records old and new schedule and the number of logs affected.
11. Stale `rowVersion` gives `CONCURRENCY_CONFLICT`.

**UI states.** Loading preview spinner. Empty: preview with zero impact says "No registrations". Error with code. Forbidden: actions hidden. Stale: dialog shows "Event changed, reload".

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/events/{id}/sessions/{sid}/impact?newStart=&newEnd= | events.manage | optional new schedule | counts and lists | `EVENT_SESSION_CANCELLED` |
| POST | /api/v1/events/{id}/sessions/{sid}/reschedule | events.manage | date, times, reason, acks, rowVersion | 200 summary | `EVENT_REASON_REQUIRED`, `ATTENDANCE_LOCKED`, `EVENT_LOGS_IN_LOCKED_PERIOD`, EVT-02 codes |
| POST | /api/v1/events/{id}/sessions/{sid}/cancel | events.manage | reason, rowVersion | 200 summary | `EVENT_SESSION_ALREADY_HELD`, `EVENT_LOGS_IN_LOCKED_PERIOD` |
| POST | /api/v1/events/{id}/cancel | events.manage | reason, rowVersion | 200 summary | `EVENT_ALREADY_CANCELLED`, `EVENT_LOGS_IN_LOCKED_PERIOD` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S80 | Given 40 registrants and 5 attended logs, when cancelling the event, then 5 logs soft-deleted, 40 registrations CANCELLED_BY_EVENT, 40 notifications queued once | Integration |
| EVT-S81 | Given a locked week holding one log, when cancelling, then 422 EVENT_LOGS_IN_LOCKED_PERIOD and nothing changes | Integration |
| EVT-S82 | Given a reschedule to a new date, then the session moves, registrations remain, deadline adjusts if needed, notifications queued | Integration |
| EVT-S83 | Given reschedule onto a date where 2 attendees have approved leave, then both flagged needsAttention (mandatory: EXCUSED) and notified | Integration |
| EVT-S84 | Given reschedule that overlaps another event an attendee is registered for, then that attendee is flagged and told | Integration |
| EVT-S85 | Given an attended session being rescheduled, then logs are re-dated (same rows) via EVT-05 | Integration |
| EVT-S86 | Given a past session with attendance marked, when cancelling it, then 422 EVENT_SESSION_ALREADY_HELD | Unit |
| EVT-S87 | Given a cancelled event, when cancelling again, then 409 EVENT_ALREADY_CANCELLED; reschedule gives EVENT_CANCELLED | Unit |
| EVT-S88 | Given the cancel request retried after a timeout, then no duplicate notifications and same result | Integration |
| EVT-S89 | Given a reason of 2 characters, then 422 EVENT_REASON_REQUIRED | Unit |
| EVT-S90 | Given only one of three sessions cancelled, then the event stays PUBLISHED; all three cancelled gives CANCELLED | Unit |
| EVT-S91 | Given a non-admin, then 403 | Integration |
| EVT-S92 | Given the Cancel dialog, then it shows log count and locked-period blockers from the impact preview, and Confirm is disabled until a reason is typed | Component |
| EVT-S93 | Given an admin reschedules, an attendee sees the new time in the calendar and the notification | E2E |

---

## EVT-07: Participation roles (P2)

**Purpose.** Record how each person took part (Participant, Organizer, Performer, Volunteer) so effort is classified correctly and reported separately from plain attendance.

**Actors and permissions.** `events.manage` (ADM) assigns roles and adds participants. Employees see their own role. `events.view` for read.

**Wireframe: Participants tab (Event detail)**

```text
| [DataTable] Participants (42)           [+ Add participant] [Import from team]          |
| Employee | Team | Role v                          | Source    | Status     | Action      |
| A. Rao   | Core | Organizer                       | ADMIN     | Registered | [Remove]    |
| B. Nair  | Core | Performer                       | SELF      | Registered | [Change role]|
| C. Das   | Ops  | Participant (default)           | SELF      | Registered |             |
| Role legend: Participant | Organizer | Performer | Volunteer      Filter [Role v]        |
| Add dialog: Employee* [search]  Role* [v]  [Cancel][Add] -> eligibility is overridden   |
```

**Flow**

```mermaid
flowchart TD
  A[Admin sets role or adds participant] --> B{Event editable: not cancelled}
  B -- no --> E1[422 EVENT_CANCELLED]
  B -- yes --> C{Attendance locked for any session of the employee?}
  C -- yes --> E2[422 ATTENDANCE_LOCKED]
  C -- no --> D[Upsert participation role, audit]
  D --> F{Existing EVENT logs?}
  F -- yes --> G[Update log participationRole only, minutes unchanged]
  F -- no --> H[Done]
```

**Business rules and validations**
1. Roles: `PARTICIPANT` (default), `ORGANIZER`, `PERFORMER`, `VOLUNTEER` (enum `ParticipationRole`). One role per (event, employee).
2. Admin can add an employee outside eligibility (source ADMIN); overlap and leave checks of EVT-03 still apply but as acknowledgeable warnings (admin decision).
3. Role changes are blocked once attendance for any session of that employee is locked (`ATTENDANCE_LOCKED`); before that they propagate to existing EVENT logs (role label only).
4. Reports (RPT-06) group time by role. ORGANIZER time is reported as event organisation, not attendance (scenario 24).
5. Preparation time (rehearsal, decoration, organizing) is logged manually (LOG-01) against an activity type and may reference `eventId` of an event where the employee holds a non-Participant role (`WORKLOG_EVENT_LINK_INVALID` otherwise), dated up to 90 days before the first session or until 14 days after the last.
6. Removing a participant with attendance marked is not allowed (`EVENT_ATTENDANCE_ALREADY_MARKED`); without attendance the registration becomes OPTED_OUT with source ADMIN and the person is notified. Mandatory events: removal is `EVENT_OPT_OUT_NOT_ALLOWED`.
7. Seats: Organizer and Volunteer roles count toward capacity unless the admin ticks "not counted" (default counted).
8. Role assignments are audited.

**UI states.** Loading, Empty ("No participants yet"), Error, Forbidden (tab hidden without `events.manage`; employees see only their own role chip), Stale `CONCURRENCY_CONFLICT`.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/events/{id}/participants?role=&page= | events.manage | filters | paged | `FORBIDDEN` |
| POST | /api/v1/events/{id}/participants | events.manage | employeeId, role, acks | 201 | `EVENT_CANCELLED`, `EVENT_CAPACITY_REACHED`, `WARNINGS_REQUIRE_ACK` |
| PATCH | /api/v1/events/{id}/participants/{employeeId} | events.manage | role, rowVersion | 200 | `ATTENDANCE_LOCKED`, `CONCURRENCY_CONFLICT` |
| DELETE | /api/v1/events/{id}/participants/{employeeId} | events.manage | none | 204 | `EVENT_ATTENDANCE_ALREADY_MARKED`, `EVENT_OPT_OUT_NOT_ALLOWED` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| EVT-S94 | Given a registered participant, when set to ORGANIZER, then role saved, audit row, existing log gets role label with minutes unchanged | Integration |
| EVT-S95 | Given attendance locked, when changing role, then 422 ATTENDANCE_LOCKED | Integration |
| EVT-S96 | Given an employee outside eligibility, when added by admin, then registered source ADMIN | Integration |
| EVT-S97 | Given the added employee has overlapping registered event, then warning ack required, 201 after ack | Integration |
| EVT-S98 | Given a non-admin, when changing roles, then 403 | Integration |
| EVT-S99 | Given a Performer logging rehearsal with eventId, then accepted; a plain Participant gets WORKLOG_EVENT_LINK_INVALID | Integration |
| EVT-S100 | Given remove on an attended participant, then 422 EVENT_ATTENDANCE_ALREADY_MARKED | Unit |
| EVT-S101 | Given a mandatory event, when removing a participant, then 422 EVENT_OPT_OUT_NOT_ALLOWED | Unit |
| EVT-S102 | Given the role filter, when Volunteer is chosen, then only volunteers show and the count matches the header | Component |
