# AUTH: Authentication, session, app shell and error pages

Features: AUTH-01 .. AUTH-06 (AUTH-06 includes the app shell and the 403/404/500/session-expired pages). Scenario IDs `AUTH-Snn` are numbered across the file.

## 0. Conventions used by every module spec

These apply to AUTH, EMP, PRJ, TSK and are referenced (not repeated) by the other module specs.

| Topic | Rule |
|---|---|
| Base path | `/api/v1`. JSON, camelCase, ISO-8601 UTC instants, `DateOnly` as `yyyy-MM-dd`. |
| Error envelope | RFC 9457 ProblemDetails plus `code` (UPPER_SNAKE_CASE, stable, from an `ErrorCodes` constants class mirrored to a generated TS file), `traceId`, and for validation `errors: { field: [code,...] }`. UI text comes from message keys per code, never from `title`/`detail`. |
| Common codes | `VALIDATION_FAILED` 400, `AUTH_UNAUTHENTICATED` 401, `PERMISSION_DENIED` 403, `RESOURCE_NOT_FOUND` 404, `CONCURRENCY_CONFLICT` 409, `PRECONDITION_REQUIRED` 428 (missing `If-Match`), `RATE_LIMITED` 429 (+`Retry-After`), `INTERNAL_ERROR` 500. |
| Not-found vs forbidden | A resource that exists but is outside the caller's data scope returns **404** (`RESOURCE_NOT_FOUND`), not 403, so existence is not leaked. 403 is only for a missing permission code. |
| Concurrency | Mutable aggregates expose `rowVersion`, sent as a strong `ETag`; updates require `If-Match`. Mismatch -> 409 `CONCURRENCY_CONFLICT`. |
| Soft delete | No entity in these modules is hard-deleted. `IsDeleted`, `DeletedAtUtc`, `DeletedBy`. Global query filter hides deleted rows. |
| Audit | Every write emits an `AuditEntry` (actor, action code, entity, entityId, old/new JSON, traceId, utc time) in the same transaction (ADT-02). Scenarios below say "audit entry" where the action code is part of the contract. |
| Paging | `page` (1-based, default 1), `pageSize` (default 25, allowed 10/25/50/100), `sort=field:asc|desc` (whitelist per endpoint; unknown field -> `VALIDATION_FAILED`). Response `{ items, page, pageSize, totalCount }`. |
| Team scope | "Team" for a manager = all direct and indirect reports (the reporting tree below them) plus members of teams the manager leads, resolved from **effective-dated** `EmployeeManagerAssignment` rows. A current manager sees a current report's whole history; a former manager sees only the dates the person reported to them. Implemented once in `ITeamScopeProvider` (returns employee ids with the allowed date ranges) and reused everywhere. |
| Office scope | Roles are assigned with a scope: organization-wide or specific offices. `IOfficeScopeProvider` restricts office-scoped holders (for example an HR user of one office) to employees, leave, holidays and events of their offices. Combined with team scope by union of what the caller's roles allow. |
| Strings | Role names never appear in rules or code. Frontend checks `can('permission.code')` only. All user-visible text uses message keys. |
| Test layers | Unit (domain/service, no IO), Integration (WebApplicationFactory + SQL Server container), Component (React Testing Library), E2E (Playwright). |

### Shared frontend components referenced in wireframes
`[PageHeader]`, `[FormField]`, `[PasswordField]` (show/hide, strength meter, caps-lock hint), `[DataTable]`, `[FilterBar]`, `[StatusBadge]`, `[ConfirmDialog]`, `[EmptyState]`, `[ErrorState]`, `[Skeleton]`, `[PermissionGate]`, `[ProtectedRoute]`, `[Toast]`, `[ConflictBanner]`, `[AppShell]`, `[NotificationBell]`, `[ErrorPage]`.

---

## AUTH-01 Email and password login, JWT access token

**1. Purpose.** Authenticate a user by email and password and establish a session: a 15-minute access token (kept in memory only) and a rotating refresh token in an httpOnly cookie.

**2. Actors and permissions.** Anonymous user. No permission code (public endpoint, rate limited). Data scope: self.

**3. Wireframe** (route `/login`; shared layout `[AuthLayout]` used by AUTH-01, 03, 04)

```text
+------------------------------------------------------------------------------------+
|                                    WorkLens                                        |
|                                                                                    |
|                     +----------------------------------------+                     |
|                     |  Sign in                               |                     |
|                     |                                        |                     |
|                     |  [FormField] Email                     |                     |
|                     |  [ name@company.com                 ]  |                     |
|                     |  [FormField] Password                  |                     |
|                     |  [PasswordField ************  (eye) ]   |                     |
|                     |  ! Caps Lock is on                     |                     |
|                     |                                        |                     |
|                     |                                        |                     |
|                     |  [Alert: error banner, role=alert]     |                     |
|                     |  "Email or password is incorrect, or   |                     |
|                     |   the account is unavailable."         |                     |
|                     |                                        |                     |
|                     |  [        Sign in        ]  (spinner)  |                     |
|                     |  Forgot your password?  -> /forgot     |                     |
|                     +----------------------------------------+                     |
+------------------------------------------------------------------------------------+
States: idle | submitting (button disabled, spinner) | error banner | throttled
        ("Too many attempts. Try again in 42 s.", countdown from Retry-After)
```

**4. Flow**

```mermaid
flowchart TD
  A["User submits email + password"] --> B{"Client validation ok?"}
  B -- no --> B1["Inline field errors, no request"]
  B -- yes --> C["POST /auth/login"]
  C --> D{"IP rate limit exceeded?"}
  D -- yes --> D1["429 AUTH_RATE_LIMITED + Retry-After"]
  D -- no --> E["Normalise email, find user, always run password hash compare"]
  E --> F{"User exists, active, not locked, password matches?"}
  F -- no --> G["Increment failure counter if user exists; maybe lock"]
  G --> G1["401 AUTH_INVALID_CREDENTIALS generic"]
  F -- yes --> H["Reset failure counter, create token family"]
  H --> I["Set refresh cookie, return access token + user + permissions"]
  I --> J{"mustChangePassword?"}
  J -- yes --> K["Redirect /change-password (AUTH-04)"]
  J -- no --> L["Redirect returnUrl if safe, else /"]
  D1 --> M["UI shows countdown, button disabled"]
  G1 --> N["UI shows generic banner, focus on email"]
```

**5. Business rules and validations**
1. Email is trimmed and compared case-insensitively; required; max 254 chars; must match RFC 5322 simple pattern (client and server). Invalid format -> `VALIDATION_FAILED` (no credential check performed).
2. Password required, 1..128 chars (the login form never applies the *policy*; only length cap to bound hashing cost). Not trimmed.
3. Unknown email, wrong password, inactive/deactivated user, user whose temporary password has expired, and locked user all return the **identical** 401 `AUTH_INVALID_CREDENTIALS`, identical body and similar latency (dummy hash compare when the user is missing). The response never says which case applied.
4. Passwords are hashed with ASP.NET Core Identity `PasswordHasher` v3 (PBKDF2-HMAC-SHA512) or Argon2id if adopted; the hash is upgraded on login when parameters are outdated.
5. Access token: JWT, RS256/ES256, lifetime 900 s, claims `sub`, `sid` (token family id), `pv` (permission version), `jti`, `pwd_change_required` (bool, only when true). Permissions are **not** embedded as a list; the server resolves them per request from a cached permission set keyed by `pv`.
6. Refresh token: 256-bit random, stored as SHA-256 hash, cookie `wl_rt`, `HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`, idle lifetime 7 days, absolute lifetime 30 days.
7. Response body contains `accessToken`, `expiresIn`, and `user { id, displayName, email, permissions[], mustChangePassword }`. It never contains the refresh token.
8. Login endpoint is rate limited per IP (10 attempts/min, sliding window) in addition to per-account lockout (AUTH-05). Exceeding -> 429 `AUTH_RATE_LIMITED`.
9. Access token is held in memory only (never `localStorage`/`sessionStorage`); there is deliberately no "remember me" option. The refresh cookie lifetime provides persistence.
10. `returnUrl` is honoured only if it is a relative path beginning with a single `/` and matching a registered route; otherwise `/` (open-redirect protection).
11. Successful and failed logins write audit entries `AUTH_LOGIN_SUCCEEDED` / `AUTH_LOGIN_FAILED` (failed: email hash and IP, never the attempted password).
12. A user with `mustChangePassword` gets a token whose only usable endpoints are `GET /auth/me`, `POST /auth/change-password`, `POST /auth/logout`; all others return 403 `AUTH_PASSWORD_CHANGE_REQUIRED`.

