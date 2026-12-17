# Manuella testmanus: registrering, inloggning, åtkomst och admin

Här finns mina manuella, utforskande tester av användardelen av API:et. Innan jag körde varje steg skrev jag ner vad jag trodde skulle hända, oftast genom att läsa `Results.X()` i endpointen. Kolumnen **Förväntat** visar vad API:et borde svara enligt reglerna. Resultaten användes sedan för att skriva enhetstester och Postman-tester.

**Testare:** Ahmad Al Sibai
**Verktyg:** Postman mot det lokala API:et (`http://localhost:5000`), DataGrip för att se databasen
**Testdata:** påhittade användare. Lösenordet `DemoPassword123!` används bara i tester. Inga riktiga konton eller lösenord.

**Resultat:** ✅ = som förväntat, ❌ = avvikelse

## 1. Registrering (`POST /api/users`)

**Datum:** 2–4 december
**Förutsättningar:** API:et och MySQL körs lokalt. E-postadresserna är inte registrerade sedan tidigare.
**Body:** rå JSON, `{ "email": "...", "password": "..." }`

| # | Steg | Förväntat | Faktiskt | Resultat |
| --- | --- | --- | --- | --- |
| 1 | Ny giltig e-post och lösenord | 201 | 201 | ✅ |
| 2 | Samma e-post igen | 409 | 409 | ✅ |
| 3 | Tom e-post och tomt lösenord | 400 | 400 med meddelande | ✅ |
| 4 | Lösenord med 1 tecken | 201 | 201 | ✅ |
| 5 | Lösenord med 128 tecken | 201 | 201 | ✅ |
| 6 | Lösenord med 129 tecken | 400 | 400 | ✅ |
| 7 | E-post med exakt 254 tecken | 201 | 201 | ✅ |
| 8 | E-post med 255 tecken | 400 | 400 | ✅ |
| 9 | `abc` (inget @) | 400 | 400 | ✅ |
| 10 | Giltig e-post, tomt lösenord | 400 | 400 | ✅ |
| 11 | Ingen `password` i body | 400 | 400 | ✅ |
| 12 | `abc@abc` (ingen punkt i domänen) | 400 | **201** | ❌ Avvikelse B |
| 13 | 244 tecken före @ | 400 | **201** | ❌ Avvikelse B |
| 14 | Ingen body alls | 400 | **500** | ❌ Avvikelse A |

**Vad jag lärde mig:** långa teststrängar som jag skrev för hand hade fel längd flera gånger. Jag skapar dem nu med kod och kontrollerar längden innan jag skickar dem.

### Omtest efter ändringen av e-postregeln (7 december)

Gruppen bestämde en striktare regel: högst 64 tecken före @, och minst 2 tecken efter den sista punkten i domänen. Först skrev jag enhetstester som blev röda, sedan ändrade jag koden (TDD). Därefter körde jag samma fall i Postman igen:

| # | Steg | Förväntat | Faktiskt | Resultat |
| --- | --- | --- | --- | --- |
| 15 | 65 tecken före @ | 400 | 400 | ✅ |
| 16 | `abc5@email.c` (1 tecken efter punkten) | 400 | 400 | ✅ |
| 17 | `abc12@abc` (ingen punkt) | 400 | 400 | ✅ |
| 18 | 244 tecken före @ | 400 | 400 | ✅ |
| 19 | `abc6@email.se` | 201 | 201 | ✅ |
| 20 | `abc7@mail.example.se` (två punkter) | 201 | 201 | ✅ |

Enhetstesterna och det riktiga API:et ger samma svar.

## 2. Inloggning och utloggning (`/api/auth/login`)

**Datum:** 10 december
**Förutsättningar:** API:et körs. En påhittad testanvändare är registrerad. Testet börjar utloggat.
**Endpoints:** `POST` loggar in, `GET` visar vem som är inloggad, `DELETE` loggar ut.

| # | Steg | Förväntat | Faktiskt | Resultat |
| --- | --- | --- | --- | --- |
| 1 | `GET` före inloggning | 401 | 401 | ✅ |
| 2 | `POST` rätt e-post och lösenord | 200, bara id och e-post | 200, bara id och e-post, ingen lösenordshash | ✅ |
| 3 | `GET` efter inloggning | 200, `authenticated: true` | 200, `authenticated: true` | ✅ |
| 4 | `DELETE` logga ut | 204 | 204 | ✅ |
| 5 | `GET` efter utloggning | 401 | 401 | ✅ |
| 6 | `POST` fel lösenord | 401 | 401 | ✅ |
| 7 | `POST` e-post som inte finns | 401 | 401 | ✅ |
| 8 | `POST` e-post med VERSALER | 200 | 200, e-posten returneras med små bokstäver | ✅ |
| 9 | `POST` utan lösenord | 400 | 400 | ✅ |
| 10 | `POST` tom e-post och tomt lösenord | 400 | 400 | ✅ |
| 11 | `POST` utan body | 400 | **500** | ❌ Avvikelse A |
| 12 | `DELETE` när man redan är utloggad | 204 | 204 | ✅ |
| 13 | `POST` för en användare vars lösenord i databasen inte är en hash | 401 | **500** | ❌ Avvikelse E |

