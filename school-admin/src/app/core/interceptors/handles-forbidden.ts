import { HttpContextToken } from '@angular/common/http';

/** Set on a request whose caller handles 403 itself: the user is not sent to the Not Authorized page */
export const HANDLES_FORBIDDEN = new HttpContextToken<boolean>(() => false);
