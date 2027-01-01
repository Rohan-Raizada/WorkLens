# LVE: Leave and Holidays (LVE-01 .. LVE-06)

Conventions (ProblemDetails, warning acknowledgement, `rowVersion` concurrency, dates and time zones, shared components) are in `work-logs.md` section 0. Scenario IDs `LVE-Snn` are the contract for the test suite.

## 0. Module model

- **Holiday**: `id, officeId, date, name, kind (PUBLIC | COMPANY), deletedAt?`. Unique on `(officeId, date)` among non-deleted rows.
- **Leave**: `id, employeeId, leaveTypeId (references a CFG-05 leave type), startDate, endDate, startPortion (FULL | SECOND_HALF), endPortion (FULL | FIRST_HALF), singleDayPortion (FULL | FIRST_HALF | SECOND_HALF), workingDays (decimal, computed at apply), reason, status (PENDING | APPROVED | REJECTED | CANCELLED), approverId, decidedBy, decisionComment, rowVersion`. Enums: `LeaveStatus`, `DayPortion`, `LeaveBehavior`.
- **Office** (CFG-04): `timeZoneId`, week-off pattern (default SATURDAY, SUNDAY). Employee has effective-dated `officeId` and `contractedMinutesPerDay` (default from settings `workday.hoursPerDay` x 60), and `joinDate`, `lastWorkingDate`.
- **Leave balance ledger** (LVE-04) and **comp-off ledger** (LVE-06).
- Work-from-home is informational: auto-APPROVED, no balance, no effect on expected hours, no conflict checks against logs.
- Offices are created by an administrator (CFG-04, now P1, and the setup checklist CFG-07); nothing is seeded. Until an office exists the expected-hours calculator returns `SETUP_INCOMPLETE`.
- **Leave types are data** (CFG-05), not an enum: wherever this file names CASUAL, SICK, EARNED, COMP_OFF or WORK_FROM_HOME read "a leave type with those rules". Rules key off the type's flags (`RequiresApproval`, `DeductsFromBalance`, `AllowNegativeBalance`, `ReasonRequiredAfterDays`, `AllowHalfDay`) and its `Behavior` (`STANDARD`, `COMP_OFF`, `INFORMATIONAL`), never off a name. Error `LEAVE_TYPE_NOT_ENABLED` is `LEAVE_TYPE_INACTIVE` for a deactivated type.

---

## LVE-01: Holiday calendar admin (per office and year)

**Purpose.** HR maintains the list of public and company holidays per office, which drives expected hours, log rules and reminders.

**Actors and permissions.** `holidays.manage` (ADM), scope all. Reading holidays is open to any signed-in user (no `holidays.view` code exists, see report).

**Wireframe: Holidays (`/admin/holidays`)**

```text
| [PageHeader] Holidays              Year [2026 v]  Office [Pune v]  [Copy from 2025] [+ Add]|
| [DataTable]                                                                                  |
| Date        | Day  | Name              | Kind    | Note                  | Actions               |
| 26 Jan 2026 | Mon  | Republic Day      | PUBLIC  |                       | [E] [D]               |
| 25 Dec 2026 | Fri  | Christmas         | PUBLIC  |                       | [E] [D]               |
| 03 Oct 2026 | Sat  | Founders Day      | COMPANY | falls on weekly off   | [E] [D]               |
| Add/Edit modal: Date* [DatePicker] Name* [FormField] Kind* [v]  Office* [v]  [Save]         |
| Impact notice on save: "12 logs, 2 approved leaves on this date"  [ack]  (informational)     |
| [ConfirmDialog] Delete holiday?   [EmptyState] "No holidays for Pune 2027"  [Copy from 2026] |
```

**Flow**

```mermaid
flowchart TD
  A[Admin adds holiday] --> B{Valid: unique per office+date, in year, name}
  B -- no --> E[422 code]
  B -- yes --> C[Compute impact: logs on date, approved leaves, pending leaves]
  C --> D{Impact exists and not acked?}
  D -- yes --> W[409 WARNINGS_REQUIRE_ACK]
  D -- no --> F[Tx: save, refund leave days consumed on that date, audit, invalidate expected-hours cache]
  F --> G[201]
```

**Business rules and validations**
1. `date` within the selected calendar year (`HOLIDAY_DATE_OUT_OF_YEAR`); `name` 2..100 (`HOLIDAY_NAME_INVALID`); office must exist and be active.
2. Unique `(officeId, date)` among non-deleted (`HOLIDAY_DUPLICATE_DATE`). Several holidays on one date are not supported; use one name.
3. A holiday on a weekly off is allowed and stored. It creates no compensating day (no "observed" shift). The UI shows the "falls on weekly off" note.
4. Copy from previous year copies by month and day for the chosen office (floating holidays must be corrected by hand); dates already present are skipped and reported; 29 Feb maps to 28 Feb in non-leap years with a warning.
5. Delete is soft. Edit changes name, kind, date (a date change is a delete plus add for impact purposes).
6. Effects of add: approved leave days that fall on a new holiday no longer consume balance (refund entry, LVE-04); logs already on that date are kept, flagged `onNonWorkingDay`, and count as working-holiday candidates (LOG-08) only if the developer flags them; pending leave recomputes `workingDays`.
7. Locked timesheets keep their stored snapshot (TMS-03, decision B11), so editing a past holiday never changes an APPROVED week. Draft and unapproved weeks recompute.
8. Retro-edit guard: changing a holiday more than 365 days in the past gives `HOLIDAY_TOO_OLD` unless audited override flag `confirmPast=true`.
9. Add, edit, delete are audited. Stale `rowVersion` gives `CONCURRENCY_CONFLICT`. Caches of expected hours for the office and date are invalidated after commit.
10. Employees in other offices are unaffected (scenario 45).

