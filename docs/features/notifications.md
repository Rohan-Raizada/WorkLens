# NTF: Notifications (NTF-01 .. NTF-03)

One producer API, two channels. Domain code calls `INotificationPublisher.PublishAsync(NotificationRequest)`; the publisher fans out per recipient, consults preferences (NTF-03), writes the **in-app row** and the **outbox email row** in the **same database transaction** as the business change. Nothing else ever sends mail or writes notifications directly.

## Module conventions

### Notification type catalog (single `NotificationType` enum + `NotificationCatalog` metadata; no strings in code)
| Type | Recipient | Trigger | In-app | Email | Locked (cannot be turned off) |
|---|---|---|---|---|---|
| `AccountCreated` | new employee | EMP-02 (only when an email provider is configured; never contains the password) | no | optional | yes |
| `PasswordReset` | user | AUTH-03 | no | yes | yes |
| `PasswordChanged` | user | AUTH-04 | yes | yes | yes |
| `AccountLocked` | user | AUTH-05 | no | yes | yes |
| `TaskAssigned` | assignee | TSK-04 | yes | yes | no |
| `TaskOverrun` | manager | log pushes actual over 120% of estimate | yes | yes | no |
| `BlockerRaised` | manager, blocker owner | BLK-01 | yes | yes | no |
| `BlockerEscalated` | manager | BLK-03 | yes | yes | **yes** |
| `BlockerResolved` | raiser, manager | BLK-04 | yes | no | no |
| `LeaveSubmitted` | approving manager | LVE-02 | yes | yes | no |
| `LeaveDecided` | applicant | LVE-03 | yes | yes | **yes** |
| `TimesheetSubmitted` | approving manager | TMS-01 | yes | yes | no |
| `TimesheetReturned` | developer | TMS-02 | yes | yes | **yes** |
| `TimesheetApproved` | developer | TMS-02 | yes | no | no |
| `TimesheetUnlocked` | developer | TMS-03 | yes | yes | **yes** |
| `EventPublished` | eligible employees | EVT-02 | yes | yes | no |
| `EventCancelled`, `EventRescheduled` | registrants | EVT-06 | yes | yes | **yes** |
| `EventReminder` | registrants | job, 1 day before | yes | yes | no |
| `MissingLogReminder` | developer | LOG-07 job | yes | yes | no |
| `ExportReady` | requester | RPT-07 | yes | no | no |

Categories for grouping in the UI: Account, Tasks, Blockers, Leave, Timesheets, Events, Reminders, Exports.

### Shared components
[PageHeader], [DataTable] (preferences matrix), [FilterBar], [EmptyState], [StatusBadge], [Toggle], [Toast], [Skeleton], [PermissionGate], [NotificationBell] (shell widget).

### Common error codes
`UNAUTHENTICATED`, `FORBIDDEN`, `RESOURCE_NOT_FOUND`, `VALIDATION_FAILED`, `NOTIFICATION_TYPE_UNKNOWN`, `NOTIFICATION_PREFERENCE_LOCKED`.

---

## NTF-01 In-app notification centre

### 1. Purpose
A bell with an unread count in the app shell and a `/notifications` page where each user reads, filters and clears their own notifications, with deep links to the item concerned.

### 2. Actors and permissions
`notifications.view`, scope **self**. All write actions here (mark read, dismiss) act only on the caller's own rows; there is no separate write permission in the catalog (assumption noted). Another user's notification id returns **404**, never 403, so ids cannot be probed.

### 3. Wireframe
```text
 App shell header:                       ( Bell 3 )   <- [NotificationBell], badge = unread
 Dropdown (click bell, last 8):
 +----------------------------------------------------+
 | Notifications                    Mark all as read  |
 |----------------------------------------------------|
 | * Timesheet returned                      2 min ago|
 |   Week of 30 Nov: "Please split the 8 h entry"     |
 | * Blocker escalated: API-42               1 h ago  |
 |   Open for 3 working days                          |
 |   Leave approved (14-15 Dec)             Yesterday |
 |----------------------------------------------------|
 |                  See all notifications             |
 +----------------------------------------------------+

 /notifications
+------------------------------------------------------------------------------------+
| [PageHeader] Notifications                  ( Mark all as read )  ( Preferences )  |
| [FilterBar] [All | Unread]  Category [ All v ]  Date [ Last 30 days v ]             |
+------------------------------------------------------------------------------------+
| [DataTable] (rows are clickable, unread = bold with dot)                           |
|  * Timesheet returned   Week of 30 Nov: "Please split..."      2 min ago    [x]    |
|  * Blocker escalated    API-42 open for 3 working days         1 h ago      [x]    |
|    Leave approved       14-15 Dec casual leave                 Yesterday    [x]    |
|    Export ready         Utilization Dec (CSV)   [Download]     2 days ago   [x]    |
|                                                  < 1 2 3 >  25 per page v          |
+------------------------------------------------------------------------------------+
 Empty: [EmptyState] "You are all caught up"      Error: banner + Retry
```

