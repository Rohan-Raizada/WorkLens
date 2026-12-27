import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export const PAGE_SIZE = 25;

export interface EmployeeSummary {
  id: string;
  employeeCode: string;
  displayName: string;
  email: string;
  roles: string[];
  isActive: boolean;
  teamName?: string | null;
  managerName?: string | null;
  passwordChangePending?: boolean;
}

export interface EmployeePage {
  items: EmployeeSummary[];
  totalCount: number;
}

export interface RoleOption {
  id: string;
  name: string;
  /** Who fills a one-person role. */
  holderName?: string | null;
}

export interface NewEmployee {
  firstName: string;
  lastName: string;
  email: string;
  joiningDate: string;
  roleIds: string[];
  officeId: string | null;
  teamId?: string | null;
}

export interface Credential {
  email: string;
  temporaryPassword: string;
}

export const listEmployees = (
  page: number,
  filters: Record<string, string> = {},
): Promise<EmployeePage> => {
  const query = new URLSearchParams({ page: page.toString(), pageSize: PAGE_SIZE.toString() });
  Object.entries(filters).forEach(([key, value]) => {
    if (value !== '') query.set(key, value);
  });
  return apiRequest(`${ApiRoutes.Employees}?${query.toString()}`);
};

export const listTeamOptions = (): Promise<RoleOption[]> =>
  apiRequest(`${ApiRoutes.Teams}?includeInactive=false`);

export const listRoleOptions = (): Promise<RoleOption[]> => apiRequest(ApiRoutes.Roles);

export const createEmployee = (input: NewEmployee): Promise<Credential> =>
  apiRequest(ApiRoutes.Employees, { method: 'POST', body: input });

export const resetPassword = (id: string): Promise<Credential> =>
  apiRequest(`${ApiRoutes.Employees}/${encodeURIComponent(id)}/reset-password`, { method: 'POST' });

export interface EmployeeDetail extends EmployeeSummary {
  joiningDate: string;
  roleIds: string[];
  managerId: string | null;
  officeId: string | null;
  version: string;
}

export type EmployeeChanges = Pick<
  EmployeeDetail,
  'displayName' | 'email' | 'joiningDate' | 'officeId'
>;

const employeePath = (id: string): string => `${ApiRoutes.Employees}/${encodeURIComponent(id)}`;

export const getEmployee = (id: string): Promise<EmployeeDetail> => apiRequest(employeePath(id));

export const updateEmployee = (
  person: EmployeeDetail,
  changes: EmployeeChanges,
): Promise<EmployeeDetail> =>
  apiRequest(employeePath(person.id), { method: 'PUT', body: changes, ifMatch: person.version });

export const deactivateEmployee = (person: EmployeeDetail): Promise<undefined> =>
  apiRequest(`${employeePath(person.id)}/deactivate`, { method: 'POST', ifMatch: person.version });

export const reactivateEmployee = (id: string): Promise<Credential> =>
  apiRequest(`${employeePath(id)}/reactivate`, { method: 'POST' });

export interface ManagerOption {
  id: string;
  displayName: string;
  canApproveLeave: boolean;
}

export const listManagerOptions = (id: string): Promise<ManagerOption[]> =>
  apiRequest(`${employeePath(id)}/manager-options`);

export const setRoles = (person: EmployeeDetail, roleIds: string[]): Promise<EmployeeDetail> =>
  apiRequest(`${employeePath(person.id)}/roles`, {
    method: 'PUT',
    body: { roleIds },
    ifMatch: person.version,
  });

export const setManager = (
  person: EmployeeDetail,
  managerId: string | null,
): Promise<EmployeeDetail> =>
  apiRequest(`${employeePath(person.id)}/manager`, {
    method: 'PUT',
    body: { managerId },
    ifMatch: person.version,
  });

export interface OfficeOption {
  id: string;
  name: string;
  isActive: boolean;
}

export const listOfficeOptions = (): Promise<OfficeOption[]> => apiRequest(ApiRoutes.Offices);