**6. UI states.** Loading: submit disabled with spinner, fields read-only. Error: generic banner (rule 3), focus returns to the email field, password cleared. Throttled: banner with countdown. Offline: banner "You are offline" and submit disabled. Forbidden/empty/stale: not applicable. Already signed in: visiting `/login` redirects to `/`.

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/auth/login | public | `{ email, password }` | 200 `{ accessToken, expiresIn, user }` + Set-Cookie | VALIDATION_FAILED, AUTH_INVALID_CREDENTIALS, AUTH_RATE_LIMITED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S01 | Given an active user with correct credentials, when they log in, then 200 with access token (exp = now+900s), httpOnly refresh cookie set, and the body has no refresh token | Integration |
| AUTH-S02 | Given the email is typed with different case and surrounding spaces, when logging in, then it matches the same user | Unit |
| AUTH-S03 | Given an unknown email, when logging in, then 401 AUTH_INVALID_CREDENTIALS with the same body as a wrong password | Integration |
| AUTH-S04 | Given a deactivated user with the correct password, when logging in, then 401 AUTH_INVALID_CREDENTIALS (not "deactivated") | Integration |
| AUTH-S05 | Given a user whose temporary password expired, when logging in, then 401 AUTH_INVALID_CREDENTIALS | Integration |
| AUTH-S06 | Given a missing email or password or an email > 254 chars or a password > 128 chars, when submitting, then VALIDATION_FAILED and no credential check | Unit |
| AUTH-S07 | Given an unknown email versus a known email with wrong password, when timing 50 calls each, then median latency differs by less than 20 percent (dummy hash is executed) | Integration |
| AUTH-S08 | Given a user with mustChangePassword, when logging in, then token carries pwd_change_required and the UI routes to /change-password | Component |
| AUTH-S09 | Given a token with pwd_change_required, when calling GET /tasks, then 403 AUTH_PASSWORD_CHANGE_REQUIRED | Integration |
| AUTH-S10 | Given returnUrl=//evil.com or https://evil.com, when login succeeds, then redirect goes to / | Unit |
| AUTH-S11 | Given returnUrl=/tasks?status=TODO, when login succeeds, then redirect goes to that route | Component |
| AUTH-S12 | Given 11 login requests from one IP within a minute, when the 11th arrives, then 429 AUTH_RATE_LIMITED with Retry-After and the UI shows a countdown | Integration |
| AUTH-S13 | Given login succeeds or fails, when inspecting audit, then AUTH_LOGIN_SUCCEEDED / AUTH_LOGIN_FAILED exist and contain no password | Integration |
| AUTH-S14 | Given an outdated password-hash version, when login succeeds, then the hash is rewritten with current parameters | Unit |
| AUTH-S15 | Given the UI after a failed login, when the banner renders, then it has role=alert, focus is on email, and password is cleared | Component |
| AUTH-S16 | Given an already authenticated session, when visiting /login, then redirected to / | E2E |

---

## AUTH-02 Token refresh with rotation, logout, revoke all sessions

**1. Purpose.** Keep a user signed in without long-lived access tokens, detect refresh-token theft through reuse, and let a user end one or all sessions.

**2. Actors and permissions.** Any signed-in user (or an expired-access-token client holding a valid refresh cookie). No permission code. Scope: self.

**3. Wireframe.** The only UI is the account menu and a "Sessions" card on `/profile` (EMP-06) and the session-expired page (see AUTH-06c).

```text
+------------------------------ [PageHeader] My profile > Security ----------------------+
| Sessions                                                                               |
| [DataTable] Device / browser           Signed in           Last active     Current     |
|             Chrome on Windows          2026-12-18 09:02    2 min ago       (this one)  |
|             Safari on iPhone           2026-12-15 18:40    3 days ago      [Sign out]  |
|                                                                                        |
| [ Sign out of all devices ]   -> [ConfirmDialog] "This also signs you out here."       |
|                                  [Cancel] [Sign out everywhere]                        |
+----------------------------------------------------------------------------------------+
```

**4. Flow**

```mermaid
flowchart TD
  A["API call returns 401 AUTH_TOKEN_EXPIRED or timer fires 60s before exp"] --> B["Single-flight lock across tabs"]
  B --> C["POST /auth/refresh with cookie"]
  C --> D{"Token hash found?"}
  D -- no --> X["401 AUTH_REFRESH_INVALID"]
  D -- yes --> E{"Already used?"}
  E -- yes, within 10s grace --> R["409 AUTH_REFRESH_RACE, client retries once with new cookie"]
  E -- yes, older --> F["Revoke whole token family, audit AUTH_REFRESH_REUSE_DETECTED"]
  F --> X2["401 AUTH_REFRESH_REUSED"]
  E -- no --> G{"Expired, revoked, user inactive?"}
  G -- yes --> X
  G -- no --> H["Mark used, issue new refresh in same family + new access token"]
  H --> I["Retry the original request"]
  X --> S["Clear memory token, route to /session-expired"]
  X2 --> S
  L["User clicks Sign out"] --> M["POST /auth/logout: revoke family, clear cookie"]
  M --> N["Route /login"]
  O["Sign out of all devices"] --> P["POST /auth/sessions/revoke-all"]
  P --> N
```

**5. Business rules and validations**
1. Every refresh issues a new refresh token and marks the presented one `UsedAtUtc`; tokens belong to a `Family` (one per login).
2. Reuse of a used token older than the 10-second grace window revokes the entire family and writes audit `AUTH_REFRESH_REUSE_DETECTED`; response `AUTH_REFRESH_REUSED`.
3. Reuse within 10 s (multi-tab race) returns 409 `AUTH_REFRESH_RACE` and does not revoke; the client retries once after reading the freshly set cookie.
4. Refresh fails with `AUTH_REFRESH_INVALID` when the token is unknown, expired (idle 7 d / absolute 30 d), revoked, or the user is inactive. One code for all, no detail.
5. The refresh response also re-evaluates `pv` (permission version) and user status, so role changes and deactivation take effect within one refresh.
6. The server validates the access token's `pv` against the cached current value (cache TTL 60 s); stale -> 401 `AUTH_TOKEN_STALE`, which the client treats as "refresh now".
7. Logout is idempotent: 204 even with no cookie or an already revoked family; always clears the cookie.
8. Revoke-all revokes every family of the caller, including the current one, and bumps the user's security stamp.
9. Refresh requires header `X-WL-Client: web` (blocks simple cross-site form posts) plus SameSite=Strict.
10. The frontend uses one in-flight refresh per browser (BroadcastChannel/Web Lock); parallel 401s wait on the same promise; a second refresh failure routes to session-expired and never loops.
11. Active sessions list shows device label (parsed user agent), created time, last used; no IP shown to the user.