**UI states.** Loading skeleton; Empty with Copy action; Error banner; Forbidden: page route guarded by `holidays.manage`, other roles see a read-only calendar on `/leave`; Stale: conflict dialog.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/holidays?year=&officeId= | authenticated | year, office | list | `HOLIDAY_YEAR_INVALID` |
| POST | /api/v1/holidays | holidays.manage | office, date, name, kind, acks | 201 | `HOLIDAY_DUPLICATE_DATE`, `HOLIDAY_DATE_OUT_OF_YEAR`, `HOLIDAY_NAME_INVALID`, `WARNINGS_REQUIRE_ACK` |
| PUT | /api/v1/holidays/{id} | holidays.manage | fields, rowVersion | 200 | same + `HOLIDAY_TOO_OLD`, `CONCURRENCY_CONFLICT` |
| DELETE | /api/v1/holidays/{id} | holidays.manage | rowVersion | 204 | `HOLIDAY_NOT_FOUND` |
| POST | /api/v1/holidays/copy | holidays.manage | fromYear, toYear, officeId | 200 created[], skipped[] | `HOLIDAY_YEAR_INVALID` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LVE-S01 | Given Pune 2026 and no 25 Dec holiday, when added, then 201 and expected hours for Pune employees on that date become 0 | Integration |
| LVE-S02 | Given a holiday exists for (Pune, date), when adding another, then 422 HOLIDAY_DUPLICATE_DATE; same date for Berlin is allowed | Unit |
| LVE-S03 | Given year 2026 selected and date 2027-01-01, then 422 HOLIDAY_DATE_OUT_OF_YEAR | Unit |
| LVE-S04 | Given a holiday on a Saturday (weekly off), then saved, no compensating day, expected stays 0 | Unit |
| LVE-S05 | Given an approved 3-day leave covering a newly added holiday, then working days drop to 2 and one day is refunded to the ledger | Integration |
| LVE-S06 | Given logs already exist on the new holiday, then ack is required and logs remain | Integration |
| LVE-S07 | Given an APPROVED timesheet week, when its holiday is deleted, then the stored snapshot is unchanged | Integration |
| LVE-S08 | Given copy 2025 to 2026, then holidays copied by month-day, existing dates skipped, 29 Feb handled with warning | Unit |
| LVE-S09 | Given a non-admin, when posting, then 403 | Integration |
| LVE-S10 | Given a soft-deleted holiday, then it no longer affects expected hours and the audit row remains | Integration |
| LVE-S11 | Given two admins edit the same row, then second gets 409 CONCURRENCY_CONFLICT | Integration |
| LVE-S12 | Given the page, when office or year changes, then the table reloads, and Copy shows only when the target year is empty | Component |
| LVE-S13 | Given an admin adds a holiday and a developer's calendar and My Day show it | E2E |

---

## LVE-02: Apply for leave (full day, half day, range)

**Purpose.** Employees request leave so expected hours and reminders stay accurate.

**Actors and permissions.** `leaves.apply` (DEV, MGR, ADM), scope self.

**Wireframe: Leave (`/leave`) with Apply form, My leaves, calendar**

```text
| [PageHeader] Leave                         Balance: Casual 7.5 | Sick 4 | Earned 12  [Apply]|
| Tabs: My leaves | Calendar | Approvals [PermissionGate leaves.approve] | Balance (LVE-04)   |
| [DataTable] My leaves: Dates | Type | Days | Status | Approver | Applied | Actions          |
| 21-22 Dec | Casual | 2.0 | [StatusBadge PENDING] | S. Menon | 15 Dec | [Cancel]            |
| 31 Dec    | Sick   | 0.5 | [StatusBadge APPROVED] first half | S. Menon | 20 Dec | [Cancel]    |
+------------------------------- Apply dialog ----------------------------------------------+
| Type* [Casual v]   From* [DatePicker]  To* [DatePicker]                                    |
| Single day: Portion ( ) Full ( ) First half ( ) Second half                                |
| Range: First day [Full | Second half]   Last day [Full | First half]                        |
| Working days counted: 2.0 (weekly offs and holidays excluded)      Reason [..........]    |
| Warnings: "You have 3 logs on 22 Dec" [ack]  "Mandatory event on 22 Dec" [info]           |
| Approver: S. Menon                                                      [Cancel] [Apply]   |
| Calendar tab: month grid with [Holiday] [Leave] [Week-off] [Event] chips [Calendar widget] |
```

**Flow**

