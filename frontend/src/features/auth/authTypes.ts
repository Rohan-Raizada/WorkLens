export interface CurrentUser {
  id: string;
  displayName: string;
  email: string;
  permissions: string[];
  mustChangePassword: boolean;
}

export type AuthState =
  | { status: 'loading' }
  | { status: 'failed' }
  | { status: 'anonymous'; reason: 'none' | 'signedOut' | 'signOutUnconfirmed' | 'expired' }
  | { status: 'authenticated'; user: CurrentUser };