**6. UI states.** Sessions card: loading skeleton, empty state not possible (current session always present), error with retry. Revoke dialogs disable buttons while pending. Expired: transitions to session-expired page.

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/auth/refresh | public (cookie) | cookie + `X-WL-Client` | 200 `{ accessToken, expiresIn }` + new cookie | AUTH_REFRESH_INVALID, AUTH_REFRESH_REUSED, AUTH_REFRESH_RACE, AUTH_CLIENT_HEADER_MISSING |
| POST | /api/v1/auth/logout | public (cookie) | none | 204, cookie cleared | none |
| GET | /api/v1/auth/sessions | authenticated | none | 200 list `{ id, device, createdAtUtc, lastUsedAtUtc, isCurrent }` | AUTH_UNAUTHENTICATED |
| DELETE | /api/v1/auth/sessions/{id} | authenticated | none | 204 | RESOURCE_NOT_FOUND |
| POST | /api/v1/auth/sessions/revoke-all | authenticated | none | 204 | AUTH_UNAUTHENTICATED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S17 | Given a valid refresh cookie, when POST /auth/refresh, then a new access token and a different refresh cookie are issued and the old token is marked used | Integration |
| AUTH-S18 | Given a used refresh token presented after 10 s, when refreshing, then 401 AUTH_REFRESH_REUSED, the whole family is revoked, and the audit entry exists | Integration |
| AUTH-S19 | Given the family was revoked by reuse, when the legitimate holder's newest token is used, then 401 AUTH_REFRESH_INVALID | Integration |
| AUTH-S20 | Given a token used 3 s ago, when presented again, then 409 AUTH_REFRESH_RACE and the family stays valid | Integration |
| AUTH-S21 | Given a refresh token idle 7 days or alive 30 days, when refreshing, then AUTH_REFRESH_INVALID (boundary: day 7 minus 1 s succeeds) | Unit |
| AUTH-S22 | Given the user was deactivated, when refreshing, then AUTH_REFRESH_INVALID | Integration |
| AUTH-S23 | Given the user's roles changed, when the old access token is used after cache TTL, then 401 AUTH_TOKEN_STALE and the next refresh yields new permissions | Integration |
| AUTH-S24 | Given no cookie, when logging out, then 204 and the Set-Cookie clears wl_rt (idempotent) | Integration |
| AUTH-S25 | Given two sessions, when revoke-all, then both families are revoked and both refreshes fail | Integration |
| AUTH-S26 | Given revoke of a session id belonging to another user, when DELETE /auth/sessions/{id}, then 404 RESOURCE_NOT_FOUND | Integration |
| AUTH-S27 | Given three parallel API calls get 401 expired, when the client handles them, then exactly one refresh request is sent and all three retry | Component |
| AUTH-S28 | Given the refresh itself fails, when handled, then the client does not retry in a loop and routes to /session-expired | Component |
| AUTH-S29 | Given a refresh request without X-WL-Client, when posted, then 400 AUTH_CLIENT_HEADER_MISSING | Integration |
| AUTH-S30 | Given two browser tabs, when the token refreshes in one, then the other picks up the new access token without a second refresh | E2E |
| AUTH-S31 | Given "Sign out of all devices" is clicked, when confirmed, then the user lands on /login and Back does not restore authenticated pages | E2E |

---

## AUTH-03 Forgot and reset password by emailed one-time link

**1. Purpose.** Let a user who cannot sign in set a new password through a single-use, time-limited emailed link, without revealing whether the email is registered. Where no email provider is configured (the local setup), this link flow is switched off (`auth.emailResetEnabled=false`) and the fallback is an admin or HR **Reset password** (EMP-02 rule 13).

**2. Actors and permissions.** Anonymous user. No permission code. Rate limited (PLT-10).

**3. Wireframes** (routes `/forgot-password`, `/reset-password?token=...`)

```text
/forgot-password                                   /reset-password
+----------------------------------+              +----------------------------------+
| Reset your password              |              | Choose a new password            |
| [FormField] Email                |              | [PasswordField] New password     |
| [ you@company.com            ]   |              |  Strength: [#####-----] Fair     |
| [   Send reset link   ]          |              |  [x] 12+ characters              |
| <- Back to sign in               |              |  [x] upper and lower case        |
|                                  |              |  [ ] a digit   [ ] a symbol      |
| After submit (always the same):  |              | [PasswordField] Confirm          |
| "If that email is registered,    |              | [  Set password  ]               |
|  we have sent a link. It expires |              |                                  |
|  in 30 minutes."                 |              | Invalid/expired link state:      |
+----------------------------------+              | [ErrorState] "This link is no    |
                                                  | longer valid." [Request new link]|
                                                  +----------------------------------+
```

**4. Flow**

```mermaid
flowchart TD
  A["Enter email on /forgot-password"] --> B["POST /auth/forgot-password"]
  B --> C{"Rate limit ok?"}
  C -- no --> C1["429 AUTH_RATE_LIMITED"]
  C -- yes --> D["Always respond 202 same body"]
  D --> E{"Active user with that email?"}
  E -- no --> F["Do nothing, equalise timing"]
  E -- yes --> G["Invalidate older tokens, store hash, enqueue outbox email"]
  G --> H["User opens link /reset-password?token"]
  H --> I["POST /auth/reset-password token + newPassword"]
  I --> J{"Token valid, unused, unexpired?"}
  J -- no --> J1["400 AUTH_RESET_TOKEN_INVALID"]
  J -- yes --> K{"Password meets policy and not reused?"}
  K -- no --> K1["400 AUTH_PASSWORD_POLICY_VIOLATION with violations list"]
  K -- yes --> L["Set hash, consume token, revoke all sessions, clear lockout"]
  L --> M["Send 'password changed' email, route /login with success toast"]
```

**5. Business rules and validations**
1. `forgot-password` always returns 202 `{ }` with the same body and similar latency regardless of whether the email exists, is inactive, or is locked.
2. Limits: 3 requests per email per hour and 10 per IP per hour; beyond that 429 `AUTH_RATE_LIMITED` (this reveals nothing because it is keyed on the submitted string).
3. Only ACTIVE users get an email. A user with an expired temporary password receives the normal reset link; INACTIVE users get nothing.
4. Token: 256-bit random, URL-safe; only the SHA-256 hash is stored with `UserId`, `Purpose` (RESET), `ExpiresAtUtc` (30 min), `ConsumedAtUtc`. Link is `{appBaseUrl}/reset-password#token=...` using the URL fragment so it is not sent to servers or logged by proxies; the page moves it to memory and strips it from history.
5. A new request invalidates all outstanding unconsumed tokens of the same purpose for that user.
6. `reset-password` fails with the single code `AUTH_RESET_TOKEN_INVALID` for unknown, expired, consumed, or wrong-purpose tokens. Boundary: valid at 29 min 59 s, invalid at 30 min 00 s.
7. New password must satisfy the policy (see AUTH-04 rule 1) and must not equal any of the last 5 hashes: `AUTH_PASSWORD_REUSED`. Confirm-match is a client rule; the API takes only `newPassword`.
8. Success: consumes the token, revokes all token families, resets the failed-attempt counter and lock, clears `mustChangePassword`, writes audit `AUTH_PASSWORD_RESET`.
9. A confirmation email "Your password was changed" (without any password) is sent via the outbox; it says what to do if the user did not do this.
10. The emailed link is rendered by a template with the app URL from configuration, never from the request `Host` header (host-header poisoning).
11. Error responses never echo the password or token.

