/** Text of the application settings screen. */
export const SettingMessages = {
  title: 'Application settings',
  save: 'Save all',
  discard: 'Discard',
  saved: 'Settings saved.',
  invalid: 'Enter a value in the allowed range.',
  warningAboveLimit: 'Must not be above the daily hour limit.',
  tooFewKinds: 'Keep at least three kinds of character required.',
  groups: {
    workLogs: 'Work logs and tasks',
    blockers: 'Blockers',
    passwords: 'Passwords',
  },
  labels: {
    'worklog.dailyHourLimit': 'Daily hour limit',
    'worklog.dailyHourWarning': 'Daily hour warning',
    'worklog.editWindowDays': 'Edit window (days)',
    'task.selfAssignEnabled': 'Developers may assign tasks to themselves',
    'blocker.escalationWorkingDays': 'Escalate a blocker after (working days)',
    'security.password.minLength': 'Minimum password length',
    'security.password.requireUpper': 'Require a capital letter',
    'security.password.requireLower': 'Require a small letter',
    'security.password.requireDigit': 'Require a digit',
    'security.password.requireSymbol': 'Require a symbol',
  },
  range: (min: number, max: number): string => `${min.toString()} to ${max.toString()}`,
} as const;
