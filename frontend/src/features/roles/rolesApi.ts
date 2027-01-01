import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface RoleSummary {
  id: string;
  code: string;
  name: string;
  description: string;
  permissionCount: number;
  employeeCount: number;
  isSystem: boolean;
}

export interface RoleDetail {
  id: string;
  code: string;
  name: string;
  description: string;
  isSystem: boolean;
  isSingleHolder?: boolean;
  employeeCount: number;
  permissionCodes: string[];
  version: string;
}

export interface PermissionItem {
  code: string;
  description: string;
  requires: string[];
}

export interface PermissionGroup {
  module: string;
  permissions: PermissionItem[];
}

export interface RoleInput {
  name: string;
  description: string;
  permissionCodes: string[];
  isSingleHolder?: boolean;
}

/** The role and version being replaced, or nothing for a new role. */
export type RoleTarget = Pick<RoleDetail, 'id' | 'version'> | null;

const roleRoute = (id: string): string => `${ApiRoutes.Roles}/${encodeURIComponent(id)}`;

export const listRoles = (): Promise<RoleSummary[]> => apiRequest(ApiRoutes.Roles);

export const getRole = (id: string): Promise<RoleDetail> => apiRequest(roleRoute(id));

export const listPermissions = (): Promise<PermissionGroup[]> => apiRequest(ApiRoutes.Permissions);

export const saveRole = (target: RoleTarget, input: RoleInput): Promise<RoleDetail> =>
  target === null
    ? apiRequest(ApiRoutes.Roles, { method: 'POST', body: input })
    : apiRequest(roleRoute(target.id), { method: 'PUT', body: input, ifMatch: target.version });

export const deleteRole = async (id: string): Promise<void> => {
  const { version } = await getRole(id);
  await apiRequest(roleRoute(id), { method: 'DELETE', ifMatch: version });
};
