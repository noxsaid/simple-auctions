# Exploratory & Manual Test Script – Bids (Buyer Stories)

- **Date:** 2026-12-18 (17:07 CET)
- **Environment:** Local API (`http://localhost:5000`, `ASPNETCORE_ENVIRONMENT=Development`)
- **Branch:** `added-docs`
- **Tool:** Postman Collection Runner (`Bids (Buyer Stories)`, Environment: `none`, Iterations: `1`)
- **Run summary:** 24/24 tests passed, 0 failed, 0 skipped, 0 errors (Duration: `9s 380ms`, Avg. response time: `183 ms`)
- **Note:** Collections start (and end) logged out so one collection run does not affect the next.

| # | Request / Step | Method & Endpoint | Expected result | Actual result | Pass/Fail |
| --- | --- | --- | --- | --- | --- |
| 1 | Logout (start clean) | `DELETE /api/auth/login` | `204 No Content` | `204 No Content` — *Logout returns 204 No Content* | Pass |
| 2 | GET bids – 404 when auction does not exist | `GET /api/auctions/999999/bids` | `404 Not Found` | `404 Not Found` — *Non-existent auction returns 404 Not Found* | Pass |
| 3 | POST place bid – 401 when not logged in | `POST /api/auctions/1/bids` | `401 Unauthorized` | `401 Unauthorized` — *Placing bid when not logged in returns 401 Unauthorized* | Pass |
| 4 | Register Seller | `POST /api/users` | `201 Created` | `201 Created` — *Seller registered (201)* | Pass |
| 5 | Login Seller | `POST /api/auth/login` | `200 OK` | `200 OK` — *Seller logged in (200)* | Pass |
| 6 | Setup active auction for bidding | `POST /api/auctions` | `201 Created` | `201 Created` *(copy exact assertion text from Runner)* | Pass |
| 7 | Setup future auction (not started) | `POST /api/auctions` | `201 Created` | *[copy status + assertion text from Runner]* | Pass |
| 8 | Setup short-lived auction (will expire) | `POST /api/auctions` | `201 Created` | *[copy status + assertion text from Runner]* | Pass |
| 9 | POST place bid – 400 seller cannot bid on own auction | `POST /api/auctions/{id}/bids` | `400 Bad Request` | *[copy status + message from Runner]* | Pass |
| 10 | GET bids – 200 empty list before any bids | `GET /api/auctions/{id}/bids` | `200 OK` (`[]`) | *[copy status + assertion text from Runner]* | Pass |
| 11 | Register Buyer 1 | `POST /api/users` | `201 Created` | *[copy status + assertion text from Runner]* | Pass |
| 12 | Login Buyer 1 | `POST /api/auth/login` | `200 OK` | *[copy status + assertion text from Runner]* | Pass |
| 13 | POST place bid – 404 when auction does not exist | `POST /api/auctions/{id}/bids` | `404 Not Found` | *[copy status + message from Runner]* | Pass |
| 14 | POST place bid – 400 auction has not started yet | `POST /api/auctions/{id}/bids` | `400 Bad Request` | *[copy status + message from Runner]* | Pass |
| 15 | POST place bid – 400 first bid below startPrice | `POST /api/auctions/{id}/bids` | `400 Bad Request` | *[copy status + message from Runner]* | Pass |
| 16 | POST place valid first bid – 201 Created | `POST /api/auctions/{id}/bids` | `201 Created` | *[copy status + assertion text from Runner]* | Pass |
| 17 | Register Buyer 2 | `POST /api/users` | `201 Created` | *[copy status + assertion text from Runner]* | Pass |
| 18 | Login Buyer 2 | `POST /api/auth/login` | `200 OK` | *[copy status + assertion text from Runner]* | Pass |
| 19 | POST place bid – 400 lower than highest bid | `POST /api/auctions/{id}/bids` | `400 Bad Request` | *[copy status + message from Runner]* | Pass |
| 20+ | *(Add remaining rows if scrolled below step 19 to account for all 24 tests)* | ... | ... | *[copy from Runner]* | Pass |

## Notes / Known Limitations
- All 24 assertions in `Bids (Buyer Stories)` passed on the local API run above (`0` failed, `0` skipped, `0` errors).
- Known limitation (from concurrent testing, separate from this sequential Postman run): simultaneous equal bids can all be accepted due to reading `MAX(amount)` and inserting without a SQL transaction/row lock (`FOR UPDATE`).