**6. UI states.** Forgot: submitting, generic success panel (always), throttled banner. Reset: token missing in fragment -> invalid-link `[ErrorState]`; submitting; policy errors listed as a checklist; success redirects. Offline: submit disabled.

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/auth/forgot-password | public | `{ email }` | 202 empty | VALIDATION_FAILED, AUTH_RATE_LIMITED |
| POST | /api/v1/auth/reset-password | public | `{ token, newPassword }` | 204 | AUTH_RESET_TOKEN_INVALID, AUTH_PASSWORD_POLICY_VIOLATION, AUTH_PASSWORD_REUSED, AUTH_RATE_LIMITED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S32 | Given a registered active email, when requesting a reset, then 202, one outbox email with a link, and only the token hash stored | Integration |
| AUTH-S33 | Given an unregistered email, when requesting, then 202 with an identical body and no outbox row | Integration |
| AUTH-S34 | Given a deactivated user's email, when requesting, then 202 and no email | Integration |
| AUTH-S35 | Given a second request for the same user, when the first token is used, then AUTH_RESET_TOKEN_INVALID | Integration |
| AUTH-S36 | Given a token at 29:59 and another at 30:00 age, when resetting, then the first succeeds and the second fails | Unit |
| AUTH-S37 | Given a consumed token, when reused, then AUTH_RESET_TOKEN_INVALID (same code as expired and unknown) | Integration |
| AUTH-S38 | Given a valid token and a password violating policy, when resetting, then AUTH_PASSWORD_POLICY_VIOLATION lists the failing rules and the token stays usable | Integration |
| AUTH-S39 | Given a password equal to one of the last 5, when resetting, then AUTH_PASSWORD_REUSED | Unit |
| AUTH-S40 | Given a successful reset, when checking state, then all sessions are revoked, lockout cleared, and AUTH_PASSWORD_RESET audited | Integration |
| AUTH-S41 | Given 4 requests for one email within an hour, when the 4th arrives, then 429 | Integration |
| AUTH-S42 | Given `auth.emailResetEnabled=false`, when forgot-password is requested, then the response is still the generic 202, no email is queued, and the login page shows "Contact your administrator or HR to reset your password" | Integration |
| AUTH-S43 | Given a spoofed Host header, when the email is built, then the link uses the configured base URL | Unit |
| AUTH-S44 | Given the reset page opened without a token fragment, when rendered, then the invalid-link state with "Request new link" is shown | Component |
| AUTH-S45 | Given the token is in the URL fragment, when the page loads, then the fragment is removed from history and the token is not in any request URL | E2E |
| AUTH-S46 | Given a reset succeeds, when checking the outbox, then a "password changed" email exists and contains no secrets | Integration |
| AUTH-S47 | Given a log sink, when a reset is attempted, then neither password nor token appears in logs | Integration |

---

## AUTH-04 Change password; forced change on first login

**1. Purpose.** Let a signed-in user change their password and force a change when the account carries a temporary credential.

**2. Actors and permissions.** Any signed-in user, including one flagged `mustChangePassword`. No permission code. Scope: self.

**3. Wireframe** (route `/change-password`, reachable from the user menu; forced variant hides navigation)

```text
+------------------------------------------------------------------------------------+
| [PageHeader] Change password                                                       |
| (forced variant) [Alert info] "You must set a new password before continuing."     |
|                                                                                    |
|  [PasswordField] Current password        [ ************ ]                          |
|  [PasswordField] New password            [ ************ ]  Strength: [####----]     |
|     Policy (live, from GET /auth/password-policy):                                 |
|     [x] at least 12 characters  [x] upper and lower  [ ] digit  [ ] symbol         |
|     [x] not your name or email  [x] not a commonly used password                   |
|  [PasswordField] Confirm new password    [ ************ ]                          |
|                                                                                    |
|  [Cancel] (hidden in forced mode)                    [ Update password ]           |
+------------------------------------------------------------------------------------+
Forced mode: [AppShell] sidebar and header menu replaced by logo + [Sign out] only.
```

**4. Flow**

```mermaid
flowchart TD
  A["Open /change-password or redirected after login"] --> B["Fetch password policy"]
  B --> C["User fills form"]
  C --> D{"Client checks: confirm matches, new != current?"}
  D -- no --> D1["Inline errors"]
  D -- yes --> E["POST /auth/change-password"]
  E --> F{"Current password correct?"}
  F -- no --> F1["400 AUTH_CURRENT_PASSWORD_INVALID, counts toward lockout"]
  F1 --> F2{"5th failure?"}
  F2 -- yes --> F3["Lock account, revoke sessions, return 401, UI routes to /login"]
  F2 -- no --> C
  F -- yes --> G{"Policy ok and not in last 5?"}
  G -- no --> G1["400 AUTH_PASSWORD_POLICY_VIOLATION / AUTH_PASSWORD_REUSED"]
  G -- yes --> H["Save hash, clear mustChange, revoke other sessions, rotate current family"]
  H --> I["Return new access token, toast, go to returnUrl or /"]
```

**5. Business rules and validations**
1. Policy comes from application settings (CFG-03) and is read through `IPasswordPolicy`. Defaults: min length 12 (configurable 8..64), max length 128 (fixed), require lower, upper, digit, symbol (each toggle), must not contain the email local part or the user's first/last name (case-insensitive, length >= 4), must not be in the bundled top-10,000 common-passwords list, must not equal any of the last 5 passwords (`AUTH_PASSWORD_REUSED`).
2. `newPassword` must differ from `currentPassword`: `AUTH_PASSWORD_UNCHANGED`.
3. Wrong current password -> 400 `AUTH_CURRENT_PASSWORD_INVALID`. It counts toward the lockout counter (AUTH-05) so the endpoint cannot be used to brute-force an unlocked session.
4. Violations are returned as `violations: ["MIN_LENGTH","REQUIRES_DIGIT",...]` (constants), never the password value or hash details.
5. On success: new hash stored (history keeps last 5 hashes), `mustChangePassword=false`, `PasswordChangedAtUtc` set, all **other** sessions revoked, current family rotated, new access token returned, audit `AUTH_PASSWORD_CHANGED`, email notice sent via outbox.
6. Forced change: a user with `mustChangePassword` is blocked from every other endpoint (AUTH-01 rule 12) and the frontend router forces `/change-password` (AUTH-06). The bootstrap admin and every admin-issued temporary credential (EMP-02, reset, reactivation, import) set the flag; the self-service reset flow does not (the user already chose their password).
7. The change-password form is also rate limited: 10 requests/hour/user.
8. Confirm mismatch is validated client-side only; the API does not accept a confirm field.
9. Password fields are `autocomplete="current-password"` / `"new-password"`, paste allowed.

