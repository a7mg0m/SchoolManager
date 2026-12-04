import { HttpContextToken } from '@angular/common/http';

/** Set on a request whose caller handles 403 itself: the user is not sent to the Not Authorized page */
export const HANDLES_FORBIDDEN = new HttpContextToken<boolean>(() => false);

/**
 * Set on a request whose caller shows its own message for a refusal (400, 403, 404, 409, 503):
 * no notification and no Not Authorized page. A 401 still signs the user out.
 */
export const HANDLES_ERRORS = new HttpContextToken<boolean>(() => false);
