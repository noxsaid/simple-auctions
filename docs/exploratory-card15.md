# Card 15 - View One Auction

## Endpoint
`GET /api/auctions/{id}` (public, no login required)

Returns a single auction together with its bid history, calculated status (`ongoing` or `ended`), `currentPrice`, and `winnerId`.


- **Ongoing auction:** `ended` is `false`, `status` is `"ongoing"`, `currentPrice` shows the highest bid (or `null` if there are no bids yet), and `winnerId` is `null`.

- **Ended auction with bids:** `ended` is `true`, `status` is `"ended"`, `currentPrice` shows the highest bid, and `winnerId` is the buyer ID of the highest bid (if two bids have the same amount, the earliest timestamp wins).

- **Ended auction without bids:** `ended` is `true`, `status` is `"ended"`, and both `currentPrice` and `winnerId` are `null`.

- **Unknown ID:** Returns `404 Not Found`.

## Exploratory Testing

**Setup:** Local API (`http://localhost:5000`) running against MySQL (`simple_auctions`).
**Goal:** Check how `GET /api/auctions/{id}` behaves with active auctions, ended auctions, empty bid lists, and invalid IDs.

**What I tested:**

1. **Without logging in:** Sent `GET /api/auctions/5` with no auth cookie. Returned `200 OK` with the auction details and bid list.

2. **New ongoing auction (no bids):** Created an auction with a future `endTime` and fetched it right away. Got `200 OK`, `ended: false`, `status: "ongoing"`, `currentPrice: null`, `winnerId: null`, and `bids: []`.

3. **Ongoing auction after a bid:** Logged in as a buyer, placed a bid of `65000`, and called `GET /api/auctions/5` again. `currentPrice` updated to `65000`, `winnerId` stayed `null`, and the bid showed up in `bids`.

4. **Ended auction with no bids:** Checked an expired auction (`id: 1`). Returned `200 OK` with `ended: true`, `status: "ended"`, `currentPrice: null`, and `winnerId: null`.

5. **Missing ID:** Called `GET /api/auctions/999999` -> returned `404 Not Found`.

6. **Zero and negative IDs:** Called `GET /api/auctions/0` and `GET /api/auctions/-1` -> both returned `404 Not Found`.