### 4. Flow
```mermaid
flowchart TD
  A[Domain action, e.g. timesheet returned] --> B[INotificationPublisher in same transaction]
  B --> C[Resolve recipients, filter by preferences]
  C --> D[Insert Notification row with DedupKey]
  D --> E{duplicate DedupKey?}
  E -- yes --> F[Skip silently]
  E -- no --> G[Commit]
  G --> H[Bell polls unread-count every 60 s while tab visible]
  H --> I{count changed?}
  I -- yes --> J[Update badge, refetch dropdown on open]
  I -- no --> K[304 Not Modified]
  J --> L[User clicks item]
  L --> M[POST read then navigate to validated relative link]
```

### 5. Business rules and validations
1. **Schema:** `Notification(Id GUIDv7, RecipientId, Type, TitleKey, BodyKey, ParamsJson, Link, EntityType, EntityId, DedupKey, CreatedUtc, ReadUtc null, DismissedUtc null)`. Index `(RecipientId, DismissedUtc, ReadUtc, CreatedUtc DESC)`; unique `(RecipientId, DedupKey)` where DedupKey not null.
2. **Content is keys plus params**, rendered client-side through i18n (PLT-15). A server-side English fallback is stored only for email. Text is rendered as text, never as HTML; params are escaped.
3. **Links** are relative app routes matched against an allowlist of route patterns (`/timesheets/{weekStart}`, `/blockers/{id}`, ...). Anything starting with `//`, a scheme, or not in the allowlist is rejected at publish time `NOTIFICATION_LINK_INVALID`.
4. **Unread count:** `GET /notifications/unread-count` returns `{count}` capped display "99+" in the UI, with `ETag` so unchanged polls return 304. Polling 60 s, paused when `document.hidden`, resumed with an immediate fetch on focus. Server push (SignalR) is a P3 swap behind the same client hook.
5. **List:** newest first, `unreadOnly`, `category`, `from/to`, page size default 25, max 50. Dismissed items are excluded.
6. **Mark read** is idempotent (`ReadUtc` set once). **Mark all read** takes `beforeUtc` (the newest item the client has seen) so notifications arriving during the click are not silently marked.
7. **Dismiss** (`DELETE`) is a soft delete of the caller's own row.
8. Clicking an item whose target was deleted or is now forbidden: the link target shows 404/403 normally; the notification is still marked read. The centre never reveals target data beyond the stored params.
9. **Dedup keys** prevent floods: `BlockerEscalated:{blockerId}:{date}`, `MissingLogReminder:{employeeId}:{date}`, `EventReminder:{eventId}:{employeeId}`; the same key for the same recipient inserts once.
10. **Retention:** read or dismissed rows purged after 90 days, unread after 180 days (PLT-08 job, batched deletes of 1,000). Per-user cap 2,000 rows; the oldest read rows are purged first.
11. **Fan-out limit:** one publish may target at most 5,000 recipients (event for all staff); larger fans are chunked by the dispatcher.
12. Recipient must be an active user; notifications for deactivated users are dropped.
13. Accessibility: bell is a button with `aria-label="Notifications, 3 unread"`; new count announced via `aria-live="polite"`; dropdown is keyboard operable; unread is not conveyed by colour alone (dot plus visually hidden "unread").

