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
}

export interface EmployeePage {
  items: EmployeeSummary[];
  totalCount: number;
}

export interface RoleOption {
  id: string;
  name: string;
}

export interface NewEmployee {
  firstName: string;
  lastName: string;
  email: string;
  joiningDate: string;
  roleIds: string[];
}

export interface Credential {
  email: string;
  temporaryPassword: string;
}

export const listEmployees = (page: number): Promise<EmployeePage> =>
  apiRequest(`${ApiRoutes.Employees}?page=${page.toString()}&pageSize=${PAGE_SIZE.toString()}`);

export const listRoleOptions = (): Promise<RoleOption[]> => apiRequest(ApiRoutes.Roles);

export const createEmployee = (input: NewEmployee): Promise<Credential> =>
  apiRequest(ApiRoutes.Employees, { method: 'POST', body: input });

export const resetPassword = (id: string): Promise<Credential> =>
  apiRequest(`${ApiRoutes.Employees}/${encodeURIComponent(id)}/reset-password`, { method: 'POST' });
