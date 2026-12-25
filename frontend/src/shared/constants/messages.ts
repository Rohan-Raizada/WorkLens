import { ErrorCodes } from '@/shared/constants/errorCodes';

/** All user-visible text, so it can be translated later (PLT-15). */
export const Messages = {
  appName: 'WorkLens',
  signIn: 'Sign in',
  signOut: 'Sign out',
  signOutUnconfirmed:
    'You are signed out on this screen, but the server could not be reached to end the session. Reconnect and reload this page to finish signing out.',
  email: 'Email',
  password: 'Password',
  showPassword: 'Show password',
  hidePassword: 'Hide password',
  emailRequired: 'Enter a valid email address.',
  passwordRequired: 'Enter your password.',
  changePassword: 'Change password',
  mustChange: 'You must set a new password before continuing.',
  currentPassword: 'Current password',
  newPassword: 'New password',
  confirmPassword: 'Confirm new password',
  passwordsDiffer: 'The passwords do not match.',
  updatePassword: 'Update password',
  cancel: 'Cancel',
  accessDenied: 'Access denied',
  accessDeniedDetail: 'You do not have permission to view this page.',
  notFound: 'Page not found',
  goHome: 'Go to the home page',
  sessionExpired: 'Your session has expired',
  signInAgain: 'Sign in again',
  comingSoon: 'This screen has not been built yet.',
  loadFailed: 'Your account could not be loaded.',
  retry: 'Try again',
  loading: 'Loading',
  skipToContent: 'Skip to content',
  mainNavigation: 'Main',
  openMenu: 'Open menu',
  signInSubtitle: 'Welcome back. Enter your work account to continue.',
  accountHelp: 'No account or forgot your password? Ask your administrator.',
  tagline: 'See the work clearly.',
  highlightLog: 'Log your day in minutes',
  highlightApprove: 'Timesheets your manager can trust',
  highlightReport: 'Progress reports without the chasing',
  useDarkMode: 'Use dark mode',
  useLightMode: 'Use light mode',
  capsLockOn: 'Caps Lock is on.',
  toggleSidebar: 'Collapse or expand the sidebar',
  sessionExpiredDetail: 'Sign in again to carry on where you left off.',
  goodMorning: 'Good morning',
  goodAfternoon: 'Good afternoon',
  goodEvening: 'Good evening',
  jumpTo: 'Jump to',
  noShortcuts: 'Your role has no screens yet. Ask your administrator for access.',
  passwordStrength: 'Password strength',
  ruleMet: 'Met',
  ruleNotMet: 'Not met',
} as const;

const errorMessages: Record<string, string> = {
  [ErrorCodes.InvalidCredentials]: 'Email or password is incorrect, or the account is unavailable.',
  [ErrorCodes.CurrentPasswordInvalid]: 'The current password is not correct.',
  [ErrorCodes.PasswordUnchanged]: 'The new password must differ from the current one.',
  [ErrorCodes.PasswordPolicyViolation]: 'The new password does not meet the password rules.',
  [ErrorCodes.RateLimited]: 'Too many attempts. Please wait before trying again.',
  [ErrorCodes.ConcurrencyConflict]: 'Somebody else changed this. Reload to see their version.',
  [ErrorCodes.RoleNotFound]: 'This role no longer exists.',
  [ErrorCodes.RoleNameDuplicate]: 'Another role already has this name.',
  [ErrorCodes.RoleCannotGrantUnheld]: 'You cannot grant a permission you do not hold.',
  [ErrorCodes.RoleSystemProtected]: 'This role cannot be changed or deleted.',
  [ErrorCodes.RoleInUse]: 'Somebody still has this role. Remove it from them first.',
  [ErrorCodes.RoleLastRoleManager]: 'Somebody active must still be able to manage roles.',
  [ErrorCodes.RoleLimitReached]: 'The maximum number of roles has been reached.',
  [ErrorCodes.EmailDuplicate]: 'An employee with this email already exists.',
  [ErrorCodes.EmployeeRoleInvalid]: 'A selected role no longer exists. Reload and try again.',
  [ErrorCodes.JoiningDateInvalid]: 'The joining date is out of range.',
  [ErrorCodes.CannotDeactivateSelf]: 'You cannot deactivate your own account.',
  [ErrorCodes.LastAccountManager]: 'Somebody active must still be able to manage accounts.',
  [ErrorCodes.NotInactive]: 'This account is already active.',
  [ErrorCodes.NotActive]: 'Reactivate the account first.',
  [ErrorCodes.RolesRequired]: 'Choose at least one role.',
  [ErrorCodes.CannotChangeOwnRoles]: 'You cannot change your own roles.',
  [ErrorCodes.ManagerInvalid]: 'Choose another active employee as manager.',
  [ErrorCodes.ManagerCycle]: 'This would create a reporting loop.',
  [ErrorCodes.HasActiveReports]: 'Give the people who report to them another manager first.',
  [ErrorCodes.EmployeeOfficeInvalid]: 'Choose an active office.',
  [ErrorCodes.TimezoneInvalid]: 'Choose a time zone from the list.',
  [ErrorCodes.OfficeCodeExists]: 'Another office already has this code.',
  [ErrorCodes.OfficeNameExists]: 'Another office already has this name.',
  [ErrorCodes.OfficeTimezoneLocked]: 'The time zone is fixed once people belong to the office.',
  [ErrorCodes.OfficeInUse]: 'Move its employees to another office first.',
  [ErrorCodes.LastActiveOffice]: 'At least one office must stay active.',
  [ErrorCodes.CategoryCodeExists]: 'Another category already has this code.',
  [ErrorCodes.CategoryNameExists]: 'Another category already has this name.',
  [ErrorCodes.LastActiveCategory]: 'At least one category must stay active.',
  [ErrorCodes.ValidationFailed]: 'Check the details and try again.',
  [ErrorCodes.ScopeExceedsCaller]: 'This needs permissions you do not hold yourself.',
  [ErrorCodes.Network]: 'The server cannot be reached. Check your connection and try again.',
};

export const tooManyAttempts = (seconds: number): string =>
  `Too many attempts. Try again in ${seconds.toString()} seconds.`;

export const errorMessageFor = (code: string): string =>
  errorMessages[code] ?? 'Something went wrong. Please try again.';

export const violationMessages: Record<string, string> = {
  MIN_LENGTH: 'It is too short.',
  MAX_LENGTH: 'It is too long.',
  REQUIRES_UPPER: 'Add an upper-case letter.',
  REQUIRES_LOWER: 'Add a lower-case letter.',
  REQUIRES_DIGIT: 'Add a number.',
  REQUIRES_SYMBOL: 'Add a symbol.',
  CONTAINS_USER_INFO: 'Do not use your name or email.',
};

const ruleLabels: Record<string, string> = {
  REQUIRES_UPPER: 'An upper-case letter',
  REQUIRES_LOWER: 'A lower-case letter',
  REQUIRES_DIGIT: 'A number',
  REQUIRES_SYMBOL: 'A symbol',
  CONTAINS_USER_INFO: 'Not your name or email',
};

export const passwordRuleLabels = (code: string, minLength: number): string =>
  ruleLabels[code] ?? `${minLength.toString()} characters or more`;