```mermaid
flowchart TD
  A[Submit leave request] --> B{Dates valid, type enabled, employed on dates}
  B -- no --> E1[422 code]
  B -- yes --> C[Compute working days via LVE-05]
  C --> D{Working days > 0? no overlap with PENDING/APPROVED? period not locked?}
  D -- no --> E2[422 LEAVE_NO_WORKING_DAYS / LEAVE_OVERLAP / LEAVE_PERIOD_LOCKED]
  D -- yes --> F{Balance ok if enforced}
  F -- no --> E3[422 LEAVE_INSUFFICIENT_BALANCE]
  F -- yes --> G{Existing logs or event conflicts: warnings acked?}
  G -- no --> W[409 WARNINGS_REQUIRE_ACK]
  G -- yes --> H[Tx: save PENDING, reserve balance, audit]
  H --> I[Outbox: notify approver]
```

**Business rules and validations**
1. `endDate >= startDate` (`LEAVE_DATE_RANGE_INVALID`); range <= 90 calendar days (`LEAVE_RANGE_TOO_LONG`). Single-day requests use `singleDayPortion`; ranges use `startPortion` (FULL or SECOND_HALF) and `endPortion` (FULL or FIRST_HALF); a half on a middle day is not possible.
2. Backdating: `startDate >= today - leave.backdateDays` (default 30) else `LEAVE_TOO_OLD`; dates in a week whose timesheet is SUBMITTED or APPROVED give `LEAVE_PERIOD_LOCKED`. Future limit: 365 days.
3. Working days = per date: 0 if weekly off or holiday or outside employment (join and last working date), else 1 (FULL) or 0.5 (half), computed with LVE-05 in the employee's office. All zero gives `LEAVE_NO_WORKING_DAYS`.
4. No overlap with the employee's own PENDING or APPROVED leave on a date and portion (two halves of a day do not overlap; FULL overlaps anything): `LEAVE_OVERLAP`.
5. Type enabled: COMP_OFF needs LVE-06 (`LEAVE_TYPE_NOT_ENABLED`); WORK_FROM_HOME skips approval, balance and overlap-with-leave checks only for its own type (two WFH on one date `LEAVE_OVERLAP`).
6. Balance (when the leave type's `DeductsFromBalance` is true): pending plus approved days of the type for the year must not exceed entitlement (`LEAVE_INSUFFICIENT_BALANCE`); a type with `AllowNegativeBalance` may go negative. Range crossing 31 Dec splits days into the two years.
7. Existing logs on a leave date: warning `LEAVE_HAS_EXISTING_LOGS` (ack). A mandatory event on a leave date: informational `LEAVE_CONFLICTS_MANDATORY_EVENT`. A registered optional event: informational note that registration will be cancelled on approval.
8. Approver = reporting manager; none gives `LEAVE_NO_APPROVER` (admin must set one via EMP-04). The approver must hold `leaves.approve`.
9. Cancel own request: PENDING anytime; APPROVED only if `startDate > today` and period not locked (`LEAVE_CANCEL_NOT_ALLOWED`); cancel releases the reservation and audits. Edit is not supported (cancel and re-apply).
10. `reason` <= 500; required for SICK longer than 2 working days (`LEAVE_REASON_REQUIRED`).
11. Deactivated employees cannot apply. Applying is audited.

**UI states.** Loading skeleton. Empty: "No leave requests" `[EmptyState]`. Error banner. Forbidden: Apply hidden for REV. Stale: balance changed while open; server decides.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| POST | /api/v1/leaves | leaves.apply | type, dates, portions, reason, acks | 201 leave + workingDays | rules above, `WARNINGS_REQUIRE_ACK` |
| POST | /api/v1/leaves/preview | leaves.apply | same | workingDays, warnings, balance after | same validation codes |
| GET | /api/v1/leaves?mine=true&status=&year= | leaves.apply | filters | paged | none |
| POST | /api/v1/leaves/{id}/cancel | leaves.apply | rowVersion | 200 | `LEAVE_CANCEL_NOT_ALLOWED`, `CONCURRENCY_CONFLICT` |
| GET | /api/v1/calendar?month=YYYY-MM | authenticated | month | days with holiday, leave, events | `CALENDAR_MONTH_INVALID` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LVE-S14 | Given a Mon-Tue range, when applying casual leave, then 201 PENDING with workingDays 2.0 and approver notified | Integration |
| LVE-S15 | Given a Fri-Mon range with a Sat-Sun week-off, then workingDays is 2 (weekend excluded) | Unit |
| LVE-S16 | Given a range containing a holiday, then the holiday day is not counted | Unit |
| LVE-S17 | Given only a weekend or holiday selected, then 422 LEAVE_NO_WORKING_DAYS | Unit |
| LVE-S18 | Given single day second half, then workingDays 0.5 | Unit |
| LVE-S19 | Given first half already approved and applying second half same day, then allowed; applying full day gives 422 LEAVE_OVERLAP | Unit |
| LVE-S20 | Given overlapping PENDING leave, then 422 LEAVE_OVERLAP | Unit |
| LVE-S21 | Given end before start, or 91 days, then 422 LEAVE_DATE_RANGE_INVALID / LEAVE_RANGE_TOO_LONG | Unit |
| LVE-S22 | Given start 31 days ago, then 422 LEAVE_TOO_OLD; given dates in an APPROVED timesheet week, then 422 LEAVE_PERIOD_LOCKED | Integration |
| LVE-S23 | Given 3 logs on the leave date, then 409 with LEAVE_HAS_EXISTING_LOGS; acked then 201 | Integration |
| LVE-S24 | Given balance enforced, 1 day left and a 2-day request, then 422 LEAVE_INSUFFICIENT_BALANCE; sick with allowNegative passes | Unit |
| LVE-S25 | Given Dec 30 to Jan 2, then days split across two years' balances | Unit |
| LVE-S26 | Given no reporting manager, then 422 LEAVE_NO_APPROVER | Integration |
| LVE-S27 | Given WORK_FROM_HOME, then auto-APPROVED, balance and expected hours unchanged | Integration |
| LVE-S28 | Given COMP_OFF before LVE-06 is enabled, then 422 LEAVE_TYPE_NOT_ENABLED | Unit |
| LVE-S29 | Given own PENDING leave, when cancelled, then CANCELLED and reservation released; own APPROVED starting yesterday gives LEAVE_CANCEL_NOT_ALLOWED | Integration |
| LVE-S30 | Given a REV user, when applying, then 403 | Integration |
| LVE-S31 | Given an employee joining on Wed, when applying for Mon-Wed, then Mon and Tue are not counted | Unit |
| LVE-S32 | Given the dialog, when dates change, then preview shows working days and warnings, and the half-day controls follow the single-day or range mode | Component |
| LVE-S33 | Given a developer applies, the manager sees it in approvals and the developer's chip shows PENDING | E2E |

---

## LVE-03: Approve or reject leave

**Purpose.** Managers decide on team leave requests; approvals change expected hours and cancel conflicting optional registrations.

**Actors and permissions.** `leaves.approve` (MGR), scope team (direct and indirect reports within teams they manage). Nobody approves their own request.

**Wireframe: Approvals tab (`/leave` > Approvals)**

```text
| [DataTable] Pending (4)   Filter: Employee [v] Type [v] Range [..]                          |
| Employee | Dates       | Days | Type   | Reason        | Conflicts              | Actions        |
| A. Rao   | 21-22 Dec   | 2.0  | Casual | Family event  | 1 mandatory event      | [Approve][Reject]|
| B. Nair  | 31 Dec      | 0.5  | Sick   | -             | none                   | [Approve][Reject]|
| Team calendar strip: who else is off on those days (capacity hint)                          |
| [ConfirmDialog] Reject: Comment* [.........]  [Cancel][Reject]   [EmptyState] "No pending"  |
| Blocked row: "Week is locked (timesheet approved)" -> Approve disabled                       |
```

**Flow**

```mermaid
sequenceDiagram
  participant M as Manager
  participant API as LeavesController
  participant S as LeaveService
  participant T as Timesheet and logs
  M->>API: PATCH /leaves/{id}/approve {rowVersion}
  API->>S: load leave, check scope
  alt not in team or self
    S-->>M: 403 LEAVE_NOT_IN_SCOPE / LEAVE_SELF_APPROVAL
  else status not PENDING
    S-->>M: 409 LEAVE_INVALID_STATE
  else
    S->>T: period locked? logs on full-day dates?
    alt locked or conflicting logs
      S-->>M: 422 LEAVE_PERIOD_LOCKED / LEAVE_CONFLICTS_WITH_WORKLOGS
    else ok
      S->>S: APPROVED, ledger debit, cancel optional event registrations, audit
      S-->>M: 200 (outbox notifies employee)
    end
  end
```

**Business rules and validations**
1. Only PENDING requests change state (`LEAVE_INVALID_STATE`, e.g. employee cancelled meanwhile). Approve and reject are not idempotent: repeat gives `LEAVE_INVALID_STATE`.
2. Scope: employee must be in the approver's team scope (`LEAVE_NOT_IN_SCOPE`, 403). Approving own leave is `LEAVE_SELF_APPROVAL`.
3. A leave touching a week whose timesheet is SUBMITTED or APPROVED cannot be approved (`LEAVE_PERIOD_LOCKED`); the manager must return or unlock the timesheet first. Reject is always allowed.
4. Full-day leave dates with existing non-deleted logs block approval: `LEAVE_CONFLICTS_WITH_WORKLOGS` (lists dates). The developer must remove those logs (within edit window) or cancel the request. Logs on half-day leave days are allowed.
5. Reject needs a comment 3..500 (`LEAVE_COMMENT_REQUIRED`); approve comment optional.
6. On approval: ledger debit for the days per year (LVE-04), registrations to optional events overlapping the leave are cancelled (`REMOVED_LEAVE`, notified), mandatory event sessions become EXCUSED, expected-hours cache invalidated, reminders suppressed for those days.
7. Balance is re-checked at approval when enforced (`LEAVE_INSUFFICIENT_BALANCE`) because other requests may have been approved in between.
8. Concurrency: two approvers or approve versus cancel race resolved by `rowVersion` (`CONCURRENCY_CONFLICT`).
9. Decision audited with comment. The employee is notified through the outbox after commit.
10. Approving after the leave dates have passed is allowed (retro sick leave) unless locked.

**UI states.** Loading skeleton, Empty "No pending requests", Error, Forbidden (tab hidden without `leaves.approve`), Stale: row removed with message "Already decided or cancelled".

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/leaves/approvals?status=PENDING&employeeId= | leaves.approve | filters | paged with conflicts | `FORBIDDEN` |
| PATCH | /api/v1/leaves/{id}/approve | leaves.approve | comment?, rowVersion | 200 | `LEAVE_INVALID_STATE`, `LEAVE_NOT_IN_SCOPE`, `LEAVE_SELF_APPROVAL`, `LEAVE_PERIOD_LOCKED`, `LEAVE_CONFLICTS_WITH_WORKLOGS`, `LEAVE_INSUFFICIENT_BALANCE`, `CONCURRENCY_CONFLICT` |
| PATCH | /api/v1/leaves/{id}/reject | leaves.approve | comment, rowVersion | 200 | `LEAVE_COMMENT_REQUIRED`, `LEAVE_INVALID_STATE`, `LEAVE_NOT_IN_SCOPE` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LVE-S34 | Given a pending leave from a team member, when approved, then APPROVED, ledger debit, audit and employee notified | Integration |
| LVE-S35 | Given approval, then the employee's expected hours on those days become 0 (full) or half (half-day) via LVE-05 | Integration |
| LVE-S36 | Given a manager of another team, then 403 LEAVE_NOT_IN_SCOPE | Integration |
| LVE-S37 | Given a manager approving own leave, then 422 LEAVE_SELF_APPROVAL | Unit |
| LVE-S38 | Given a timesheet SUBMITTED for the week, then approve gives 422 LEAVE_PERIOD_LOCKED; reject succeeds | Integration |
| LVE-S39 | Given a full-day leave date with logs, then approve gives 422 LEAVE_CONFLICTS_WITH_WORKLOGS listing dates; after deleting logs it succeeds | Integration |
| LVE-S40 | Given half-day leave with logs on that day, then approve succeeds | Unit |
| LVE-S41 | Given reject without comment, then 422 LEAVE_COMMENT_REQUIRED | Unit |
| LVE-S42 | Given the employee cancelled just before, then 409 LEAVE_INVALID_STATE | Integration |
| LVE-S43 | Given two approvers act simultaneously, then one succeeds and one gets CONCURRENCY_CONFLICT or LEAVE_INVALID_STATE with one ledger debit | Integration |
| LVE-S44 | Given an optional event registration on a leave day, then approval cancels it and notifies | Integration |
| LVE-S45 | Given a mandatory event session on the leave day, then the session becomes EXCUSED | Integration |
| LVE-S46 | Given balance dropped by another approval, then approve gives 422 LEAVE_INSUFFICIENT_BALANCE | Integration |
| LVE-S47 | Given a retroactive sick leave in an open week, then approval succeeds | Integration |
| LVE-S48 | Given the approvals table, then rows with a locked period disable Approve with the reason, and Reject opens a dialog requiring comment | Component |
| LVE-S49 | Given approve then the employee's My Day shows the day as leave, and logging on it is blocked | E2E |

---

## LVE-04: Leave balance (P2)

**Purpose.** Show how many days of each leave type an employee has, used and pending, and enforce limits when enabled.

**Actors and permissions.** The catalog says ALL roles but defines no balance permission. Assumed: own balance needs only authentication; a manager's team balance uses `leaves.approve` (team); no all-employees view (see report).

**Wireframe: Balance tab (`/leave` > Balance)**

```text
| Year [2026 v]                                                       Employee [me v] (mgr) |
| [DataTable] Type    | Entitlement | Carried | Used | Pending | Available | Expires        |
|             Casual  | 12.0        | 0       | 4.5  | 2.0     | 5.5       | 31 Dec 2026     |
|             Sick    | 6.0         | 0       | 2.0  | 0       | 4.0       |                 |
|             Earned  | 15.0        | 3.0     | 6.0  | 0       | 12.0      |                 |
|             Comp-off| (see LVE-06 ledger)                                                  |
| Ledger [DataTable] Date | Entry type | Leave | Days | Balance after                       |
| Policy note: "Pro-rated for joiners: 12 x 7/12 = 7.0 (rounded to 0.5)"                    |
```

**Flow**

```mermaid
flowchart TD
  A[Open Balance] --> B[GET balance year]
  B --> C[Sum ledger entries per type]
  C --> D[Available = entitlement + carried + adjustments - used - pending]
  D --> E[Render; ledger on expand]
  F[Leave approve / cancel / reject / holiday added / year rollover] --> G[Append ledger entry, never update]
```

**Business rules and validations**
1. Balance is derived from an append-only ledger: `ACCRUAL`, `CARRY_FORWARD`, `ADJUSTMENT` (manual, ADM, reason), `RESERVE` (pending), `DEBIT` (approved), `REFUND` (cancel, reject, holiday overlap), `EXPIRY`.
2. Annual entitlement per type from the leave type's effective-dated entitlement (CFG-05). Joiners and leavers are pro-rated by months remaining, rounded to the nearest 0.5 (join on or before the 15th counts the month).
3. Pending requests reserve days (`RESERVE`); reject and cancel add `REFUND`; approval converts the reserve to `DEBIT`.
4. Days are counted in working days (0.5 granularity) after holidays and weekly offs; holiday added later refunds.
5. Year is the calendar year of the leave date; a range over year end debits each year.
6. Negative available is blocked for types that deduct from balance (except types with `AllowNegativeBalance`); the UI always shows the value, never hides negatives caused by adjustments.
7. Carry-forward on 1 Jan by job: up to `leave.carryForwardMax.<TYPE>` days; idempotent per (employee, year, type).
8. Own balance: any signed-in user. Another employee's: only within team scope for a manager (`FORBIDDEN` otherwise).
9. Manual adjustment (P2, ADM) is out of the catalog; not exposed until a permission code exists.

**UI states.** Loading, Empty (no entitlement configured: "Leave policy not configured"), Error, Forbidden for other employees, Stale: values refresh on every leave state change.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/leaves/balance?employeeId=&year= | authenticated (self) / leaves.approve (team) | year, employee | per type breakdown | `FORBIDDEN`, `LEAVE_YEAR_INVALID` |
| GET | /api/v1/leaves/balance/ledger?employeeId=&year=&type= | same | filters | entries | `FORBIDDEN` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LVE-S50 | Given entitlement 12, 4.5 used, 2 pending, then available 5.5 | Unit |
| LVE-S51 | Given a joiner on 16 May, then entitlement 12 x 7/12 rounded to 0.5 (7.0) | Unit |
| LVE-S52 | Given a pending leave rejected, then REFUND restores available | Integration |
| LVE-S53 | Given an approved leave covering a new holiday, then a REFUND of 1 day appears | Integration |
| LVE-S54 | Given a leave Dec 30 to Jan 2, then Dec and Jan years debited separately | Unit |
| LVE-S55 | Given carry-forward max 5 and 8 days left, then 5 carried; running the job twice does not duplicate | Integration |
| LVE-S56 | Given a manager requests an outside-team employee, then 403 | Integration |
| LVE-S57 | Given policy not configured, then empty state "Leave policy not configured" | Component |
| LVE-S58 | Given the ledger is expanded, then entries sum to the balance shown | Component |

---

## LVE-05: Expected-hours calculator (shared service, X backend)

**Purpose.** One authoritative service answering "how many minutes should this employee work on this date", used by logs, reminders, timesheets, reports and leave.

**Actors and permissions.** Internal service `IExpectedHoursCalculator`; read endpoint requires `reports.view.self` (own), `reports.view.team` (team) or `reports.view.all`.

**Sequence diagram (no screen)**

```mermaid
sequenceDiagram
  participant C as Caller (log rule, timesheet, report)
  participant X as ExpectedHoursCalculator
  participant R as Repositories (employee, office, holidays, leaves)
  C->>X: GetDays(employeeId, fromDate, toDate)
  X->>R: bulk load employee history, offices, holidays, approved leaves (one query each)
  loop each date in range
    X->>X: 1 employment, 2 office, 3 week-off, 4 holiday, 5 base minutes, 6 leave fraction
    X->>X: expected = base - leaveMinutes, reason code
  end
  X-->>C: DayExpectation[] (date, expectedMinutes, baseMinutes, reason, leaveFraction, holidayId, timeZoneId)
```

**Formula (exact)**

For employee E and work date D (a `DateOnly` in E's office zone):
1. **Employment:** if `D < E.joinDate` or (`E.lastWorkingDate` set and `D > E.lastWorkingDate`): `expected = 0`, reason `NOT_EMPLOYED`.
2. **Office L** = E's effective-dated office on D (history, so a transfer mid-week changes the rule per date).
3. **Weekly off:** if `D.DayOfWeek` is in L's week-off set: `0`, reason `WEEKLY_OFF`.
4. **Holiday:** if a non-deleted holiday exists for `(L, D)`: `0`, reason `HOLIDAY`. (Holiday on a weekly off reports `WEEKLY_OFF`; both give 0.)
5. **Base minutes:** `base = E.contractedMinutesPerDay` effective on D (part-time: e.g. 240 for a 4h employee; default `workday.hoursPerDay x 60`), integer minutes, > 0 and <= 1440.
6. **Leave:** `fraction = min(1, sum of approved leave fractions on D)` where FULL = 1, FIRST_HALF or SECOND_HALF = 0.5; PENDING, REJECTED, CANCELLED and WORK_FROM_HOME count as 0.
7. `leaveMinutes = floor(base x fraction)` (half of an odd number of minutes rounds down); `expected = base - leaveMinutes` (so the working half rounds up). Reason `FULL_LEAVE` if fraction = 1, `HALF_LEAVE` if 0 < fraction < 1, else `WORKING_DAY`.
8. A weekly off, holiday, full leave or not-employed day is never negative or positive-adjusted by logged work: working on them is "extra" (LOG-08), not expected.
9. Events never change `expected`. Event time arrives as logged minutes (if the type CountsAsWork). Mandatory events on a half-day-leave day count only if the session lies in the working half (otherwise attendance is rejected, EVT-04).
10. Week and range totals = sum of daily `expected`. Utilization uses `expected - leaveMinutes` terms from the same output.
11. Result is deterministic for (employee, date) given the data; it is computed live for open weeks and **snapshotted** on timesheet submit (TMS-01), so later holiday or leave edits do not alter SUBMITTED or APPROVED weeks.

**Edge cases and their answers**

| Case | Result |
|---|---|
| Holiday on Saturday | 0, reason WEEKLY_OFF, no substitute day |
| Half-day leave plus half-day event (event inside the working half) | expected = base/2 (rounded up), event minutes logged count against that |
| Half-day leave plus event in the leave half | event attendance rejected (EVENT_ATTENDEE_ON_LEAVE), expected unchanged |
| Two half-day leaves (first and second) same day | fraction 1, expected 0, reason FULL_LEAVE |
| Part-time employee 4h/day, half-day leave | 240 - 120 = 120 |
| Part-time employee changes contract mid-week | each date uses the contract effective on that date |
| Employee in Mumbai on Mumbai holiday; colleague in Berlin | Mumbai 0, Berlin base (different office calendars) |
| Office with Fri-Sat weekend | week-off set from office, not hard-coded |
| Joined Wednesday | Mon-Tue NOT_EMPLOYED, Wed-Fri normal; week expected = 3 days |
| Left on Thursday (lastWorkingDate) | Fri onward NOT_EMPLOYED; Thu counts |
| Transfer Pune to Berlin on Wednesday | Mon-Tue Pune rules, Wed onward Berlin rules |
| Time zone: a date is an office-local DateOnly | "today" for Tokyo and Los Angeles differ; callers must pass the employee's local date |
| DST change day | minutes are per date, not clock hours; a 23h or 25h day still expects `base` |
| Base 445 min, half leave | leave 222, expected 223 |
| Week spanning year end | per-date logic, no week-year assumption |
| Pending leave | does not reduce expected |
| Leave over a holiday | holiday wins (0), no leave minutes, balance not consumed |
| Date range > 366 days | rejected `RANGE_TOO_LARGE` |

**Business rules and validations**
1. Range `from <= to`, max 366 days (`RANGE_TOO_LARGE`, `DATE_RANGE_INVALID`).
2. Unknown employee: `EMPLOYEE_NOT_FOUND`; deactivated employees still compute for history.
3. Bulk-load per call: no per-date queries (<= 6 queries per call, regardless of range).
4. Cache per (office, year) holidays and week-off sets; invalidated on LVE-01 or CFG-04 changes. Leaves are not cached across requests.
5. The calculator never throws for a missing holiday or leave; invalid contract data (base 0 or > 1440) raises `EXPECTED_HOURS_CONFIG_INVALID` at save time of the employee, not here.
6. Strategy seam: weekly pattern, holiday source and leave source are interfaces, so tests use fakes and new rules (optional holidays, shift patterns) can be added without edits.

**UI states.** No screen. Consumers show `reason` chips (Holiday, Week-off, Half-day leave, Not employed).

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/calendar/expected-hours?employeeId=&from=&to= | reports.view.self / team / all | employee, range | days[] and totals | `RANGE_TOO_LARGE`, `DATE_RANGE_INVALID`, `FORBIDDEN`, `EMPLOYEE_NOT_FOUND` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LVE-S59 | Given a normal Monday, base 480, then expected 480 reason WORKING_DAY | Unit |
| LVE-S60 | Given Saturday and Sunday for the default office, then 0 WEEKLY_OFF | Unit |
| LVE-S61 | Given a holiday on Saturday, then 0 and reason WEEKLY_OFF | Unit |
| LVE-S62 | Given a holiday on Wednesday, then 0 HOLIDAY | Unit |
| LVE-S63 | Given approved first-half leave, then 240 HALF_LEAVE | Unit |
| LVE-S64 | Given first-half plus second-half approved, then 0 FULL_LEAVE | Unit |
| LVE-S65 | Given PENDING, REJECTED, CANCELLED and WFH leaves, then expected unchanged | Unit |
| LVE-S66 | Given half-day leave plus a half-day event in the working half, then expected 240 and the 120-min event log counts toward it | Integration |
| LVE-S67 | Given part-time 240 with half-day leave, then 120 | Unit |
| LVE-S68 | Given base 445 with half-day leave, then expected 223 | Unit |
| LVE-S69 | Given contract change effective Wed (480 to 240), then Mon-Tue 480, Wed onward 240 | Unit |
| LVE-S70 | Given Mumbai holiday and a Berlin colleague, then Mumbai 0 and Berlin 480 | Unit |
| LVE-S71 | Given an office with Fri-Sat weekend, then Fri and Sat 0, Sun 480 | Unit |
| LVE-S72 | Given joinDate Wed, then Mon-Tue NOT_EMPLOYED and week total 3 x base | Unit |
| LVE-S73 | Given lastWorkingDate Thu, then Fri-Sun NOT_EMPLOYED and Thu counts | Unit |
| LVE-S74 | Given transfer Pune to Berlin on Wed, then per-date office rules apply | Unit |
| LVE-S75 | Given the DST change date, then expected still equals base | Unit |
| LVE-S76 | Given week 28 Dec to 3 Jan with 1 Jan holiday, then correct per-date totals across the year end | Unit |
| LVE-S77 | Given leave over a holiday, then 0 with reason HOLIDAY and no leave minutes | Unit |
| LVE-S78 | Given a 367-day range, then 422 RANGE_TOO_LARGE | Unit |
| LVE-S79 | Given a 31-day range, then at most 6 database queries are issued | Integration |
| LVE-S80 | Given a holiday edit, then the cached result for that office is invalidated and the next call reflects it | Integration |
| LVE-S81 | Given a SUBMITTED timesheet, when a holiday is added afterwards, then the live calculator changes but the timesheet snapshot does not | Integration |
| LVE-S82 | Given a developer asks for a teammate's hours, then 403; manager of that team 200; REV with reports.view.all 200 | Integration |

---

## LVE-06: Comp-off earn and use (P3)

**Purpose.** Convert approved weekend or holiday work into leave credit and let employees spend it.

**Actors and permissions.** Earning is automatic from LOG-08 confirmations. Use: `leaves.apply` (type COMP_OFF) and approval by `leaves.approve` (team). Viewing: same as LVE-04.

**Wireframe: Comp-off ledger section of the Balance tab**

```text
| Comp-off      Available 1.5 days    Expiring soon: 0.5 on 15 Jan 2027                    |
| [DataTable] Earned on | Source log           | Days | Expires    | Used | Status           |
| 14 Dec 2026 (Sat)     | PRJ-12 release 300m  | 0.5  | 12 Feb 2027| 0    | AVAILABLE        |
| 25 Dec 2026 (Fri)     | Incident 480m        | 1.0  | 23 Feb 2027| 1.0  | USED (21 Jan)    |
| [Apply COMP_OFF leave] uses the oldest expiring credit first (FIFO)                     |
```

**Flow**

```mermaid
flowchart TD
  A[WorkingHolidayConfirmed logId] --> B{Credit for log exists?}
  B -- yes --> Z[Ignore: idempotent]
  B -- no --> C[Days = 1.0 if date total >= 480m, 0.5 if >= 240m, else none]
  C --> D[Create credit expiresAt = date + compoff.expiryDays]
  E[Apply COMP_OFF leave] --> F[Select credits FIFO by expiry]
  F --> G{Enough unexpired days?}
  G -- no --> H[422 COMPOFF_INSUFFICIENT]
  G -- yes --> I[Reserve credits, then debit on approval]
  J[Daily job] --> K[Expire unused credits past expiresAt]
```

**Business rules and validations**
1. One credit per source log date per employee (unique `(employeeId, workDate)`); thresholds `compoff.halfDayMinMinutes` 240 and `compoff.fullDayMinMinutes` 480 on the sum of CONFIRMED flagged logs of that date; later confirmations top up the same credit (never above 1.0).
2. Expiry default 60 days from the work date (`compoff.expiryDays`); expired credits are written off by an idempotent job (EXPIRY ledger entry).
3. Use through leave type COMP_OFF only; the days requested must be covered by unexpired available credit at the leave start date (`COMPOFF_INSUFFICIENT`); FIFO consumption; half-day use consumes 0.5.
4. Revocation: rejecting a confirmed source log or deleting it revokes unused credit; if already used, `WORKING_HOLIDAY_ALREADY_USED` blocks rejection (LOG-08).
5. Cancelling a COMP_OFF leave restores the credit unless it expired meanwhile.
6. Credits are never convertible to cash and never exceed the ledger; all movements are ledger entries and audited.

**UI states.** Loading, Empty "No comp-off credits", Error, Forbidden (other employees), Stale values after leave actions.

**API**

| Method | Path | Permission | Request | Response | Errors |
|---|---|---|---|---|---|
| GET | /api/v1/compoff/credits?employeeId=&status= | authenticated (self) / leaves.approve (team) | filters | credits and available | `FORBIDDEN` |
| POST | /api/v1/leaves (type COMP_OFF) | leaves.apply | as LVE-02 | 201 | `COMPOFF_INSUFFICIENT`, `LEAVE_TYPE_NOT_ENABLED` |

**Scenarios**

| ID | Given / When / Then | Layer |
|---|---|---|
| LVE-S83 | Given 300 min confirmed on a Saturday, then a 0.5-day credit with expiry 60 days out | Integration |
| LVE-S84 | Given 480 min confirmed, then a 1.0-day credit; given 200 min, then none | Unit |
| LVE-S85 | Given the confirmation event delivered twice, then one credit | Integration |
| LVE-S86 | Given two credits expiring on different dates, when using 1.0, then the earliest-expiring is consumed first | Unit |
| LVE-S87 | Given credit expired yesterday, when applying comp-off, then 422 COMPOFF_INSUFFICIENT | Unit |
| LVE-S88 | Given the expiry job runs twice, then one EXPIRY entry per credit | Integration |
| LVE-S89 | Given a COMP_OFF leave cancelled before expiry, then credit restored | Integration |
| LVE-S90 | Given the source log is deleted before use, then credit revoked | Integration |