**Steg 6 och 7 ger samma svar med flit.** Annars kan någon ta reda på vilka e-postadresser som är registrerade. Registreringen avslöjar dock samma sak med 409, så den risken finns kvar (se testplanen).

**Steg 12:** att logga ut två gånger ger samma resultat och läcker ingenting.

## 3. Åtkomst till användare (`GET /api/users/{id}`)

**Datum:** 9 december
**Förutsättningar:** en ny testanvändare skapas i Postman. Dess id sparas och används i stegen.

| # | Steg | Förväntat | Faktiskt | Resultat |
| --- | --- | --- | --- | --- |
| 1 | Logga ut för att börja rent | 204 | 204 | ✅ |
| 2 | Hämta användaren utan att vara inloggad | 401 | 401 | ✅ |
| 3 | Logga in | 200 | 200 | ✅ |
| 4 | Hämta sitt eget id | 200 | 200 | ✅ |
| 5 | Hämta någon annans id | 403 | 403 | ✅ |
| 6 | Logga ut | 204 | 204 | ✅ |
| 7 | Hämta sitt eget id efter utloggning | 401 | 401 | ✅ |

**401** betyder att API:et inte vet vem du är. **403** betyder att det vet vem du är, men att du inte får göra det.

## 4. Admin-egenskapen (`is_admin`)

**Datum:** 16 december
**Förutsättningar:** den lokala databasen har kolumnen `is_admin` (`BOOLEAN NOT NULL DEFAULT FALSE`). Två påhittade e-postadresser är inte registrerade. SQL körs i DataGrip.

| # | Steg | Förväntat | Faktiskt | Resultat |
| --- | --- | --- | --- | --- |
| 1 | Registrera en ny användare | 201, `is_admin` = 0 | 201, 0 | ✅ |
| 2 | Registrera med `"isAdmin": true` i body | 201, `is_admin` = 0 | 201, 0 | ✅ |
| 3 | `UPDATE users SET is_admin = TRUE` för användare 1 | 1 rad ändrad, användare 2 oförändrad | 1, användare 2 är fortfarande 0 | ✅ |
| 4 | Logga in som admin | 200, bara id och e-post | 200, bara id och e-post | ✅ |
| 5 | Sätt `is_admin` till `NULL` | Fel 1048, värdet oförändrat | `Column 'is_admin' cannot be null`, fortfarande 1 | ✅ |
| 6 | Sätt tillbaka till `FALSE` | 0 | 0 | ✅ |

**Steg 2 är det viktigaste:** ingen kan göra sig själv till admin vid registreringen. `CreateUserDto` har bara `Email` och `Password`, så det extra fältet ignoreras. Admin kan bara sättas direkt i databasen.

Att avbryta en auktion som admin, inte inloggad eller vanlig användare testades av Rojvan, se `SimpleAuctions.Tests/AdminCancelAuctionTestNotes.md`.

## 5. Avvikelser

| Avvikelse | Vad som hände | Var felet låg | Status |
| --- | --- | --- | --- |
| A | Registrering och inloggning utan body ger 500 i stället för 400 | Koden: ASP.NET kan inte läsa en tom body innan vår kod körs | **Öppen**, känd begränsning |
| B | `abc@abc` och 244 tecken före @ godkändes | Koden: regeln var för snäll | Åtgärdad med TDD, se omtestet ovan |
| E | Inloggning kraschade med 500 när lösenordet i databasen inte var en hash | Koden och gammal testdata | Åtgärdad, ger nu 401, med enhetstestet `Login_PlainTextStoredPassword_ReturnsUnauthorized` |

## 6. Från manuellt test till automatiskt test

| Manuellt test | Blev | Körs i CI |
| --- | --- | --- |
| Registrering, e-postregeln | 6 enhetstester i `UserEndpointsTests.cs` och Postman-tester | Ja |
| Dubblett-e-post | Integrationstest mot MySQL och Postman-test | Ja |
| Inloggning och utloggning | 5 enhetstester i `AuthEndpointsTests.cs` och Postman-tester | Ja |
| Åtkomst 401 och 403 | Postman-tester | Ja |
| Admin-egenskapen | Integrationstester i `UserRepositoryTests.cs` | Ja |
| Avvikelse A (ingen body) | Inget automatiskt test, eftersom ett test som förväntar sig 500 skulle låsa in buggen som rätt | Nej |
