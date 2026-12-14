# Exploratory Test Note: List Auctions I Have Bid On

**Feature:** `GET /api/users/me/bids`  
**Date:** 2026-12-14  
**Environment:** Local API at `http://localhost:5000`, Postman, test database  
**Test users:** User 2 (`bidder1@example.test`), User 3 (`other-bidder@example.test`)

## Test 1 — Unauthenticated access is denied

**Setup:** Removed the Postman session cookie.  
**Request:** `GET /api/users/me/bids`  
**Expected:** `401 Unauthorized`  
**Actual:** `401 Unauthorized`  
**Result:** Pass

## Test 2 — Return auctions bidder 2 bid on, including an active auction

**Setup:** Logged in as user 2. User 2 had bids on auctions 4, 5, 6, 10, and 13. Auction 13 was created with a future end time and then bid on by user 2.  
**Request:** `GET /api/users/me/bids`  
**Expected:** `200 OK`; return auctions user 2 bid on, including ended and active auctions.  
**Actual:** `200 OK`; returned auction IDs **4, 5, 6, 10, and 13**. Auction 13 appeared in the response.  
**Result:** Pass for the observed records.

## Test 3 — Exclude an auction user 2 did not bid on

**Setup:** Auction 11 was created by user 3. User 2 did not bid on it.  
**Request:** `GET /api/users/me/bids` while logged in as user 2  
**Expected:** Auction 11 is absent.  
**Actual:** Auction 11 was absent from the response.  
**Result:** Pass

## Notes and limits

- The returned IDs matched the DataGrip query for auctions with bids by user 2.
- Ended auctions appeared in the list.
- This was manual exploratory/API testing in Postman. It does not replace the required unit and integration tests.
- Exact timestamps and full response bodies can be added from Postman if required for submission.
