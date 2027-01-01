import { MutationCache, QueryClient } from '@tanstack/react-query';
import { errorCodeOf } from '@/shared/api/ApiError';
import { errorMessageFor, Messages } from '@/shared/constants/messages';
import { notify } from '@/shared/notify';

/**
 * Every save says that it worked, unless its screen already does (`meta.silent`).
 * Failures are shown beside the form; `meta.showError` is for actions with nowhere to show one.
 */
export const createQueryClient = (): QueryClient =>
  new QueryClient({
    defaultOptions: { queries: { retry: false } },
    mutationCache: new MutationCache({
      onSuccess: (...[, , , mutation]) => {
        if (mutation.meta?.['silent'] !== true) {
          notify({ severity: 'success', text: Messages.saved });
        }
      },
      onError: (...[error, , , mutation]) => {
        if (mutation.meta?.['showError'] === true) {
          notify({ severity: 'error', text: errorMessageFor(errorCodeOf(error)) });
        }
      },
    }),
  });
