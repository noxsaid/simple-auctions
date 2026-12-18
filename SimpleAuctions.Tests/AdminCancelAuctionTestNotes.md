# Exploratory Test Notes: Admin Cancels an Auction

## Agreed rules

- Only a logged-in user with `IsAdmin = true` may cancel an auction.
- Cancellation marks the auction as cancelled; it does not delete the auction or its bids.
- Cancelled auctions remain in the list and details, with `isCancelled: true`.
- A cancelled auction has no winner, even after its scheduled end time.
- New bids on cancelled auctions are rejected with `400 Bad Request`.
- Cancelling an ended auction or an already-cancelled auction returns `409 Conflict`.

## Endpoint and response order

`POST /api/auctions/{id}/cancel`

1. No login session → `401 Unauthorized`.
2. Logged in but not an admin → `403 Forbidden`.
3. Auction does not exist → `404 Not Found`.
4. Auction has ended or is already cancelled → `409 Conflict`.
5. Otherwise, mark it cancelled and return `200 OK`.

## Manual API test results

**Date:** 2026-12-17  
**Environment:** Local development API, Postman, test database

| Test | Setup and request | Expected | Actual | Result |
| --- | --- | ---: | ---: | --- |
| Logged-out user attempts cancellation | Logged out with `DELETE /api/auth/login`, then posted to `/api/auctions/{auctionId}/cancel` | 401 Unauthorized | 401 Unauthorized | Pass |
| Normal user attempts cancellation | Logged in as `bidder@example.test`, then posted to `/api/auctions/{auctionId}/cancel` | 403 Forbidden | 403 Forbidden | Pass |
| Admin cancels nonexistent auction | Logged in as `bidder1@example.test`, then posted to `/api/auctions/99999/cancel` | 404 Not Found | 404 Not Found | Pass |
| Admin tries to cancel an ended auction | Created a new auction, set its `end_time` to a past time in the test database, then posted to `/api/auctions/{auctionId}/cancel` as admin | 409 Conflict | 409 Conflict | Pass |

**Summary:** All four manual API checks returned the expected status codes.
