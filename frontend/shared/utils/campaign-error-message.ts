import { HttpErrorResponse } from '@angular/common/http';

export function campaignErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return 'Cannot reach the campaign API. Check that the backend is running, then try again.';
    }
    if (error.status === 400) {
      return 'Check the campaign name (1-100 characters) and description (up to 2000 characters).';
    }
    if (error.status === 401 || error.status === 403) {
      return 'You do not have access to these campaigns.';
    }
  }

  return 'The campaign request failed. Please try again.';
}
