# Simple Auctions

Ett auktions-API för bilar, byggt av Grupp 3 i kursen **Test, integration, leverans**. C#/.NET 10 Minimal API, MySQL och explicita SQL-frågor med MySqlConnector. Strukturen följer [MovieAPI](https://github.com/no92one/MovieAPI) och kursguiderna om REST och sessionsinloggning.

## Kom igång

Driftsatt API: https://simple-auctions-p6ov.onrender.com (första anropet kan ta ungefär en minut)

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
| `Rules/` | Regler för bud, vinnare, filtrering och sortering som kan testas utan databas |
| `Database/script.sql` | Databas och tre tabeller |
| `SimpleAuctions.Tests/` | Enhetstester och integrationstester |
| `postman/` | API-tester som körs med Newman i CI |
| `docs/` | Auktionsregler, testplan, testmanus och CI/CD-dokument |

En budläggning går från endpoint till `BidRepository`, som kontrollerar att auktionen finns och inte är avbruten, anropar `BidRules.Validate` och sparar budet. Alla regler finns i [docs/AuctionRules.md](docs/AuctionRules.md).

## Databas och regler

| Tabell | Kolumner |
| --- | --- |
| users | id, email (unik), password_hash, is_admin (standard 0) |
| auctions | id, name, description, start_price, category, start_time, end_time, seller_id, is_cancelled (standard 0) |
| bids | id, amount, time, buyer_id, auction_id |

- Auktioner har en starttid (`startTime`) och sluttid (`endTime`) och kan därför skapas som ej påbörjade (`not_started`) eller direkt pågående (`ongoing`).
- Budregel att beloppet måste vara större än 0, ha högst två decimaler, vara minst `startPrice` vid första budet och strikt högre än nuvarande högsta bud därefter.
- Inloggning krävs för att skapa auktioner, se egna auktioner och lägga bud.
- Alla tider lagras i UTC. Skicka `startTime` och `endTime` som ISO 8601 med `Z` eller explicit offset.
- Säljare och köpare tas från sessionen. Budets tid sätts av servern.
- Auktionens status härleds dynamiskt från aktuell tid och budhistorik.
- Adminrollen sätts bara direkt i databasen (`UPDATE users SET is_admin = TRUE WHERE email = '...';`). Det finns ingen endpoint för att bli admin, och `POST /api/users` tar inte emot någon adminflagga.
- Nya användare är aldrig admin (`is_admin` har standardvärdet `FALSE`).
- Adminåtgärder, till exempel att avbryta en auktion, kräver `is_admin = TRUE`: ej inloggad → `401`, inloggad men inte admin → `403`.
- Adminstatus läses från databasen vid varje anrop och sparas inte i sessionen. En borttagen adminroll gäller därför direkt.
- Det finns inga reservationspriser, dolda bud, ändrings-/raderingsfunktioner eller alternativa auktionstyper.

`GET /api/auctions/{id}` visar även `ended`, `currentPrice`, `winnerId` och `bids`. Pris är `null` före första budet och vinnare är `null` före avslut eller om bud saknas. Dessa värden lagras inte separat.

## Endpoints

| Metod | URL | Funktion |
| --- | --- | --- |
| POST | /api/users | Registrera användare |
| GET | /api/users/{id} | Visa egen användare (inloggning krävs) |
| GET | /api/users/me/bids | Lista auktioner man har lagt bud på (inloggning krävs) |
| POST | /api/auth/login | Logga in |
| GET | /api/auth/login | Kontrollera inloggning |
| DELETE | /api/auth/login | Logga ut |
| GET | /api/auctions | Lista auktioner (stödjer `?category=` och `?status=`) |
| GET | /api/auctions/active | Lista pågående auktioner (stödjer `?sort=`) |
| GET | /api/auctions/myauction | Lista inloggad säljares egna auktioner inklusive `state` (inloggning krävs) |
| GET | /api/auctions/{id} | Visa auktion, bud och resultat |
| POST | /api/auctions | Skapa auktion (inloggning krävs) |
| POST | /api/auctions/{id}/cancel | Avbryt auktion (admin krävs) |
| GET | /api/auctions/{id}/bids | Visa öppna bud |
| POST | /api/auctions/{id}/bids | Lägg bud (inloggning krävs) |

Exempel på request bodies:

```json
{ "email": "seller@example.test", "password": "DemoPassword123!" }
```

Samma format används för registrering och inloggning.

