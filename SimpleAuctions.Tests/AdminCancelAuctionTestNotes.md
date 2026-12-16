# Users are non-admin by default. Only an admin can cancel. Cancellation keeps the auction and bids for history, marks it cancelled, and gives it no winner.”



Admin is logged in and tries to cancel an auction → allowed; auction is marked cancelled.
Normal user is logged in and tries to cancel → denied; auction stays unchanged.
Nobody is logged in and tries to cancel → denied; auction stays unchanged.

 
 # Exploratory Test Notes: Admin Cancels an Auction

## Proposed rules

- Only a logged-in user with `IsAdmin = true` may cancel an auction.
- Users are non-admin by default; admin status is assigned through a trusted setup process.
- Cancellation marks the auction as cancelled. It does not delete the auction or its bids.
- Cancelled auctions remain available in auction details/history.
- Cancelled auctions are excluded from active-auction results.
- A cancelled auction has no winner.
- A normal user or logged-out user cannot cancel an auction.
- Cancelling an already-ended auction or cancelling the same auction twice is rejected.

**Status:** Proposed; confirm with the group before implementation.

## Test data

- One admin user.
- One normal user.
- One ongoing auction with at least one bid.
- One ended auction.
- Keep the auction IDs and user IDs in the test record.

## Exploratory cases

| Case | Setup and request | Expected result | Actual result |
|---|---|---|---|
| Admin cancels ongoing auction | Log in as admin; send the planned cancel request for the ongoing auction | Success response; auction is marked cancelled; auction and bids remain in history; no winner | Not tested |
| Normal user tries to cancel | Log in as normal user; send the same request | `403 Forbidden`; auction and bids are unchanged | Not tested |
| Logged-out user tries to cancel | Clear the session cookie; send the request | `401 Unauthorized`; auction and bids are unchanged | Not tested |
| Auction does not exist | Send cancel request with an unknown auction ID while logged in as admin | `404 Not Found` | Not tested |
| Auction already ended | Admin tries to cancel an ended auction | Conflict response; auction remains ended | Not tested |
| Auction already cancelled | Admin repeats cancellation | Conflict response; auction remains cancelled | Not tested |

## Observations

- Cancellation cannot be tested through the API yet because the admin cancel endpoint is not implemented.
- Current schema has an `is_admin` user field, but the auction schema still needs a cancellation status field.