**6. UI states.** Loading policy: skeleton checklist. Submitting: disabled. Error: per-field plus banner for wrong current password. Forced mode: no cancel, no navigation. Success: toast and redirect. Offline: disabled.

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/auth/password-policy | authenticated | none | 200 `{ minLength, maxLength, requireLower, requireUpper, requireDigit, requireSymbol, historyCount }` | AUTH_UNAUTHENTICATED |
| POST | /api/v1/auth/change-password | authenticated | `{ currentPassword, newPassword }` | 200 `{ accessToken, expiresIn }` + rotated cookie | AUTH_CURRENT_PASSWORD_INVALID, AUTH_PASSWORD_POLICY_VIOLATION, AUTH_PASSWORD_REUSED, AUTH_PASSWORD_UNCHANGED, AUTH_RATE_LIMITED |
| GET | /api/v1/auth/me | authenticated (allowed in forced mode) | none | 200 `{ user, permissions[], mustChangePassword }` | AUTH_UNAUTHENTICATED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S48 | Given correct current and a compliant new password, when changing, then 200, hash replaced, other sessions revoked, audit written | Integration |
| AUTH-S49 | Given a wrong current password, when changing, then AUTH_CURRENT_PASSWORD_INVALID and the failure counter increments | Integration |
| AUTH-S50 | Given four prior failures and a fifth wrong current password, when changing, then the account locks, sessions are revoked and the UI routes to /login | Integration |
| AUTH-S51 | Given policy min length 12, when new password has 11 chars, then violation MIN_LENGTH; 12 chars passes (boundary) | Unit |
| AUTH-S52 | Given a 128-char and a 129-char password, when changing, then 128 passes and 129 fails | Unit |
| AUTH-S53 | Given policy toggles for upper/lower/digit/symbol, when each is missing in turn, then the matching violation code is returned | Unit |
| AUTH-S54 | Given a password containing the user's email local part, when changing, then violation CONTAINS_USER_INFO | Unit |
| AUTH-S55 | Given "Password123!" from the common list, when changing, then violation COMMON_PASSWORD | Unit |
| AUTH-S56 | Given the new equals the current, when changing, then AUTH_PASSWORD_UNCHANGED | Unit |
| AUTH-S57 | Given the new equals one of the last 5, when changing, then AUTH_PASSWORD_REUSED; equals the 6th oldest is accepted | Unit |
| AUTH-S58 | Given mustChangePassword, when changing successfully, then the flag clears and the new token has no pwd_change_required | Integration |
| AUTH-S59 | Given forced mode, when navigating to /tasks via URL, then the router redirects to /change-password and the shell hides the menu | Component |
| AUTH-S60 | Given an admin changes the policy to min 14, when a user opens the page, then the checklist shows 14 | Component |
| AUTH-S61 | Given any failed change, when responses and logs are inspected, then neither password appears | Integration |
| AUTH-S62 | Given confirm differs from new, when submitting, then an inline error shows and no request is sent | Component |
| AUTH-S63 | Given a forced user completes the change, when finished, then they land on / with the full menu | E2E |

---

## AUTH-05 Account lockout and login throttling

**1. Purpose.** Slow credential-stuffing and brute force: lock an account after repeated failures and throttle by IP, while keeping every response generic.

**2. Actors and permissions.** Anonymous users and the system. No permission code. (Unlock by admin is a P3 extension via EMP-03: `employees.manage`; in P1 locks self-expire or clear on reset.)

**3. Wireframe.** No dedicated screen. Reuses the AUTH-01 login banner and the throttled state.

```text
Login screen, locked-account attempt (identical to a wrong-password attempt):
+---------------------------------------------+
| [Alert role=alert]                          |
| Email or password is incorrect, or the      |
| account is unavailable.                     |
+---------------------------------------------+
Login screen, IP throttled:
| [Alert] Too many attempts. Try again in 42 s. [Sign in disabled until 0]           |
Admin employee detail (EMP-03) shows [StatusBadge Locked until 14:35] to employees.manage.
```

**4. Flow**

```mermaid
flowchart TD
  A["Login attempt"] --> B{"IP over 10 per minute?"}
  B -- yes --> B1["429 AUTH_RATE_LIMITED"]
  B -- no --> C{"User exists?"}
  C -- no --> C1["Generic 401, IP counter only"]
  C -- yes --> D{"LockedUntil in future?"}
  D -- yes --> D1["Skip password check result, generic 401, do not extend lock"]
  D -- no --> E{"Password ok?"}
  E -- yes --> E1["Reset FailedCount, clear LockedUntil"]
  E -- no --> F["FailedCount + 1"]
  F --> G{"FailedCount >= 5?"}
  G -- no --> G1["Generic 401"]
  G -- yes --> H["LockedUntil = now + 15 min, FailedCount = 0, audit AUTH_ACCOUNT_LOCKED, email owner"]
  H --> G1
```

**5. Business rules and validations**
1. Threshold and duration are constants in `AuthSecurityOptions` (5 failures, 15 minutes), bound from configuration, not literals in code.
2. Failures count consecutively; a success, a completed password reset, or lock expiry resets the counter. Failures older than 15 minutes since the last failure do not accumulate (sliding reset).
3. While locked, **even the correct password** returns the generic 401 and does not extend the lock (prevents an attacker keeping a victim locked forever).
4. Lock never changes the response shape or text, status code, or latency band: no 423, no "locked" message to the client.
5. Unknown emails are throttled by IP only; no per-email state is created for them (no enumeration through state growth).
6. IP throttle: 10 login attempts/min/IP (sliding), distinct from the lock. Behind a proxy the client IP comes from the configured trusted `X-Forwarded-For` hop only.
7. On the transition to locked, the account owner receives an email "We locked your account for 15 minutes after repeated failed sign-ins" via the outbox (once per lock).
8. `AUTH_ACCOUNT_LOCKED` audit entry records user id, IP hash, unlock time.
9. Lock state is stored in the DB (not memory) so it survives restarts and works across instances; the counter update is atomic (`UPDATE ... SET FailedCount = FailedCount + 1`) to be race-safe.
10. Lockout does not apply to password reset by emailed link; a successful reset clears it (AUTH-03).

**6. UI states.** Locked: indistinguishable from wrong credentials. Throttled: countdown. No forbidden/empty states.

**7. API.** No new endpoints. Behaviour is part of `POST /auth/login` and `POST /auth/change-password`. Error codes: AUTH_INVALID_CREDENTIALS, AUTH_RATE_LIMITED. Admin visibility: `GET /api/v1/employees/{id}` includes `lockedUntilUtc` for callers with `employees.manage` (see EMP-03).

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S64 | Given 4 failures, when the 5th fails, then LockedUntil = now+15 min and the response is still the generic 401 | Integration |
| AUTH-S65 | Given 4 failures then a success, when failing again, then the count restarts at 1 | Unit |
| AUTH-S66 | Given a locked account, when the correct password is submitted, then generic 401 and LockedUntil unchanged | Integration |
| AUTH-S67 | Given the lock expires at T, when logging in at T+1 s with the right password, then success; at T-1 s then 401 | Unit |
| AUTH-S68 | Given the locked and the unlocked wrong-password responses, when compared, then status, body and headers are identical | Integration |
| AUTH-S69 | Given an unknown email attacked 100 times, when inspecting storage, then no per-email rows were created | Integration |
| AUTH-S70 | Given 10 requests/min from one IP, when the 11th arrives, then 429 with Retry-After; another IP is unaffected | Integration |
| AUTH-S71 | Given a lock event, when finished, then one lock email is enqueued and audit AUTH_ACCOUNT_LOCKED exists; further attempts do not enqueue more | Integration |
| AUTH-S72 | Given two parallel failing requests at count 4, when both complete, then the counter is exactly 5 once and one lock is created | Integration |
| AUTH-S73 | Given a locked user completes a password reset, when logging in, then success | Integration |
| AUTH-S74 | Given X-Forwarded-For from an untrusted hop, when throttling, then the header is ignored | Unit |
| AUTH-S75 | Given an admin with employees.manage, when viewing a locked employee, then the lock expiry is visible; a user without it receives no such field | Integration |
| AUTH-S76 | Given the lock threshold config changes to 3, when 3 failures occur, then the account locks (no code change) | Unit |

---

## AUTH-06 Route guards and permission-aware navigation

**1. Purpose.** Make the frontend permission-driven: routes, menu items and buttons appear only when the user holds the needed permission code, with the backend as the authority.

**2. Actors and permissions.** Every signed-in user. Permissions come from `GET /auth/me` (`permissions[]`). Data scope: self. No role names exist in frontend code.

**3. Wireframe.** See AUTH-06b (shell) and AUTH-06c (error pages). Guard behaviours:

```text
Route table entry (config, not code branches):
  { path: '/employees', element: EmployeeListPage, require: { any: ['employees.view'] } }
  { path: '/admin/audit', element: AuditPage,      require: { any: ['audit.view'] } }
  { path: "/reports/team", element: TeamReport,
    require: { all: ["reports.view.team","reports.export"] } }
Button level:  <PermissionGate need="employees.manage" fallback="hide|disable">
Hook level:    const can = usePermissions();  can('tasks.assign')
```

