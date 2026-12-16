# Card 14 - Filter Auctions by Category and Status

## Endpoint
`GET /api/auctions` (public, no login needed)

Returns auctions with `category`, `ended`, and `status`, and lets you filter them with `category` and/or `status` query params.

- `category`: matches the category name, case-insensitive (defaults to `"General"` if left empty when creating an auction).
- `status`: filters by `"ongoing"` (`endTime > now`) or `"ended"` (`endTime <= now`).
- Both params together: only returns auctions that match both.
- No matches: returns `200 OK` with an empty list `[]`.
- Invalid `status`: returns `400 Bad Request` with a message showing allowed values.

## Exploratory Testing

Tested locally on `http://localhost:5000` against MySQL (`simple_auctions`) to verify that filtering works in different combinations and handles bad input properly.

1. **Category filter:** Created one `"SUV"` and one `"Sedan"` auction, then sent `GET /api/auctions?category=suv`. Got `200 OK` back with only the SUV auction, so case-insensitive matching works.
2. **Status filter:** Tested both `GET /api/auctions?status=ongoing` and `GET /api/auctions?status=ended`. Both returned `200 OK` with only the auctions matching each status.
3. **Combined filter & no matches:** Sent `GET /api/auctions?category=SUV&status=ongoing` and only got ongoing SUVs back. Also tried `GET /api/auctions?category=NoSuchCategory123` which returned `200 OK` with `[]`.
4. **Invalid status:** Sent `GET /api/auctions?status=invalid` and got `400 Bad Request` with `{"message":"Invalid status parameter. Allowed values: ongoing, ended"}`.