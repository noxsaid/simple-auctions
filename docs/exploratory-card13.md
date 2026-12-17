# Card 13 - List Active Auctions

## Endpoint
`GET /api/auctions/active` (public, no login required)

Returns all ongoing auctions (`endTime > now`) with `currentPrice`, `bidCount`, `ended`, and `status`. Takes an optional `sort` query parameter.

- **Default (`endingSoon`):** Sorts by earliest `endTime` first.

- **`priceAsc`:** Sorts from lowest `currentPrice` (or no bids) to highest.

- **`priceDesc`:** Sorts from highest `currentPrice` to lowest.

- **`newest`:** Sorts by highest `id` first.

- **Invalid `sort`:** Returns `400 Bad Request` with a message showing the allowed sort values.

## Exploratory Testing

**Setup:** Local API (`http://localhost:5000`) running against MySQL (`simple_auctions`).
**Goal:** Check that `GET /api/auctions/active` only returns ongoing auctions, calculates price and bid count right, and sorts properly.

**What I tested:**

1. **Without logging in:** Sent `GET /api/auctions/active` with no auth cookie. Got `200 OK` with only the ongoing auction (`id: 5`, `"Volvo XC60 T8"`), `ended: false`, `status: "ongoing"`, `currentPrice: 65000`, and `bidCount: 1`. Ended auctions in the database did not show up.

2. **Sorting with multiple auctions (Postman):** Ran the Postman collection (`card13-list-active-auctions.postman_collection.json`) which creates two active auctions with different end times and places a bid on one of them, then tests default (`endingSoon`), `priceAsc`, `priceDesc`, and `newest`. All 13 tests passed and came back in the right order.

3. **Invalid sort value:** Called `GET /api/auctions/active?sort=invalid` -> returned `400 Bad Request` with the allowed sort values in the error message.