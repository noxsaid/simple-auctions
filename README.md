# Simple Auctions

En liten startpunkt för kursprojektet i **Test, integration, leverans**. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

## Kom igång

Du behöver .NET 10 SDK och MySQL 8.0.16 eller senare (exempelvis MySQL 8.4).

1. Klona repositoryt och gå till projektmappen.
2. Kör `Database/script.sql` i din SQL-klient. Skriptet skapar databas och tabeller utan att radera befintlig data.
3. Skapa ett separat databaskonto. Kör med ett administratörskonto och välj ett eget lösenord:

```sql
CREATE USER 'auctionuser'@'localhost' IDENTIFIED BY 'byt-till-eget-losenord';
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions.* TO 'auctionuser'@'localhost';
```

Anpassa host om MySQL körs i exempelvis Docker.

4. Konfigurera lokal anslutning från projektmappen:

```bash
dotnet user-secrets set "ConnectionStrings:AuctionDatabase" "Server=localhost;Port=3306;Database=simple_auctions;User ID=auctionuser;Password=byt-till-eget-losenord;"
dotnet run
```

API:et kör på `http://localhost:5000` med den medföljande utvecklingsprofilen. Konfiguration kan också ges med miljövariabeln `ConnectionStrings__AuctionDatabase`. Inga riktiga anslutningsuppgifter ska checkas in.

## Struktur

| Del | Ansvar |
| --- | --- |
| `Program.cs` | Konfiguration, DI, session och registrering av endpoints |
| `Models/` | User, Auction och Bid som records |
| `DTOs/` | Data in till API:et och användarsvar utan lösenordshash |
| `Endpoints/` | HTTP, session, grundvalidering och svar |
| `Repositories/` | Parameteriserad SQL och mappning från MySQL |
| `Rules/BidRules.cs` | Budregler som kan testas utan databas |
| `Database/script.sql` | Databas och tre tabeller |

En budläggning går från endpoint till BidRepository, som kontrollerar att auktionen finns, anropar `BidRules.Validate(amount)` och sparar budet. Budreglerna är avsiktligt ofullständiga: studenterna ska undersöka och vidareutveckla dem.

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash, is_admin (standard 0) |
| auctions | id, name, end_time, seller_id |
| bids | id, amount, time, buyer_id, auction_id |

- Auktioner startar direkt och måste ha namn och en framtida sluttid.
- Budregel att beloppet får ha högst två decimaler.
- Inloggning krävs för att skapa auktioner och bud.
- Alla tider lagras i UTC. Skicka `endTime` som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen. Budets tid sätts av servern.
- Auktionens status härleds från tiden.
- Adminrollen sätts bara direkt i databasen (`UPDATE users SET is_admin = TRUE WHERE email = '...';`). Det finns ingen endpoint för att bli admin, och `POST /api/users` tar inte emot någon adminflagga.
- Nya användare är aldrig admin (`is_admin` har standardvärdet `FALSE`).
- Adminåtgärder, till exempel att avbryta en auktion, kräver `is_admin = TRUE`: ej inloggad → `401`, inloggad men inte admin → `403`.
- Adminstatus läses från databasen vid varje anrop och sparas inte i sessionen. En borttagen adminroll gäller därför direkt.
- Det finns inga startpriser, reservationspriser, dolda bud, ändrings-/raderingsfunktioner eller alternativa auktionstyper.

`GET /api/auctions/{id}` visar även `ended`, `currentPrice`, `winnerId` och `bids`. Pris är `null` före första budet och vinnare är `null` före avslut eller om bud saknas. Dessa värden lagras inte separat.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista auktioner |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion |
| POST | /api/auctions/{id}/cancel | Avbryt auktion (admin krävs) |
| GET | /api/auctions/{id}/bids | Visa öppna bud |
| POST | /api/auctions/{id}/bids | Lägg bud |

Exempel på request bodies:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Samma format används för registrering och inloggning.

```json
{ "name": "En gammal synt", "endTime": "2030-01-01T12:00:00Z" }
```

### Auctions I have bid on

`GET /api/users/me/bids` Kräver en aktiv inloggad session. Returnerar de auktioner som den inloggade användaren har lagt minst ett bud på, även avslutade auktioner. Användarens ID hämtas från sessionen, så klienter kan inte begära en annan användares lista.
- 200 OK — returnerar en lista med auktioner (en tom lista om användaren inte har lagt några bud).
- 401 Unauthorized — ingen giltig inloggad session.

### Cancel auction (admin only)

`POST /api/auctions/{id}/cancel` cancels an auction. The user must be logged in and have `is_admin = true`.

Cancellation marks the auction as cancelled; it does not delete the auction or its bids. Cancelled auctions remain in the auction list and show `isCancelled: true`. Their winner is always `null`, including after the scheduled end time. New bids on cancelled auctions are rejected with `400 Bad Request`.

Responses:

- `200 OK` — auction was cancelled.
- `401 Unauthorized` — caller is not logged in.
- `403 Forbidden` — caller is logged in but is not an admin.
- `404 Not Found` — auction ID does not exist.
- `409 Conflict` — auction has ended or was already cancelled.

### Registrering och inloggning

#### Registrering (`POST /api/users`)
* **E-post först** E-postadressen trimmas och görs till gemener (`Trim().ToLowerInvariant()`) innan validering
* **E-postregler:**
    * Max 254 tecken totalt och godkänd av `MailAddress`
    * Max 64 tecken före `@`
    * Minst en punkt i domänen, med text mellan punkter och minst 2 tecken efter sista punkten
* **Lösenordsregel:** 1-128 tecken
* **Statuskoder:**
    * `201 Created` - Ny användare skapades
    * `400 Bad Request` - Ogiltig e-post eller ogiltigt lösenord
    * `409 Conflict` - E-postadressen är redan registrerad (avslöjar att e-postadressen redan finns; *user enumeration* via registrering)

#### Inloggning och session (`/api/auth/login`)
* **`POST /api/auth/login`:**
    * `400 Bad Request`- E-post eller lösenord saknas, eller överskrider maxlängd (e-post > 254 tecken eller lösenord > 128 tecken)
    * `401 Unauthorized`- Felaktiga inloggningsuppgifter
    * `200 OK`- Lyckad inloggning; returnerar användarobjektet, sparar `UserId` i sessionen och sätter sessionscookien
* **Varför samma `401`:** Fel lösenord, okänd e-post och ogiltig lagrad hash ger alla `401` så att man inte läcker om konton finns (*user enumeration*), samtidigt som ogiltig lagrad hash inte kraschar med 500
* **`GET /api/auth/login`:** `200 OK` med `{authenticated: true, user}` om inloggad, annars `401 Unauthorized`
* **`DELETE /api/auth/login`:** `204 No Content`- rensar sessionen och tar bort sessionscookien, även när man redan är utloggad

#### Köra tester
* **Enhetstester (Registrering + Inloggning):**
```bash
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~UserEndpointsTests|FullyQualifiedName~AuthEndpointsTests"
```
* **Postman / Newman:** Importera Postman-collectionen och kör testerna i Postman, eller kör via CLI med Newman mot ett startat API och databas (med testanvändare/`{{registerEmail}}`, utan personliga konton)

## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashats med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Produktionsautentisering, sessionsrotation, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. 

Vidareutveckla startpunkten med testning, dokumentation och små funktionella steg enligt projektuppgiften.