**4. Flow**

```mermaid
flowchart TD
  A["Navigate to a route"] --> B{"Access token in memory?"}
  B -- no --> C["Try silent refresh"]
  C -- fails --> D["Redirect /login?returnUrl=route"]
  C -- ok --> E["Load /auth/me"]
  B -- yes --> E
  E --> F{"mustChangePassword?"}
  F -- yes --> G["Redirect /change-password"]
  F -- no --> H{"Route matches?"}
  H -- no --> I["404 page"]
  H -- yes --> J{"Has required permissions?"}
  J -- no --> K["403 page"]
  J -- yes --> L["Render page"]
  L --> M{"API returns 403 PERMISSION_DENIED?"}
  M -- yes --> N["Refetch /auth/me, if permission gone: 403 page or hide control"]
```

**5. Business rules and validations**
1. Permission strings are imported from a generated `permissions.ts` (from backend `Permissions` constants); a CI check fails if a literal permission string appears elsewhere.
2. Route config supports `any` (OR) and `all` (AND). A route with no `require` needs only authentication.
3. Unauthenticated -> `/login?returnUrl=<path+query>` (validated per AUTH-01 rule 10). Authenticated without permission -> 403 page (URL kept). Unknown route -> 404 page.
4. Hiding is never security: every endpoint enforces its permission and scope server-side. A forged call returns 403 `PERMISSION_DENIED` (missing permission) or 404 (out of scope).
5. The permission set refreshes on login, on token refresh, on window focus after 5 minutes idle, and after any `PERMISSION_DENIED` or `AUTH_TOKEN_STALE`.
6. `PermissionGate` has two modes: `hide` (default) and `disable` with tooltip "You do not have permission" (message key), the latter only where discoverability matters.
7. Deep links to a feature the user may view but not edit render read-only (edit controls gated by `*.manage`).
8. Navigation items derive from one `navigation.config.ts` (see AUTH-06b); no duplicated condition logic in components.
9. While `/auth/me` is loading, protected content shows `[Skeleton]` and never flashes forbidden content.
10. Logging out clears the query cache and in-memory token so a second user on the same browser cannot see cached data.

**6. UI states.** Loading: shell skeleton. Error loading `/auth/me`: `[ErrorState]` with retry. Forbidden: 403 page. Stale permission: the 403 handler refetches once, then shows the page or control state.

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/auth/me | authenticated | none | 200 `{ id, displayName, email, avatarUrl, permissions[], mustChangePassword, permissionVersion }` | AUTH_UNAUTHENTICATED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S77 | Given no session, when opening /tasks?status=TODO, then redirect to /login?returnUrl=%2Ftasks%3Fstatus%3DTODO and back after login | E2E |
| AUTH-S78 | Given a user without employees.view, when opening /employees, then the 403 page renders and the menu has no Employees item | Component |
| AUTH-S79 | Given require.any with two codes and the user holds one, when navigating, then access is granted; require.all with one missing denies | Unit |
| AUTH-S80 | Given a user without employees.manage, when viewing the employee list, then the "New employee" button is absent (hide mode) | Component |
| AUTH-S81 | Given disable mode, when hovering the disabled button, then the tooltip text from the message key is shown and the click does nothing | Component |
| AUTH-S82 | Given a hand-crafted POST /employees without the permission, when sent, then 403 PERMISSION_DENIED | Integration |
| AUTH-S83 | Given a resource outside the user's scope, when GET by id, then 404 not 403 | Integration |
| AUTH-S84 | Given a permission is revoked mid-session, when the next API call returns 403, then the client refetches /auth/me and removes the control | Component |
| AUTH-S85 | Given a literal 'employees.manage' string in a component, when lint runs, then the custom ESLint rule fails the build | Unit |
| AUTH-S86 | Given an unknown URL, when opened, then the 404 page with a link to home renders | E2E |
| AUTH-S87 | Given user A logs out and B logs in, when B opens a page A visited, then no A data is rendered from cache | Component |
| AUTH-S88 | Given /auth/me is pending, when the page mounts, then no protected content flashes | Component |
| AUTH-S89 | Given the generated permissions.ts differs from backend constants, when CI runs the contract test, then it fails | Unit |

---

## AUTH-06b App shell and role-aware menu (includes the notification bell)

**1. Purpose.** One layout for all signed-in pages: sidebar navigation built from permissions, header with context, user menu and notification bell.

**2. Actors and permissions.** Every signed-in user. Bell needs `notifications.view` (shell hides it otherwise). Menu entries are gated as in the table below.

**3. Wireframe**

```text
+--------------------------------------------------------------------------------------+
| [skip to content]                                                                    |
+--------+-----------------------------------------------------------------------------+
| WorkLens| [PageHeader slot: breadcrumb]  [global search P2]   [Bell (3)]  [Avatar v] |
|        +-----------------------------------------------------------------------------+
| Home   |                                                                             |
| My Day |                    <Outlet />  page content                                 |
| Tasks  |                                                                             |
| Projects                                                                             |
| Blockers                                                                             |
| Timesheets                                                                           |
| Leave  |   Bell dropdown (NTF-01):            Avatar menu:                           |
| Events |   +--------------------------+        +---------------------+                |
| Reports|   | Notifications  Mark all  |        | Rohan R.            |                |
| People |   | * Leave approved   2m    |        | My profile          |                |
|  Employees| * Task assigned    1h    |        | Change password     |                |
|  Teams |   | View all ->              |        | Sign out            |                |
| Admin  |   +--------------------------+        +---------------------+                |
|  Categories                                                                          |
|  Activity types                                                                      |
|  Settings                                                                            |
|  Holidays                                                                            |
|  Audit log                                                                           |
| [<<]   | Banners: [offline] [new version available - Reload] [maintenance]          |
+--------+-----------------------------------------------------------------------------+
Collapsed sidebar (icons only) below 1024 px; drawer with focus trap below 768 px.
```

Menu configuration (single source `navigation.config.ts`; item shows if the user holds **any** listed code):

| Item | Route | Shown when |
|---|---|---|
| Home | `/` | authenticated |
| My Day | `/logs` | `worklogs.create` |
| Tasks | `/tasks` | `tasks.view` |
| Projects | `/projects` | `projects.view` |
| Blockers | `/blockers` | `blockers.view` or `blockers.raise` |
| Timesheets | `/timesheets` | `timesheets.submit` or `timesheets.approve` |
| Leave | `/leave` | `leaves.apply` or `leaves.approve` |
| Events | `/events` | `events.view` |
| Reports | `/reports` | `reports.view.self` or `reports.view.team` or `reports.view.all` |
| Employees | `/employees` | `employees.view` |
| Teams | `/teams` | `teams.manage` |
| Roles | `/admin/roles` | `roles.manage` |
| Setup checklist | `/admin/setup` | any one of the setup permissions (`offices.manage`, `categories.manage`, `activitytypes.manage`, `leavetypes.manage`, `blockertypes.manage`, `holidays.manage`, `settings.manage`, `roles.manage`, `employees.manage`); the shell also shows a "Setup incomplete" banner to these users until CFG-07 readiness is met |
| Categories, Activity types | `/admin/categories`, `/admin/activity-types` | `categories.manage`, `activitytypes.manage` |
| Settings, Offices | `/admin/settings`, `/admin/offices` | `settings.manage` |
| Holidays | `/admin/holidays` | `holidays.manage` |
| Audit log | `/admin/audit` | `audit.view` |

A group heading (People, Admin) is hidden when it has no visible children.

**4. Flow**