```json
{
  "name": "Volvo V70",
  "description": "Välskött kombi med full servicehistorik",
  "startPrice": 45000,
  "category": "Automatic",
  "startTime": "2026-01-01T12:00:00Z",
  "endTime": "2030-01-01T12:00:00Z"
}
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

## Auktioner (skapa, filtrera och egna auktioner)

#### Skapa auktion (`POST /api/auctions`)
- **Behörighet:** Alla inloggade användare (`UserId` i sessionen) får skapa auktioner. Ej inloggade får `401 Unauthorized`.
- **Fält och valideringsregler:**
  - `name`: Obligatorisk, 1–200 tecken
  - `description`: Obligatorisk textbeskrivning (får inte vara tom)
  - `startPrice`: Måste vara större än `0`
  - `category`: Måste vara `Automatic` eller `Manual` (normaliseras automatiskt till `Automatic` / `Manual`)
  - `startTime` & `endTime`: Giltiga UTC-tider där `endTime` måste vara i framtiden och efter `startTime`
- **Statuskoder:**
  - `201 Created` - Ny auktion skapades och returneras
  - `400 Bad Request` - Ogiltigt fält (tom beskrivning, negativt startpris, ogiltig kategori osv.)
  - `401 Unauthorized` - Användaren är inte inloggad

#### Lista och filtrera auktioner (`GET /api/auctions`)
- Returnerar alla auktioner som JSON-lista (`200 OK`)
- Stödjer valfri filtrering via parametern `?category=Automatic` eller `?category=Manual`
- Ogiltigt värde på `category` ger `400 Bad Request`

#### Egna auktioner (`GET /api/auctions/myauction`)
- **Behörighet:** Kräver inloggning (`401 Unauthorized` om utloggad). Returnerar endast auktioner som tillhör den inloggade säljaren (`sellerId`).
- **Auktionsstatus (`state`):** Varje auktion returneras med sitt aktuella tillstånd baserat på `startTime`, `endTime` och antal bud:
  - `not_started` - Ej påbörjad (`now < startTime`)
  - `ongoing` - Pågående (`startTime <= now < endTime`)
  - `ended_with_bids` - Avslutad med minst ett bud (`now >= endTime` och `bids.Count > 0`)
  - `ended_without_bids` - Avslutad utan bud (`now >= endTime` och `bids.Count == 0`)

#### Köra tester (Auktioner)
- **Enhetstester + Integrationstester (Auktioner):**
```bash
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~AuctionEndpointsTests|FullyQualifiedName~AuctionRepositoryTest"
```
- **Postman / Newman:** Importera `postman/auctions.postman_collection.json` och kör i Postman, eller kör via CLI mot ett startat API och databas:
```bash
npx newman run postman/auctions.postman_collection.json
```

## Budgivning (`/api/auctions/{id}/bids`)

För att hämta alla bud som har lagts på en auktion används `GET /api/auctions/{id}/bids`. Endpointen kontrollerar först om auktionen finns i databasen och returnerar `404 Not Found` om den saknas. Om auktionen finns svarar API med `200 OK` och en lista över alla bud sorterade med det högsta budet först eller en tom lista om inga bud har lagts än.

Nya bud läggs via `POST /api/auctions/{id}/bids` genom att skicka beloppet i JSON-format till exempel `{ "amount": 11000 }`. Köparen måste vara inloggad via sessionen för att kunna buda annars returneras `401 Unauthorized`. Precis som vid hämtning returneras `404 Not Found` om auktionen inte existerar.

Innan ett bud sparas kontrolleras alla vilkor i `BidRules.Validate`. Auktionen måste ha startat och får inte ha avslutats och en säljare får inte lägga bud på sin egen auktion. Själva bud måste vara större än noll och ha högst två decimaler. Det första budet på en auktion måste vara minst lika högt som startpriset medan alla efter följande bud måste vara högre än det nuvarande högsta budet. Om någon av dessa regler bryts returneras `400 Bad Request` med ett förklarande felmeddelande. När alla regler är uppfyllda sparas budet i databasen och API:et svarar med `201 Created` samt det skapade budobjektet.

Logiken för budgivningen testas både med enhetstester (Xunit) och integrationstester. Enhetstesterna verifierar budreglerna och endpoint svaren utan databas och körs med `dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~BidRules|FullyQualifiedName~BidEndpoint"`. Integrationstesterna i `BidRepositoryTests` testar hela flödet mot MySQL-testdatabasen och körs med `dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~BidRepositoryTests"`. Det finns också Postman-collectionen `postman/bids.postman_collection.json` som kan importeras i Postman eller köras när API:et och databasen är igång.

## Aktiva auktioner, auktionsresultat och filtrering (Kort 13, 14 och 15)

#### Auktionsresultat och detaljer (`GET /api/auctions/{id}`)
- Publik endpoint (ingen inloggning krävs).
- Returnerar auktionens uppgifter samt beräknad status (`ended`, `status` som `not_started`, `ongoing` eller `ended`), `currentPrice` (högsta bud eller `null`), `winnerId` (vinnande köpare när auktionen är avslutad, annars `null`) och budhistorik (`bids`, sorterad med högsta bud först).
- Returnerar `404 Not Found` om auktionen inte finns.

#### Filtrera auktioner (`GET /api/auctions`)
- Stödjer valfri filtrering via `?category=Automatic` eller `?category=Manual` (skiftlägesokänsligt) och/eller `?status=not_started`, `ongoing` eller `ended`.
- Returnerar `200 OK` med matchande auktioner (eller en tom lista `[]` om inget matchar).
- Ogiltigt värde på `category` eller `status` ger `400 Bad Request`.

#### Lista aktiva auktioner med sortering (`GET /api/auctions/active`)
- Publik endpoint som returnerar pågående auktioner som inte är avbrutna (`startTime <= now < endTime`).
- Stödjer valfri sortering med `?sort=endingSoon` (standard, närmast sluttid först), `?sort=priceAsc` (lägsta aktuella pris eller startpris först), `?sort=priceDesc` (högsta aktuella pris eller startpris först) eller `?sort=newest` (högsta ID först).
- Ogiltigt värde på `sort` ger `400 Bad Request`.

#### Köra tester (Kort 13, 14 och 15)
- **Enhetstester:**
```bash
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~AuctionResultRulesTests|FullyQualifiedName~AuctionFilterRulesTests|FullyQualifiedName~AuctionQueryRulesTests"
```
- **Integrationstester:**
```bash
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~AuctionIntegrationRepositoryTests"
```
- **Postman / Newman:** Importera filerna från `postman/` och kör dem i Postman (eller via Newman mot ett startat API och databas):
  - `postman/card13-list-active-auctions.postman_collection.json` – testar listning av aktiva auktioner, sortering (`endingSoon`, `priceAsc`, `priceDesc`, `newest`) och `400` vid ogiltig sortering.
  - `postman/card14-filter-auctions.postman_collection.json` – testar filtrering på `category` (`Automatic`/`Manual`), `status` (`not_started`, `ongoing`, `ended`), kombinationer och `400` vid ogiltig kategori eller status.
  - `postman/card15-view-auction.postman_collection.json` – testar auktionsdetaljer, budhistorik och `404`.

## Testdatabas och alla tester

Integrationstesterna raderar alla användare, auktioner och bud. Använd därför en egen testdatabas, **aldrig** den vanliga databasen eller molndatabasen.

1. Öppna `Database/script.sql` i din SQL-klient. Byt `simple_auctions` till `simple_auctions_test` på raderna `CREATE DATABASE` och `USE`, och kör skriptet. Spara inte ändringen i filen.
2. Ge databaskontot rättigheter, med ett administratörskonto:

```sql
GRANT SELECT, INSERT, UPDATE, DELETE ON simple_auctions_test.* TO 'auctionuser'@'localhost';
```

3. Sätt anslutningen i PowerShell och kör testerna i samma fönster:

```powershell
$env:TEST_DB_CONNECTION = "Server=localhost;Port=3306;Database=simple_auctions_test;User ID=auctionuser;Password=byt-till-eget-losenord;"
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName~RepositoryTests"
```

Enhetstesterna behöver ingen databas:

```powershell
dotnet test SimpleAuctions.Tests --filter "FullyQualifiedName!~RepositoryTests"
```

`postman/admin-cancel-auction.postman_collection.json` kräver att `ci.admin@example.test` är registrerad och har `is_admin = TRUE` i den lokala databasen.
  
## Avgränsning

Sessionsinloggningen följer kursens pedagogiska exempel med `HttpContext.Session`. Lösenord hashats med ASP.NET Cores `PasswordHasher`, och hash returneras aldrig till klienten. Sessioner finns i processens minne, försvinner vid omstart och delas inte mellan instanser. Produktionsläge kräver HTTPS för cookien. Produktionsautentisering, sessionsrotation, CSRF-skydd och inloggningsbegränsning behöver behandlas före verklig användning. 

Fler kända begränsningar och kvarvarande risker finns i [docs/test-plan.md](docs/test-plan.md).
