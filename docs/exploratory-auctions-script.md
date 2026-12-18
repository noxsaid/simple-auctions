# Manual & Exploratory Test Script – Create Auction & My Auctions

**Owner:** Rameel  
**Last Updated Date:** 2026-12-18  
**Environment:** Local API, Postman  
**Endpoints covered:**
- `POST /api/auctions` (Create auction)
- `GET /api/auctions/myauction` (Get logged-in seller's auctions and lifecycle state)
- `GET /api/auctions?category=...` (Filter auctions by category)

## Prerequisites
- API is running locally
- MySQL database is running with the updated `auctions` schema (`description`, `startPrice`, `category`, `startTime`, `endTime`).

---

## 1. Create Auction (`POST /api/auctions`)

| ID | Test Case | Steps / Input | Expected Result | Actual Result | Pass/Fail |
| --- | --- | --- | --- | --- | --- |
| 1 | Unauthenticated request | Ensure no user is logged in (logout or clear cookies). Send `POST /api/auctions` with valid JSON body. | `401 Unauthorized`. No auction is created in the database. | 401 | Pass |
| 2 | Valid auction (happy path) | Log in as **User A**. Send valid body with `name`, `description`, `startPrice` (> 0), `category`: `"Automatic"`, `startTime` in the future (UTC), and `endTime` after `startTime`. | `201 Created`. Response includes the created auction with server-assigned `sellerId` matching **User A**. | 201 | Pass |
| 3 | Category normalization | Log in as **User A**. Send valid body with `category`: `"manual"` (lowercase) or `"AUTOMATIC"` (uppercase). | `201 Created`. Category is normalized and saved consistently as `Manual` / `Automatic`. | 201 | Pass |
| 4 | Invalid category (free text) | Log in as **User A**. Send valid body with `category`: `"Semi-auto"` or `"Electric"`. | `400 Bad Request` with a clear error message stating only `Automatic` or `Manual` is allowed. | 400 | Pass |
| 5 | Missing or empty description | Log in as **User A**. Send body with `description`: `""` or omitted. | `400 Bad Request` with error message about required description. | 400 | Pass |
| 6 | Zero or negative start price | Log in as **User A**. Send body with `startPrice`: `0` and again with `startPrice`: `-100`. | `400 Bad Request` with error message that `startPrice` must be greater than 0. | 400 | Pass |
| 7 | End time in the past | Log in as **User A**. Send body with `endTime` set earlier than current UTC time. | `400 Bad Request` with error message that `endTime` cannot be in the past. | 400 | Pass |
| 8 | End time before start time | Log in as **User A**. Send body with `endTime` earlier than `startTime`. | `400 Bad Request` with error message that `endTime` must be after `startTime`. | 400 | Pass |

---

## 2. My Auctions (`GET /api/auctions/myauction`)

| ID | Test Case | Steps / Input | Expected Result | Actual Result | Pass/Fail |
| --- | --- | --- | --- | --- | --- |
| 1 | Unauthenticated request | Log out / clear cookies. Send `GET /api/auctions/myauction`. | `401 Unauthorized`. | 401 | Pass |
| 2 | Seller isolation (only own auctions) | Log in as **User A** and create an auction. Log in as **User B** and call `GET /api/auctions/myauction`. | `200 OK`. **User B** does **not** see **User A**'s auction. | 200 | Pass |
| 3 | State: `not_started` | Log in as **User A**. Create an auction with `startTime` in the future. Call `GET /api/auctions/myauction`. | `200 OK`. Auction is listed with `state`: `"not_started"`. | 200 | Pass |
| 4 | State: `ongoing` | Create an auction with `startTime` now (or in the past) and `endTime` in the future. Call `GET /api/auctions/myauction`. | `200 OK`. Auction is listed with `state`: `"ongoing"`. | 200 | Pass |
| 5 | State: `ended_without_bids` | Create a short-lived auction (e.g. ends in 10 seconds) with no bids. Wait until after `endTime`, then call `GET /api/auctions/myauction`. | `200 OK`. Auction is listed with `state`: `"ended_without_bids"`. | 200 | Pass |
| 6 | State: `ended_with_bids` | Create a short-lived auction. Log in as **User B** and place a valid bid before `endTime`. Wait until after `endTime`, log back in as **User A**, and call `GET /api/auctions/myauction`. | `200 OK`. Auction is listed with `state`: `"ended_with_bids"`. | 200 | Pass |

---

## 3. Filter Auctions by Category (`GET /api/auctions?category=...`)

| ID | Test Case | Steps / Input | Expected Result | Actual Result | Pass/Fail |
| --- | --- | --- | --- | --- | --- |
| 1 | Filter valid category (`Manual` / `Automatic`) | Ensure auctions exist in both categories. Send `GET /api/auctions?category=Automatic`. | `200 OK`. Only auctions with category `Automatic` are returned. | 200 | Pass |
| 2 | Case-insensitive filtering | Send `GET /api/auctions?category=manual` (lowercase) or `AUTOMATIC` (uppercase). | `200 OK`. Category is normalized and returns matching auctions consistently. | 200 | Pass |
| 3 | Invalid category filter | Send `GET /api/auctions?category=Electric` or free text. | `400 Bad Request` with a clear error message stating only `Automatic` or `Manual` is allowed. | 400 | Pass |
| 4 | No category parameter | Send `GET /api/auctions` without a query string. | `200 OK`. Returns ALL auctions regardless of category, including ended and cancelled ones. | 200 | Pass |