```mermaid
flowchart TD
  A["Authenticated route renders AppShell"] --> B["Read permissions from auth store"]
  B --> C["Filter navigation.config by permissions"]
  C --> D["Render sidebar and header"]
  D --> E{"has notifications.view?"}
  E -- yes --> F["Poll GET /notifications/unread-count every 60s while tab visible"]
  F --> G["Badge shows count, 99+ cap"]
  G --> H["Open bell: GET /notifications?pageSize=10"]
  H --> I{"Request ok?"}
  I -- no --> I1["Inline error with retry, badge unchanged"]
  I -- yes --> J["List items; click marks read and navigates to the deep link"]
  E -- no --> K["Hide bell"]
  D --> L["Window offline event"] --> M["Show offline banner, pause polling"]
```

**5. Business rules and validations**
1. Menu visibility is purely a function of `permissions[]` and `navigation.config.ts` (rule 8 of AUTH-06). No role name anywhere.
2. Active item is derived from the route; nested routes keep the parent highlighted; `aria-current="page"` is set.
3. Bell count is capped at "99+"; polling pauses when the tab is hidden and resumes with an immediate fetch on focus; backoff to 5 minutes after 3 consecutive errors.
4. Dropdown shows the latest 10; "Mark all as read" calls the NTF-01 endpoint and zeroes the badge optimistically with rollback on error.
5. Sidebar collapsed state persists per user in `localStorage` (non-sensitive UI preference only).
6. The shell shows `displayName` and avatar from `/auth/me`; initials fallback when no avatar.
7. Keyboard: skip link first in tab order; sidebar is a `nav` landmark; the dropdowns close on Escape and return focus to the trigger; minimum target size 24x24 px (WCAG 2.2 AA).
8. The new-version banner appears when `/version.json` build id differs from the loaded one; it never auto-reloads (avoids losing unsaved work).
9. During forced password change the shell renders the minimal variant (logo + sign out).
10. An unhandled render error is caught by an error boundary inside the shell so the sidebar stays usable and the `[ErrorPage]` 500 shows in the content area.

**6. UI states.** Loading: sidebar skeleton until `/auth/me` resolves. Bell empty: `[EmptyState]` "You are all caught up". Bell error: retry link. Offline banner. Forbidden: not applicable (items simply absent).

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| GET | /api/v1/auth/me | authenticated | none | see AUTH-06 | AUTH_UNAUTHENTICATED |
| GET | /api/v1/notifications/unread-count | `notifications.view` | none | 200 `{ count }` | PERMISSION_DENIED |
| GET | /api/v1/notifications | `notifications.view` | `page`, `pageSize`, `unreadOnly` | 200 paged list `{ id, type, titleKey, params, deepLink, createdAtUtc, readAtUtc }` | PERMISSION_DENIED |
| POST | /api/v1/notifications/read-all | `notifications.view` | none | 204 | PERMISSION_DENIED |

(Notification endpoints are owned by NTF-01; listed here because the shell consumes them.)

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S90 | Given a user holding only worklogs.create, tasks.view, projects.view, events.view, notifications.view and reports.view.self, when the shell renders, then exactly those items plus Home appear and no Admin group | Component |
| AUTH-S91 | Given a user with audit.view only among admin permissions, when rendered, then the Admin group shows only "Audit log" | Component |
| AUTH-S92 | Given a user with zero optional permissions, when rendered, then only Home and the user menu appear | Component |
| AUTH-S93 | Given no notifications.view, when the shell renders, then the bell is absent and no unread-count request is made | Component |
| AUTH-S94 | Given 150 unread, when the badge renders, then it shows "99+" | Component |
| AUTH-S95 | Given the tab becomes hidden, when 3 minutes pass, then no polling requests occur, and one fires immediately on focus | Component |
| AUTH-S96 | Given 3 consecutive unread-count failures, when polling continues, then the interval backs off to 5 minutes and the badge is unchanged | Unit |
| AUTH-S97 | Given the dropdown is open, when clicking a notification, then it is marked read, the badge decrements, and the app navigates to its deepLink | Component |
| AUTH-S98 | Given mark-all-read fails, when clicked, then the badge rolls back and a toast shows the error | Component |
| AUTH-S99 | Given keyboard-only use, when pressing Tab first, then the skip link is focused; Escape closes the dropdown and returns focus to the bell | Component |
| AUTH-S100 | Given a viewport of 700 px, when the menu button is activated, then a drawer opens with a focus trap and closes on Escape | E2E |
| AUTH-S101 | Given the browser goes offline, when the event fires, then the offline banner shows and polling pauses; online resumes it | Component |
| AUTH-S102 | Given a new build id in /version.json, when polled, then a reload banner appears and no automatic reload happens | Component |
| AUTH-S103 | Given a page throws during render, when the error boundary catches it, then the 500 view shows in the content area, the sidebar remains, and the trace/correlation id is displayed | Component |
| AUTH-S104 | Given the sidebar is collapsed, when reloading, then the preference persists for that user | Component |

---

## AUTH-06c 403, 404, 500 and session-expired pages

**1. Purpose.** Give consistent, safe, actionable pages for authorisation, routing, server and session failures.

**2. Actors and permissions.** Any user (the session-expired page is public). No permission codes. Pages must never leak information about protected resources.

**3. Wireframes** (all use `[ErrorPage]` with props `code`, `titleKey`, `bodyKey`, `actions`)

```text
403                                             404
+-----------------------------------+          +-----------------------------------+
|            (lock icon)            |          |            (map icon)             |
|   You do not have access          |          |   Page not found                  |
|   Your account is not allowed to  |          |   The page may have moved or the  |
|   open this page.                 |          |   address is wrong.               |
|   [ Go to home ] [ Request access]|          |   [ Go to home ]  [ Go back ]     |
|   Ref: 7f3c-a91 (trace id)        |          +-----------------------------------+
+-----------------------------------+
500                                             Session expired  (/session-expired)
+-----------------------------------+          +-----------------------------------+
|            (warning icon)         |          |            (clock icon)           |
|   Something went wrong            |          |   Your session has ended          |
|   We have logged the problem.     |          |   Sign in again to continue where |
|   [ Try again ] [ Go to home ]    |          |   you left off.                   |
|   Reference: 7f3c-a91 [Copy]      |          |   [ Sign in ]                     |
+-----------------------------------+          +-----------------------------------+
```

"Request access" is a mailto/link to the configured admin contact (setting), shown only when configured.

**4. Flow**

```mermaid
flowchart TD
  A["API or router error"] --> B{"Type?"}
  B -- "401 after failed refresh" --> C["Clear auth store, show /session-expired?returnUrl"]
  C --> C1["Sign in -> /login?returnUrl, then back to page"]
  B -- "403 PERMISSION_DENIED on page load" --> D["403 page with trace id"]
  B -- "unmatched route or 404 on primary resource" --> E["404 page"]
  B -- "5xx or render crash" --> F["500 page with trace id and Try again"]
  F --> G{"Try again"}
  G --> H["Refetch failed query or reload route"]
  B -- "network failure" --> I["Offline banner, not a 500 page"]
```

**5. Business rules and validations**
1. 403 and 404 pages never name the requested resource, its owner or whether it exists.
2. Trace id shown is the `traceId` from ProblemDetails (or a client-generated id if no response); copyable; never includes stack traces, SQL, paths or exception text.
3. Session-expired triggers only after a refresh failure (AUTH-02), not on a single 401. Unsaved form drafts that opted in (`useDraftGuard`) are kept in memory for the return trip, never persisted to storage.
4. `returnUrl` on session-expired follows AUTH-01 rule 10.
5. 500 "Try again" re-runs the failed query once; repeated failure keeps the page and does not loop.
6. Pages are static, translatable by message keys, have one `h1`, and are announced via `role="alert"` for dynamic errors.
7. Server side: unhandled exceptions are mapped by the global handler (PLT-02) to a 500 ProblemDetails with `code=INTERNAL_ERROR` and the correlation id; the exception is logged with the same id (PLT-04). A 404 for an unknown API route returns ProblemDetails `RESOURCE_NOT_FOUND`, not HTML.
8. API 401/403 responses carry no body detail beyond `code` and `traceId`.