### 6. UI states
| State | Behaviour |
|---|---|
| Loading | skeleton rows; the bell shows the last known count |
| Empty | "You are all caught up" |
| Error | banner + Retry; the bell keeps the last count and shows no badge flicker |
| Forbidden | no `notifications.view`: bell hidden by [PermissionGate], route shows 403 |
| Partial / stale | offline: banner "Showing saved notifications", polling retries with backoff |

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/notifications | `notifications.view` | `unreadOnly`, `category`, `from`, `to`, paging | `{items[{id,type,titleKey,bodyKey,params,link,createdUtc,readUtc}],page,totalCount,unreadCount}` | VALIDATION_FAILED, PAGE_SIZE_TOO_LARGE |
| GET | /api/v1/notifications/unread-count | `notifications.view` | `If-None-Match` | `{count}` or 304 | - |
| POST | /api/v1/notifications/{id}/read | `notifications.view` | - | 204 (idempotent) | RESOURCE_NOT_FOUND |
| POST | /api/v1/notifications/read-all | `notifications.view` | `{beforeUtc}` | `{marked}` | VALIDATION_FAILED |
| DELETE | /api/v1/notifications/{id} | `notifications.view` | - | 204 | RESOURCE_NOT_FOUND |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| NTF-S01 | Given a timesheet is returned, when the transaction commits, then the developer has one unread TimesheetReturned notification and the manager has none | Integration |
| NTF-S02 | Given the business transaction rolls back, then no notification row exists | Integration |
| NTF-S03 | Given user A requests user B's notification id, then 404 and B's row is unchanged | Integration |
| NTF-S04 | Given the same DedupKey published twice for one recipient, then one row exists | Integration |
| NTF-S05 | Given unread-count unchanged, when polled with If-None-Match, then 304 | Integration |
| NTF-S06 | Given mark-read called twice, then ReadUtc is set once and both calls return 204 | Unit |
| NTF-S07 | Given read-all with beforeUtc, when a new item arrived after it, then the new item stays unread | Integration |
| NTF-S08 | Given a link `//evil.example/x` or `javascript:...`, then publish throws NOTIFICATION_LINK_INVALID | Unit |
| NTF-S09 | Given a param containing `<script>`, then the UI renders it as literal text | Component |
| NTF-S10 | Given a deactivated recipient, then no row is created | Unit |
| NTF-S11 | Given rows past retention, when the purge job runs, then only those are deleted, in batches, and newer rows remain | Integration |
| NTF-S12 | Given 3 unread, then the bell shows 3 with accessible name "Notifications, 3 unread"; given 120, it shows 99+ | Component |
| NTF-S13 | Given the tab is hidden, then polling stops; on focus, one immediate refresh occurs | Component |
| NTF-S14 | Given clicking an item, then it is marked read and the router navigates to its link | Component |
| NTF-S15 | Given no notifications, then the empty state "You are all caught up" renders | Component |
| NTF-S16 | Given an event cancelled with 3 registrants, then each gets one EventCancelled notification and non-registrants none | Integration |
| NTF-S17 | Given a returned timesheet in a browser, the developer sees the badge increment without reload and opens the linked week | E2E |

---

## NTF-02 Email notifications through a transactional outbox

### 1. Purpose
Reliable, exactly-recorded, at-least-once email delivery that never blocks or loses a business transaction: the email row commits with the business change; a background dispatcher sends it with retries and dead-lettering.

### 2. Actors and permissions
System feature, no end-user screen. Actors: producing services, `OutboxDispatcher` (hosted service), `IEmailSender`. Operational read access: `audit.view` can list outbox failures; retry needs `settings.manage` (assumption: no dedicated ops permission in the catalog). Scope: all.

### 3. Sequence diagram (no screen)
```mermaid
sequenceDiagram
  participant S as Service (e.g. TimesheetService)
  participant P as NotificationPublisher
  participant DB as SQL Server
  participant D as OutboxDispatcher
  participant T as TemplateRenderer
  participant M as SMTP provider
  S->>P: PublishAsync(TimesheetReturned, recipient)
  P->>DB: BEGIN tx (shared with business change)
  P->>DB: INSERT Notification (in-app) if pref allows
  P->>DB: INSERT OutboxMessage(Pending, DedupKey) if pref allows
  S->>DB: UPDATE Timesheet status
  DB-->>S: COMMIT
  loop every 10 s
    D->>DB: claim batch: TOP 20 Pending/Failed due, UPDLOCK READPAST, set Processing, LockedUntil=+5 min
    D->>T: render subject, html, text from template key + payload snapshot
    D->>M: send (Message-Id = OutboxMessage.Id)
    alt 2xx accepted
      D->>DB: Status=Sent, SentUtc, scrub secrets
    else transient error (timeout, 4xx, 5xx)
      D->>DB: Attempts+1, Status=Failed, AvailableAtUtc=now+backoff
    else permanent error (invalid recipient 550)
      D->>DB: Status=DeadLettered, LastError
    end
  end
```

