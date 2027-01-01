import { apiRequest } from '@/shared/api/apiClient';
import { ApiRoutes } from '@/shared/constants/apiRoutes';

export interface BlockerTypeInput {
  code: string;
  name: string;
}

export interface BlockerType extends BlockerTypeInput {
  id: string;
  isActive: boolean;
  version: string;
}

const typePath = (id: string): string => `${ApiRoutes.BlockerTypes}/${encodeURIComponent(id)}`;

export const listBlockerTypes = (): Promise<BlockerType[]> => apiRequest(ApiRoutes.BlockerTypes);

export const saveBlockerType = (
  type: BlockerType | null,
  input: BlockerTypeInput,
): Promise<BlockerType> =>
  type === null
    ? apiRequest(ApiRoutes.BlockerTypes, { method: 'POST', body: input })
    : apiRequest(typePath(type.id), { method: 'PUT', body: input, ifMatch: type.version });

export const setBlockerTypeActive = (type: BlockerType, isActive: boolean): Promise<BlockerType> =>
  apiRequest(`${typePath(type.id)}/${isActive ? 'activate' : 'deactivate'}`, {
    method: 'POST',
    ifMatch: type.version,
  });

export const reorderBlockerTypes = (orderedIds: string[]): Promise<BlockerType[]> =>
  apiRequest(`${ApiRoutes.BlockerTypes}/reorder`, { method: 'PUT', body: orderedIds });
