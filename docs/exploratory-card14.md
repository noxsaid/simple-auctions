# Card 14 - Filter Auctions by Category and Status

## Endpoint
`GET /api/auctions` (public, no login needed)

Returns auctions with `description`, `startPrice`, `startTime`, `category`, `ended`, and `status`, and lets you filter them with `category` and/or `status` query params.

- `category`: matches the category name, case-insensitive (only `"Automatic"` or `"Manual"` are allowed).
- `status`: filters by `"not_started"` (`now < startTime`), `"ongoing"` (`startTime <= now < endTime`) or `"ended"` (`endTime <= now`).
- Both params together: only returns auctions that match both.
- No matches: returns `200 OK` with an empty list `[]`.
- Invalid `category` or `status`: returns `400 Bad Request` with a message showing allowed values.

## Exploratory Testing

Tested locally on `http://localhost:5000` against MySQL (`simple_auctions`) to verify that filtering works in different combinations and handles bad input properly.

1. **Category filter:** Created one `"Automatic"` and one `"Manual"` auction, then sent `GET /api/auctions?category=automatic`. Got `200 OK` back with only the Automatic auction, so case-insensitive matching works.
2. **Status filter:** Tested `GET /api/auctions?status=not_started`, `GET /api/auctions?status=ongoing` and `GET /api/auctions?status=ended`. All returned `200 OK` with only the auctions matching each status.
3. **Combined filter & no matches:** Sent `GET /api/auctions?category=Automatic&status=ongoing` and only got ongoing Automatic auctions back. Also tried a valid combination with no matches, which returned `200 OK` with `[]`.
4. **Invalid category & status:** Sent `GET /api/auctions?category=Electric` and got `400 Bad Request` with `{"message":"Category needs to be Automatic or Manual"}`. Sent `GET /api/auctions?status=invalid` and got `400 Bad Request` with `{"message":"Invalid status parameter. Allowed values: not_started, ongoing, ended"}`.
