# Car Auction Rules

These are the business rules for **Simple Auctions**, a car auction API. They are the basis for our unit, integration and API tests.

If a rule changes, update this document first, then the code and the tests.

## 1. Auction model

- **Type:** English auction (ascending). Bids are open, and the highest bid wins when time runs out.
- **Products:** cars, in the category `Automatic` or `Manual`.
- **Time:** all times are stored and compared in UTC, using the server clock.

## 2. Users and login

### Register (`POST /api/users`)

- Email is trimmed and lowercased before it is checked.
- Email must be a valid address, at most 254 characters, with at most 64 characters before `@`.
- The domain must contain a dot, with at least 2 characters after the last dot.
- Password must not be empty or only whitespace, and may be at most 128 characters.
- Invalid input returns `400`. An already registered email returns `409`. Success returns `201`.
- New users are never admin.

### Login, session and logout (`/api/auth/login`)

- `POST`: a blank email, an empty password, an email over 254 characters or a password over 128 characters returns `400`.
- `POST`: an unknown email, a wrong password or an unreadable stored hash returns `401`. Success returns `200`.
- `GET`: returns `200` when logged in, otherwise `401`.
- `DELETE`: always returns `204`, also when already logged out.
- A session ends after 30 minutes without activity.

## 3. Who may do what

| Method and endpoint | Who |
| --- | --- |
| `GET /`, `GET /health` | Everyone |
| `POST /api/users` | Everyone |
| `POST /api/auth/login`, `DELETE /api/auth/login` | Everyone |
| `GET /api/auth/login` | Logged-in user |
| `GET /api/users/{id}` | Logged-in user, own ID only (another ID returns `403`) |
| `GET /api/users/me/bids` | Logged-in user |
| `GET /api/auctions`, `GET /api/auctions/active`, `GET /api/auctions/{id}` | Everyone |
| `GET /api/auctions/myauction` | Logged-in user, own auctions only |
| `POST /api/auctions` | Any logged-in user |
| `GET /api/auctions/{id}/bids` | Everyone |
| `POST /api/auctions/{id}/bids` | Logged-in user, except the seller |
| `POST /api/auctions/{id}/cancel` | Admin only |

A request that requires login returns `401` without it.

**Admin:** users have an `is_admin` field (default `false`). Only an admin may cancel an auction: `POST /api/auctions/{id}/cancel`.

- Not logged in returns `401`, and a logged-in user who is not admin returns `403`.
- An auction that does not exist returns `404`.
- An auction that has ended or is already cancelled returns `409`. Success returns `200`.
- An auction that has not started yet can also be cancelled.
- A cancelled auction keeps its bids and stays in `GET /api/auctions` with `isCancelled: true`, but it is not in `GET /api/auctions/active`.
- New bids on a cancelled auction return `400`, and it never has a winner.

## 4. Creating an auction

The seller is always the logged-in user.

| Field | Rule |
| --- | --- |
| `name` | Required, 1–200 characters after trimming |
| `description` | Required, not only whitespace |
| `startPrice` | Greater than 0 |
| `category` | `Automatic` or `Manual`, any letter case |
| `startTime` | Year 1000 or later. May be in the past or the future |
| `endTime` | Year 1000 or later, in the future, and after `startTime` |

Name and description are saved trimmed. Invalid input returns `400`. Success returns `201`.

## 5. Auction states and time limits

| Time | State | Bidding |
| --- | --- | --- |
| `now < startTime` | `not_started` | Rejected |
| `startTime <= now < endTime` | `ongoing` | Allowed |
| `now >= endTime` | ended | Rejected |

- Exactly at `startTime`, bidding is open.
- Exactly at `endTime`, bidding is closed and the auction is ended.
- Late bids do not extend the auction.
- In `myauction`, an ended auction is `ended_with_bids` or `ended_without_bids`.

## 6. Bidding

Checks run in this order, and the first failure stops the request:

1. The user is logged in, otherwise `401`.
2. The auction exists, otherwise `404`.
3. The auction is not cancelled.
4. The auction has started.
5. The auction has not ended.
6. The bidder is not the seller.
7. The amount is greater than 0.
8. The amount has at most 2 decimals.
9. **First bid:** the amount is at least `startPrice`.
10. **Later bids:** the amount is strictly higher than the current highest bid.

A failure in steps 3–10 returns `400`. An accepted bid returns `201`.

**Minimum raise:** there is no fixed step. A raise of 0.01 is enough.

## 7. Price and winner

- `currentPrice` is the highest bid, or `null` if there are no bids.
- `winnerId` is `null` until the auction has ended.
- After the end, the highest bidder wins. If two bids are equal, the earliest one wins. With no bids, `winnerId` stays `null`.
- A cancelled auction never has a winner.
- Bid history is sorted by amount (highest first). Equal bids are sorted by time in `GET /api/auctions/{id}` and by bid ID in `GET /api/auctions/{id}/bids`, so the earliest comes first.

## 8. Listing and viewing

- `GET /api/auctions` returns all auctions, ordered by ID.
- `?category=Automatic|Manual` filters by category (any letter case). An invalid value returns `400`, and a blank value returns all auctions.
- `?status=not_started|ongoing|ended` filters by state (any letter case). An invalid value returns `400`, and a blank value returns all auctions.
- `category` and `status` can be combined, and then an auction must match both. If nothing matches, the answer is `200` with an empty list.
- A cancelled auction keeps its state from the time limits, so `?status=ongoing` can include it, with `isCancelled: true`.
- `GET /api/auctions/active` returns only auctions that have started, have not ended and are not cancelled. Each one shows `currentPrice` and `bidCount`.
- `GET /api/auctions/active?sort=` accepts these values (any letter case). An invalid value returns `400`:
  - `endingSoon` (default): earliest `endTime` first.
  - `priceAsc`: lowest price first. An auction without bids uses its `startPrice`.
  - `priceDesc`: highest price first, with the same rule for auctions without bids.
  - `newest`: highest ID first.
- `GET /api/auctions/{id}` returns the auction with `ended`, `currentPrice`, `winnerId` and `bids`.
- `GET /api/users/me/bids` returns each auction the user has bid on once, including ended ones, ordered by ID.
- An auction ID that does not exist returns `404`.

## 9. Edge cases to test

| Case | Expected result |
| --- | --- |
| First bid equal to `startPrice` | Accepted |
| First bid 0.01 below `startPrice` | `400` |
| Bid equal to the highest bid | `400` |
| Bid 0.01 above the highest bid | Accepted |
| Bid of `0`, `-50` or `99.999` | `400` |
| Seller bids on own auction | `400` |
| Bid exactly at `startTime` | Accepted |
| Bid exactly at `endTime` | `400` |
| `endTime` equal to `startTime` at creation | `400` |
| Ended auction with no bids | `currentPrice` and `winnerId` are `null` |
| Ongoing auction with one bid | `currentPrice` is the bid, `winnerId` is `null` |
| Ended auction with one bid | That bidder wins |
| Two registrations with the same email at once | One `201`, one `409` |
| Ended auction with two equal highest bids | The earliest bid wins |
| Bid on a cancelled auction | `400` |
| Admin cancels an ended or already cancelled auction | `409` |
| Cancelled auction in `GET /api/auctions/active` | Not in the list |
| `GET /api/auctions/active?sort=invalid` | `400` |
| `GET /api/auctions?status=invalid` | `400` |
| Valid filter with no matching auctions | `200` with an empty list |
| Two equal bids at the same time | Only one may be accepted (see known limitations) |