### 4. Flow (message state machine)
```mermaid
flowchart TD
  A[Pending] -->|claimed| B[Processing]
  B -->|sent| C[Sent]
  B -->|transient error and attempts < 6| D[Failed, retry later with backoff]
  D -->|due| B
  B -->|permanent error or attempts = 6| E[DeadLettered]
  B -->|lock expired, dispatcher crashed| A
  E -->|ops retry endpoint| A
  C -->|retention 30 d| F[Purged]
  E -->|retention 90 d| F
```

### 5. Business rules and validations
1. **Atomicity:** `OutboxMessage` is inserted by the publisher through the same `DbContext`/transaction as the business change. Publishing outside a transaction is rejected by a Roslyn/architecture test (`IEmailSender` is internal to Infrastructure; only the dispatcher references it).
2. **Schema:** `OutboxMessage(Id GUIDv7, Type, TemplateKey, PayloadJson, EncryptedSecretsJson null, ToAddress, DedupKey null, Status, Attempts, AvailableAtUtc, LockedUntilUtc, CreatedUtc, SentUtc, LastError)`. Indexes: `(Status, AvailableAtUtc) INCLUDE (Id)` for claiming; unique `(DedupKey)` where not null; `(CreatedUtc)` for purge.
3. **Claiming:** `SELECT TOP (@BatchSize) ... WITH (UPDLOCK, READPAST, ROWLOCK) WHERE Status IN (Pending, Failed) AND AvailableAtUtc <= @now`, then `Status=Processing, LockedUntilUtc=@now+5 min`. Multiple instances of the app can run the dispatcher safely. Rows stuck in Processing past `LockedUntilUtc` are reclaimed.
4. **Delivery semantics: at least once.** A crash after SMTP accept but before the status update causes a resend; mitigated by `Message-Id = <outbox-id>@worklens` (providers and clients dedupe) and by keeping the window small. Documented, accepted.
5. **Retry:** attempt delays 1 min, 5 min, 30 min, 2 h, 12 h (`BackoffMinutes` config); max attempts 6, then `DeadLettered`. Jitter +-10%. Permanent SMTP errors (5xx recipient/mailbox) dead-letter immediately.
6. **Idempotent enqueue:** `DedupKey` (for example `TimesheetReturned:{timesheetId}:{version}`); a duplicate insert is swallowed and returns the existing message id.
7. **Secrets:** password-reset tokens live in `EncryptedSecretsJson` encrypted with ASP.NET Core Data Protection (purpose `outbox.secrets`); never in `PayloadJson`, never logged. Scrubbed to null when `Sent` or `DeadLettered`. Logs show Id, type and status only (PLT-04 redaction).
8. **Templates:** one strongly typed model per `TemplateKey` (constants), HTML and plain-text parts, subject from a message key; embedded resources, rendered at send time from the payload snapshot with Scriban in strict mode (missing variable = error, message dead-lettered `TEMPLATE_RENDER_FAILED`). All model values HTML-encoded. Every template has a snapshot test.
9. **Preferences:** the publisher checks NTF-03 at enqueue time; locked types ignore preferences. Preferences changed later do not recall already queued mail.
10. **Safety nets:** `Notifications:Email:RedirectAllTo` (non-prod: every mail goes to one inbox, original recipient in a header), `Notifications:Email:Enabled=false` (messages stay Pending, nothing sent), per-recipient cap of 20 non-security emails per hour (excess becomes in-app only, logged), dispatcher cap 30 sends/min.
11. **Config keys:** `Notifications:Email:Provider` (`Smtp | PickupDirectory | Disabled`), `Smtp:Host/Port/UseStartTls/Username/Password` (secret store), `FromAddress`, `FromName`, `ReplyTo`, `Outbox:BatchSize` (20), `Outbox:PollSeconds` (10), `Outbox:LockSeconds` (300), `Outbox:MaxAttempts` (6), `Outbox:BackoffMinutes` ([1,5,30,120,720]), `Outbox:SentRetentionDays` (30), `Outbox:DeadLetterRetentionDays` (90).
12. **Health (PLT-11):** readiness stays Healthy, but a `outbox` check goes **Degraded** when the oldest due Pending message is older than 15 minutes or any message is DeadLettered in the last 24 h; the admin dashboard (DSH-03) surfaces the count.
13. Time: `AvailableAtUtc` is UTC; the dispatcher uses `TimeProvider` (testable clock).
14. Shutdown: the dispatcher honours the cancellation token, finishes the in-flight message, and releases locks it holds.

