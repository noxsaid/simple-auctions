# Exploratory & Manual Test Script – Bids (Buyer Stories)

- **Date:** 2026-12-18 (17:07:12 CET)
- **Environment:** Local API (`http://localhost:5000`, `ASPNETCORE_ENVIRONMENT=Development`)
- **Tool:** Postman Collection Runner (`Bids (Buyer Stories)`, Environment: `none`, Iterations: `1`)
- **Run summary:** 24/24 tests passed, 0 failed, 0 skipped, 0 errors (Duration: `9s 380ms`, Avg. response time: `183 ms`)
- **Note:** The collection starts and ends logged out so runs do not affect each other.

| # | Request / Step | Method & Endpoint | Expected result | Actual result | Pass/Fail |
| --- | --- | --- | --- | --- | --- |
| 1 | Logout (start clean) | `DELETE /api/auth/login` | `204 No Content` | `204` (`354 ms`) — Logout returns 204 No Content | Pass |
| 2 | GET bids – 404 when auction does not exist | `GET /api/auctions/999999/bids` | `404 Not Found` | `404` (`2900 ms`) — Non-existent auction returns 404 Not Found | Pass |
| 3 | POST place bid – 401 when not logged in | `POST /api/auctions/1/bids` | `401 Unauthorized` | `401` (`32 ms`) — Placing bid when not logged in returns 401 Unauthorized | Pass |
| 4 | Register Seller | `POST /api/users` | `201 Created` | `201` (`216 ms`) — Seller registered (201) | Pass |
| 5 | Login Seller | `POST /api/auth/login` | `200 OK` | `200` (`114 ms`) — Seller logged in (200) | Pass |
| 6 | Setup active auction for bidding | `POST /api/auctions` | `201 Created` | `201` (`48 ms`) — Active auction created (201) | Pass |
| 7 | Setup future auction (not started) | `POST /api/auctions` | `201 Created` | `201` (`22 ms`) — Future auction created (201) | Pass |
| 8 | Setup short-lived auction (will expire) | `POST /api/auctions` | `201 Created` | `201` (`18 ms`) — Short-lived auction created (201) | Pass |
| 9 | POST place bid – 400 seller cannot bid on own auction | `POST /api/auctions/43/bids` | `400 Bad Request` | `400` (`41 ms`) — Seller bidding on own auction returns 400 | Pass |
| 10 | GET bids – 200 empty list before any bids | `GET /api/auctions/43/bids` | `200 OK` (`[]`) | `200` (`31 ms`) — Auction with no bids returns 200 and empty array | Pass |
| 11 | Register Buyer 1 | `POST /api/users` | `201 Created` | `201` (`109 ms`) — Buyer 1 registered (201) | Pass |
| 12 | Login Buyer 1 | `POST /api/auth/login` | `200 OK` | `200` (`147 ms`) — Buyer 1 logged in (200) | Pass |
| 13 | POST place bid – 404 when auction does not exist | `POST /api/auctions/999999/bids` | `404 Not Found` | `404` (`11 ms`) — Bidding on non-existent auction returns 404 Not Found | Pass |
| 14 | POST place bid – 400 auction has not started yet | `POST /api/auctions/44/bids` | `400 Bad Request` | `400` (`12 ms`) — Bidding before auction startTime returns 400 | Pass |
| 15 | POST place bid – 400 first bid below startPrice | `POST /api/auctions/43/bids` | `400 Bad Request` | `400` (`12 ms`) — First bid below startPrice returns 400 | Pass |
| 16 | POST place valid first bid – 201 Created | `POST /api/auctions/43/bids` | `201 Created` | `201` (`28 ms`) — Valid first bid returns 201 Created with bid data | Pass |
| 17 | Register Buyer 2 | `POST /api/users` | `201 Created` | `201` (`130 ms`) — Buyer 2 registered (201) | Pass |
| 18 | Login Buyer 2 | `POST /api/auth/login` | `200 OK` | `200` (`93 ms`) — Buyer 2 logged in (200) | Pass |
| 19 | POST place bid – 400 lower than highest bid | `POST /api/auctions/43/bids` | `400 Bad Request` | `400` (`13 ms`) — Bid lower than current highest returns 400 | Pass |
| 20 | POST place bid – 400 equal to highest bid | `POST /api/auctions/43/bids` | `400 Bad Request` | `400` (`11 ms`) — Bid equal to current highest returns 400 | Pass |
| 21 | POST place valid higher bid – 201 Created | `POST /api/auctions/43/bids` | `201 Created` | `201` (`17 ms`) — Valid higher bid returns 201 Created | Pass |
| 22 | GET bids – 200 returns placed bids for auction | `GET /api/auctions/43/bids` | `200 OK` | `200` (`14 ms`) — Returns all placed bids for the auction (200 OK) | Pass |
| 23 | POST place bid – 400 auction has already ended | `POST /api/auctions/45/bids` | `400 Bad Request` | `400` (`15 ms`) — Bidding after auction endTime returns 400 | Pass |
| 24 | Logout (end clean) | `DELETE /api/auth/login` | `204 No Content` | `204` (`4 ms`) — Logout at end returns 204 No Content | Pass |

## Notes / Known Limitations
- All 24 assertions in `Bids (Buyer Stories)` passed on the local API run above (`0` failed, `0` skipped, `0` errors).
- Known limitation (separate concurrent test, not covered by this sequential Postman run): simultaneous equal bids can all be accepted because the code reads `MAX(amount)` first and saves the bid afterward without a SQL transaction or row lock (`FOR UPDATE`).