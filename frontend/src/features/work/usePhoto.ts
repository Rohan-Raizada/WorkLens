import { useQuery } from '@tanstack/react-query';
import { apiBlob } from '@/shared/api/apiClient';

export const photoKey = (employeeId: string): string[] => ['photo', employeeId];

/** The picture as a data address, so there is nothing to release afterwards. */
async function loadPhoto(employeeId: string): Promise<string> {
  const blob = await apiBlob(`/photos/${employeeId}`);
  if (blob.size === 0) return '';
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => {
      resolve(typeof reader.result === 'string' ? reader.result : '');
    };
    reader.onerror = () => {
      reject(new Error('The photo could not be read.'));
    };
    reader.readAsDataURL(blob);
  });
}

/** Empty when the person has no photo. */
export function usePhoto(employeeId: string): string {
  const photo = useQuery({
    queryKey: photoKey(employeeId),
    queryFn: () => loadPhoto(employeeId),
    retry: false,
  });
  return photo.data ?? '';
}