### 6. UI states
No screen. Operational view: admin dashboard card (DSH-03) and the read-only list below; empty "No failed emails"; error banner with Retry; forbidden without `audit.view`.

### 7. API (operational)
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/admin/outbox | `audit.view` | `status`, `from`, `to`, paging | messages without payload or secrets | VALIDATION_FAILED |
| POST | /api/v1/admin/outbox/{id}/retry | `settings.manage` | - | 202 | OUTBOX_NOT_RETRYABLE, RESOURCE_NOT_FOUND |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| NTF-S18 | Given a business transaction that rolls back, then no OutboxMessage exists | Integration |
| NTF-S19 | Given a committed publish, then exactly one Pending message exists with the right template key and recipient | Integration |
| NTF-S20 | Given the same DedupKey published twice, then one message exists | Integration |
| NTF-S21 | Given SMTP accepts, then Status=Sent, SentUtc set, secrets scrubbed | Integration |
| NTF-S22 | Given a transient SMTP failure, then Attempts=1, Status=Failed, AvailableAtUtc = now + 1 min (+-10%) | Unit |
| NTF-S23 | Given attempts 1..5 failing, then the delays are 1, 5, 30, 120, 720 minutes and the sixth failure dead-letters | Unit |
| NTF-S24 | Given an SMTP 550 invalid mailbox, then the message is DeadLettered at once | Unit |
| NTF-S25 | Given two dispatcher instances and 100 pending messages, then each message is sent exactly once (no overlap) | Integration |
| NTF-S26 | Given a dispatcher that crashed holding Processing rows, when LockedUntil passes, then the rows are claimed again | Integration |
| NTF-S27 | Given a password-reset message, then the token is absent from PayloadJson and logs, present only encrypted, and cleared after Sent | Integration |
| NTF-S28 | Given a template with a missing variable, then the message is dead-lettered TEMPLATE_RENDER_FAILED and the dispatcher continues with the next message | Unit |
| NTF-S29 | Given a name with `<b>` markup, then the HTML body encodes it | Unit |
| NTF-S30 | Given RedirectAllTo is set, then the SMTP recipient is the redirect address and the original is in `X-Original-To` | Unit |
| NTF-S31 | Given Enabled=false, then messages stay Pending and none are sent | Integration |
| NTF-S32 | Given the user disabled email for TaskAssigned, then no outbox row; given the type is locked (TimesheetReturned), the row is created regardless | Integration |
| NTF-S33 | Given a recipient with 20 non-security emails in the last hour, then the 21st is not queued (in-app only) while a PasswordReset still is | Unit |
| NTF-S34 | Given the oldest pending is 16 min old, then the health check reports Degraded | Unit |
| NTF-S35 | Given a DeadLettered message, when an authorised admin retries, then it becomes Pending with Attempts reset; a Sent message returns OUTBOX_NOT_RETRYABLE | Integration |
| NTF-S36 | Given retention elapsed, then Sent rows older than 30 d and DeadLettered older than 90 d are purged | Integration |
| NTF-S37 | Given the application stops, then the in-flight message completes and no row remains Processing | Integration |

---

## NTF-03 Notification preferences

### 1. Purpose
Let each user choose, per notification type, whether they get it in-app and/or by email, while security and time-critical types stay locked on. Priority P3.

### 2. Actors and permissions
`notifications.view`, scope self (assumption: no `notifications.manage` code in the catalog). Only types relevant to the user's permissions are listed (for example approval notifications only for holders of `leaves.approve` / `timesheets.approve`).

