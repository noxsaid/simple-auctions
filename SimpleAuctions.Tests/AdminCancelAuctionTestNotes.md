# Exploratory Test Notes: Admin Cancels an Auction

## Proposed rules

- Only a logged-in user with `IsAdmin = true` may cancel an auction.
- Users are non-admin by default; admin status is assigned through a trusted setup process.
- Cancellation marks the auction as cancelled. It does not delete the auction or its bids.
- Cancelled auctions remain available in auction details/history.
- Cancelled auctions stay in the auction list and show `isCancelled: true`.
- A cancelled auction has no winner.
- A normal user or logged-out user cannot cancel an auction.
- Bids on a cancelled auction are rejected with `400 Bad Request`.
- Cancelling an already-ended auction or cancelling the same auction twice is rejected with `409 Conflict`.

## Endpoint and response order

Cancellation uses `POST /api/auctions/{id}/cancel`. Check conditions in this order:

1. No login session → `401 Unauthorized`.
2. Logged in but not an admin → `403 Forbidden`.
3. Auction does not exist → `404 Not Found`.
4. Auction has ended or is already cancelled → `409 Conflict`.
5. Otherwise, mark it cancelled and return `200 OK`.

`GET /api/auctions/{id}` must return `winnerId: null` whenever the auction is cancelled, including when its end time has passed.

**Status:** Proposed; confirm with the group before implementation.

## Test data

- One admin user.
- One normal user.
- One ongoing auction with at least one bid.
- One ended auction.
- Keep the auction IDs and user IDs in the test record.

# Exploratory Test Notes: Admin Cancels an Auction

## Proposed rules

- Only a logged-in user with `IsAdmin = true` may cancel an auction.
- Users are non-admin by default; admin status is assigned through a trusted setup process.
- Cancellation marks the auction as cancelled. It does not delete the auction or its bids.
- Cancelled auctions remain available in auction details/history.
- Cancelled auctions stay in the auction list and show `isCancelled: true`.
- A cancelled auction has no winner.
- A normal user or logged-out user cannot cancel an auction.
- Bids on a cancelled auction are rejected with `400 Bad Request`.
- Cancelling an already-ended auction or cancelling the same auction twice is rejected with `409 Conflict`.

## Endpoint and response order

Cancellation uses `POST /api/auctions/{id}/cancel`. Check conditions in this order:

1. No login session → `401 Unauthorized`.
2. Logged in but not an admin → `403 Forbidden`.
3. Auction does not exist → `404 Not Found`.
4. Auction has ended or is already cancelled → `409 Conflict`.
5. Otherwise, mark it cancelled and return `200 OK`.

`GET /api/auctions/{id}` must return `winnerId: null` whenever the auction is cancelled, including when its end time has passed.

**Status:** Proposed; confirm with the group before implementation.

## Test data

- One admin user.
- One normal user.
- One ongoing auction with at least one bid.
- One ended auction.
- Keep the auction IDs and user IDs in the test record.

Exploratory Test Notes: Admin Cancels an Auction

Proposed rules
- Only a logged-in user with IsAdmin = true may cancel an auction.
- Users are non-admin by default; admin status is assigned through a trusted setup process.
- Cancellation marks the auction as cancelled. It does not delete the auction or its bids.
- Cancelled auctions remain available in auction details and history.
- Cancelled auctions stay in the auction list and show isCancelled: true.
- A cancelled auction has no winner.
- Bids on a cancelled auction are rejected with 400 Bad Request.
- Cancelling an ended auction or cancelling the same auction twice is rejected with 409 Conflict.
Endpoint and response order

Cancellation uses POST /api/auctions/{id}/cancel. Check conditions in this order:
1. No login session → 401 Unauthorized.
2. Logged in but not an admin → 403 Forbidden.
3. Auction does not exist → 404 Not Found.
4. Auction has ended or is already cancelled → 409 Conflict.
5. Otherwise, mark it cancelled and return 200 OK.
GET /api/auctions/{id} must return winnerId: null whenever the auction is cancelled, including when its end time has passed.

Test data
- One admin user.
- One normal user.
- One ongoing auction with at least one bid.
- One ended auction.
- Record the auction IDs and user IDs used.
Exploratory cases
1. Admin cancels an ongoing auction
   Setup: Log in as admin and send the cancel request.
   Expected: 200 OK; auction is marked cancelled; auction and bids remain in history; no winner.
2. Normal user tries to cancel
   Setup: Log in as a normal user and send the cancel request.
   Expected: 403 Forbidden; auction and bids are unchanged.
3. Logged-out user tries to cancel
   Setup: Clear the session cookie and send the cancel request.
   Expected: 401 Unauthorized; auction and bids are unchanged.
4. Auction does not exist
   Setup: As admin, send a cancel request with an unknown auction ID.
   Expected: 404 Not Found.
5. Auction has already ended
   Setup: As admin, try to cancel an ended auction.
   Expected: 409 Conflict; auction remains ended.
6. Auction is already cancelled
   Setup: As admin, repeat the cancellation request.
   Expected: 409 Conflict; auction remains cancelled.
7. Bid on a cancelled auction
   Setup: Try to place a bid on an auction marked cancelled.
   Expected: 400 Bad Request; no bid is saved.
8. Cancelled auction remains listed
   Setup: List auctions after cancellation.
   Expected: Auction remains in the list and shows isCancelled: true.
9. Cancelled auction has no winner
   Setup: Get the cancelled auction details, including after its end time.
   Expected: winnerId is null.
Status: Proposed; confirm the rules and response codes with the group before implementation.

Current observations
- The cancel endpoint is not implemented yet.
- The users table/model has an is_admin property.
- The auctions schema still needs a cancellation status field.

## Manual API test results

**Date:** 2026-12-17  
**Environment:** Local API in development; Postman; test database  
**Endpoint:** `POST /api/auctions/{2}/cancel`

| Test | Setup and request | Expected | Actual | Result |
|---|---|---:|---:|---|
| Logged-out user attempts cancellation | Sent `DELETE /api/auth/login`, then posted to `/api/auctions/{auctionId}/cancel` | 401 Unauthorized | 401 Unauthorized | Pass |
| Normal user attempts cancellation | Logged in as `bidder@example.test`, then posted to `/api/auctions/{auctionId}/cancel` | 403 Forbidden | 403 Forbidden | Pass |
| Admin cancels nonexistent auction | Logged in as `bidder1@example.test`, then posted to `/api/auctions/99999/cancel` | 404 Not Found | 404 Not Found | Pass |
| Admin cancels ended auction | Created a new auction, changed its `end_time` to a past time in the test database, then posted to `/api/auctions/{2}/cancel` as admin | 409 Conflict | 409 Conflict | Pass |

**Summary:** All four manual cancellation checks returned the expected status codes.