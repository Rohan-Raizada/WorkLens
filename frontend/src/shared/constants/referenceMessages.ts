/** Text of the leave type and blocker type screens. */
export const ReferenceMessages = {
  code: 'Code',
  codeHelp: 'Capitals, digits and underscores. Cannot change later.',
  name: 'Name',
  status: 'Status',
  actions: 'Actions',
  active: 'Active',
  inactive: 'Inactive',
  yes: 'Yes',
  no: 'No',
  save: 'Save',
  activate: 'Activate',
  deactivate: 'Deactivate',
  activateDetail: 'People can choose it again.',
  deactivateDetail: 'People can no longer choose it. Existing records keep it.',
  editFor: (name: string): string => `Edit ${name}`,
  activateFor: (name: string): string => `Activate ${name}`,
  deactivateFor: (name: string): string => `Deactivate ${name}`,
  upFor: (name: string): string => `Move ${name} up`,
  downFor: (name: string): string => `Move ${name} down`,
} as const;

export const LeaveTypeMessages = {
  title: 'Leave types',
  newType: 'New leave type',
  empty: 'No leave types yet.',
  behavior: 'Behaviour',
  behaviors: { Standard: 'Standard', CompOff: 'Comp-off', Informational: 'Informational' },
  requiresApproval: 'Requires approval',
  deductsFromBalance: 'Deducts from balance',
  allowHalfDay: 'Allow half days',
  allowNegativeBalance: 'Allow negative balance',
  reasonAfter: 'Reason required after (days)',
  carryForward: 'Carry forward (days)',
  entitlement: 'Days per year',
  fromYear: 'From year',
} as const;

export const BlockerTypeMessages = {
  title: 'Blocker types',
  newType: 'New blocker type',
  empty: 'No blocker types yet.',
  order: 'Order',
} as const;
