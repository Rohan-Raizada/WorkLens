import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface Profile {
  employeeCode: string;
  displayName: string;
  preferredName: string | null;
  email: string;
  phone: string | null;
  teamName: string | null;
  managerName: string | null;
  officeName: string | null;
  roles: string[];
  joiningDate: string;
  version: string;
}

const path = `${ApiRoutes.Employees}/me`;

export const getProfile = (): Promise<Profile> => apiRequest(path);

export const saveProfile = (
  profile: Profile,
  changes: { preferredName: string; phone: string },
): Promise<Profile> => apiRequest(path, { method: 'PUT', body: changes, ifMatch: profile.version });