### 3. Wireframe
```text
+------------------------------------------------------------------------------------+
| [PageHeader] Notification preferences                       ( Reset to defaults )  |
+------------------------------------------------------------------------------------+
| [DataTable]                                          In-app        Email           |
| Tasks                                                                              |
|   Task assigned to me                              [Toggle ON]   [Toggle ON]       |
|   Task over estimate (managers)                    [Toggle ON]   [Toggle OFF]      |
| Blockers                                                                           |
|   Blocker raised on my team                        [Toggle ON]   [Toggle ON]       |
|   Blocker escalated                                [Toggle ON*]  [Toggle ON*]      |
| Timesheets                                                                         |
|   Timesheet returned                               [Toggle ON*]  [Toggle ON*]      |
|   Timesheet approved                               [Toggle ON]   [Toggle OFF]      |
| Reminders                                                                          |
|   Missing log reminder                             [Toggle ON]   [Toggle OFF]      |
|   * Locked: required for security or time-critical changes                         |
|                                                          ( Save changes )          |
+------------------------------------------------------------------------------------+
```

### 4. Flow
```mermaid
flowchart TD
  A[Open preferences] --> B[GET effective matrix for this user]
  B --> C[Toggle cells]
  C --> D[Save]
  D --> E{Server validation}
  E -- unknown type --> F[422 NOTIFICATION_TYPE_UNKNOWN]
  E -- locked cell turned off --> G[422 NOTIFICATION_PREFERENCE_LOCKED]
  E -- not applicable to user --> H[422 VALIDATION_FAILED]
  E -- ok --> I[Upsert only changed cells, audit, invalidate cache]
  I --> J[Toast Saved]
```

### 5. Business rules and validations
1. Preference row `(UserId, Type, Channel{InApp,Email}, Enabled)`; **absence = default** from `NotificationCatalog`, so new notification types need no data migration.
2. Locked types (`IsLocked` in the catalog) cannot be set off on any channel they use; attempt: `NOTIFICATION_PREFERENCE_LOCKED` (422), nothing saved (atomic).
3. Channels a type does not use are not listed and cannot be set (for example `ExportReady` email).
4. A type not applicable to the user (missing the underlying permission) cannot be set: `VALIDATION_FAILED` on that field.
5. The PUT carries **only changed cells**; unchanged defaults are not stored. Setting a cell back to its default deletes the row.
6. Effective immediately for new events; already queued emails are not recalled.
7. If a user loses the underlying permission later, stored preferences are retained but ignored.
8. Preferences are audited (ADT-02) and cached per user for 5 minutes (evicted on save); the publisher reads them in one batched query per fan-out, never per recipient.
9. Reset to defaults deletes all the user's preference rows.

### 6. UI states
Loading skeleton; Empty n/a (defaults always show); Error banner + Retry; Forbidden 403 page; Partial: saving fails for one cell group -> whole save fails (atomic) with field-level errors; offline: Save disabled with notice.

### 7. API
| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/notifications/preferences | `notifications.view` | - | `[{type,category,channels[{channel,enabled,locked}]}]` | - |
| PUT | /api/v1/notifications/preferences | `notifications.view` | `[{type,channel,enabled}]` (changed cells) | 200 effective matrix | NOTIFICATION_TYPE_UNKNOWN, NOTIFICATION_PREFERENCE_LOCKED, VALIDATION_FAILED |
| DELETE | /api/v1/notifications/preferences | `notifications.view` | - | 204 (reset) | - |

### 8. Scenarios
| ID | Given / When / Then | Layer |
|---|---|---|
| NTF-S38 | Given a new user, then the matrix equals the catalog defaults with no stored rows | Unit |
| NTF-S39 | Given the user turns off email for TaskAssigned, then later task assignment creates an in-app row and no outbox row | Integration |
| NTF-S40 | Given an attempt to turn off BlockerEscalated, then 422 NOTIFICATION_PREFERENCE_LOCKED and nothing is saved | Unit |
| NTF-S41 | Given a batch of one valid and one locked change, then neither is saved | Integration |
| NTF-S42 | Given an unknown type string, then 422 NOTIFICATION_TYPE_UNKNOWN | Unit |
| NTF-S43 | Given a developer without leaves.approve, then LeaveSubmitted is not listed and cannot be set | Integration |
| NTF-S44 | Given a cell set back to its default, then its stored row is deleted | Unit |
| NTF-S45 | Given a fan-out to 500 recipients, then preferences are read in one batched query | Integration |
| NTF-S46 | Given another user's preferences, then they cannot be read or changed (operations always use the caller's id) | Integration |
| NTF-S47 | Given locked rows, then their toggles render checked and disabled with the explanatory footnote | Component |
| NTF-S48 | Given Reset to defaults, when confirmed, then all rows are removed and the matrix shows defaults | Component |