**6. UI states.** These are themselves the error states; each has loading none. Offline distinct (banner).

**7. API.** No endpoints. Consumes ProblemDetails from all endpoints (`code`, `traceId`).

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S105 | Given a route requiring a missing permission, when opened, then the 403 page shows, URL unchanged, and no resource detail | Component |
| AUTH-S106 | Given an unknown route, when opened, then the 404 page shows with a Home link | Component |
| AUTH-S107 | Given GET /projects/{id} for a project outside scope, when the API returns 404, then the UI shows the same 404 page as an unknown route | Component |
| AUTH-S108 | Given the API throws an unhandled exception, when called, then 500 ProblemDetails with code INTERNAL_ERROR, a traceId, and no exception message or stack | Integration |
| AUTH-S109 | Given the traceId in the response, when the same request is logged, then a log event with that id and the exception exists | Integration |
| AUTH-S110 | Given a 500 page, when Try again is clicked and the retry succeeds, then the page renders normally | Component |
| AUTH-S111 | Given the retry fails again, when clicked, then the page stays, no loop occurs | Component |
| AUTH-S112 | Given a refresh failure, when handled, then /session-expired?returnUrl shows; signing in returns to the original route | E2E |
| AUTH-S113 | Given a single 401 followed by a successful refresh, when handled, then no session-expired page appears | Component |
| AUTH-S114 | Given the network is down, when a request fails, then the offline banner shows, not the 500 page | Component |
| AUTH-S115 | Given the Copy button on the reference id, when clicked, then the id is copied and a toast confirms | Component |
| AUTH-S116 | Given an unknown API path, when called, then 404 ProblemDetails JSON (not HTML) | Integration |
| AUTH-S117 | Given each error page, when an accessibility scan runs, then no WCAG 2.2 AA violations and a single h1 | Component |
| AUTH-S118 | Given an unsaved draft marked with useDraftGuard, when the session expires and the user signs back in, then the draft is restored in the form and never written to web storage | Component |

---

## AUTH-07 Self sign-up with approval (off by default)

**1. Purpose.** When an administrator enables `feature.selfSignUp.enabled` (CFG-08), a person can ask for an account from the login page. A request is **not an account**: nobody can sign in until Admin/HR approves it.

**2. Actors and permissions.** Submitting: anonymous, only while the feature is on. Listing, approving, rejecting: `employees.manage`, within the caller's office scope.

**3. Wireframe**

```text
Login page (feature on)                 Sign up (/sign-up)
| ( Sign in )                     |     | [FormField] First name *  Last name *          |
| Forgot password?                |     | [FormField] Email *                            |
| New here? [ Sign up ]           |     | [FormField] Password *  Confirm password *     |
                                        | ( Request account )        Back to sign in     |

Employees > Sign-up requests (/employees/sign-up-requests)
| [DataTable] Name | Email | Requested on | Status        ( Approve )  ( Reject ) |
```

**4. Flow**

```mermaid
flowchart TD
  A[Open /sign-up] --> B{Feature on?}
  B -- no --> B1[Not-found page, API 403 FEATURE_DISABLED]
  B -- yes --> C[Submit name, email, password]
  C --> D[202 generic message]
  D --> E[Request PENDING]
  E --> F{Admin or HR reviews}
  F -- approve --> G[Set office, role, manager: employee created ACTIVE]
  F -- reject --> H[Request REJECTED, nobody can sign in]
```

**5. Business rules and validations**

1. The register endpoint always answers the same generic 202, whether or not the email already has an account or a request, so it cannot be used to discover emails. A duplicate creates nothing.
2. The password follows the password policy (CFG-03) and only its hash is stored. An approved user keeps it and is not forced to change it.
3. Until approval, sign-in returns the same generic `AUTH_INVALID_CREDENTIALS` as any other failure.
4. Approval asks for the same office, role, team, manager and joining date as EMP-02 and applies the same scope rules (`ROLE_SCOPE_EXCEEDS_CALLER`). The request never chooses its own role.
5. A request is decided once. A second decision: `SIGNUP_ALREADY_DECIDED` (409).
6. A rejected email may submit again.
7. Register is rate limited (PLT-10). Submit, approve and reject are audited without the password.
8. Turning the feature off stops new requests; pending ones can still be approved or rejected.

**6. UI states.** Submitting: button spinner. Success: "If the details can be used, your request has been sent for approval." Error: field errors inline, banner for server errors. Empty request list: [EmptyState] "No pending requests".

**7. API**

| Method | Path | Permission | Request | Response | Error codes |
|---|---|---|---|---|---|
| POST | /api/v1/auth/register | public (feature on) | `{ firstName, lastName, email, password }` | 202 | VALIDATION_FAILED, AUTH_PASSWORD_POLICY, FEATURE_DISABLED, AUTH_RATE_LIMITED |
| GET | /api/v1/sign-up-requests | `employees.manage` | `status?`, paging | paged list | VALIDATION_FAILED |
| POST | /api/v1/sign-up-requests/{id}/approve | `employees.manage` | `officeId, roleIds[], teamId?, managerId?, joiningDate` | 201 employee | SIGNUP_ALREADY_DECIDED, EMP_EMAIL_DUPLICATE, EMP_ROLE_INVALID, EMP_OFFICE_FORBIDDEN, ROLE_SCOPE_EXCEEDS_CALLER |
| POST | /api/v1/sign-up-requests/{id}/reject | `employees.manage` | `{ reason }` | 200 | SIGNUP_ALREADY_DECIDED |

**8. Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| AUTH-S119 | Given the default settings, when register is called, then 403 FEATURE_DISABLED and nothing is stored | Integration |
| AUTH-S120 | Given the feature off, when the login page loads, then no Sign up link shows and /sign-up shows the not-found page | Component |
| AUTH-S121 | Given the feature on, when valid details are submitted, then 202, a PENDING request with a password hash, and no employee | Integration |
| AUTH-S122 | Given an email that already has an account, when registering, then the same 202 body and nothing is created | Integration |
| AUTH-S123 | Given a password that breaks the policy, then 422 AUTH_PASSWORD_POLICY | Unit |
| AUTH-S124 | Given a pending request, when signing in with its password, then 401 AUTH_INVALID_CREDENTIALS | Integration |
| AUTH-S125 | Given approval with office and role, then an ACTIVE employee exists, the chosen password works and no forced change happens | Integration |
| AUTH-S126 | Given a rejected request, when signing in, then 401; a new request with that email is accepted | Integration |
| AUTH-S127 | Given an already decided request, when approving or rejecting again, then 409 SIGNUP_ALREADY_DECIDED | Integration |
| AUTH-S128 | Given HR scoped to office A, when approving into office B, then 403 and the request stays PENDING | Integration |
| AUTH-S129 | Given a caller without employees.manage, when listing or deciding requests, then 403 | Integration |
| AUTH-S130 | Given repeated register calls beyond the limit, then 429 AUTH_RATE_LIMITED | Integration |
| AUTH-S131 | Given the feature turned off with pending requests, then they can still be approved and no new one is accepted | Integration |
| AUTH-S132 | Given submit, approve and reject, then each is audited and no entry holds a password or hash | Integration |
| AUTH-S133 | Given the feature on, when a person signs up, an admin approves and the person signs in, then they reach their dashboard | E2E |
