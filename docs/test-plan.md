# Testplan

Den här planen beskriver vad vi testar i Simple Auctions, varför vi testar det och vad vi har hittat. Reglerna vi testar mot finns i `docs/AuctionRules.md`. Pipelinen beskrivs i `docs/ci-cd-revision.md`.

Senast uppdaterad: 2026-12-17

## 1. Vad vi verifierar och vilka risker vi prioriterar

| Prioritet | Risk | Varför den är viktig | Hur vi testar den |
| --- | --- | --- | --- |
| 1 | Fel person vinner, eller någon vinner en avbruten auktion | Resultatet är hela poängen med en auktion | Enhetstester för vinnarreglerna, integrationstester med riktiga bud i MySQL |
| 2 | Ett ogiltigt bud godkänns: för lågt, för sent eller från säljaren | Priset och vinnaren blir orättvisa | Enhetstester för budreglerna, integrationstester som kontrollerar att inget sparas, API-tester |
| 3 | Någon gör något som den inte får göra, till exempel avbryter en auktion utan att vara admin | En enda användare kan förstöra en auktion för alla | Enhetstester och manuella tester av 401 och 403, API-tester för inloggning och utloggning |
| 4 | Lösenord eller anslutningsuppgifter läcker | Konton och data kan bli stulna | Lösenord sparas som hashar, hemligheter ligger utanför koden och Gitleaks körs i CI |
| 5 | Den driftsatta versionen fungerar inte efter en deploy | Ingen kan använda tjänsten | Röktestet kontrollerar `/health` och `/api/auctions` efter varje deploy |
| 6 | Listor, sortering eller filter visar fel auktioner | Förvirrande, men ingen data förstörs | Enhetstester och manuella tester |

Risk 1–3 kommer först eftersom de påverkar vem som vinner och vem som får göra vad.

## 2. Vilka tester vi använder och varför

| Typ | Vad vi använder den till | Varför | När den körs |
| --- | --- | --- | --- |
| Utforskande, manuella tester (Postman) | Prova nya endpoints och konstig indata | Hittar sådant som vi inte har tänkt på | Medan vi utvecklar |
| Enhetstester (xUnit, NSubstitute) | Regler, statuskoder och tidsgränser | Snabba och behöver ingen databas | Varje PR och varje push till `dev` |
| Integrationstester (xUnit och MySQL) | SQL, sparad data, unik e-post och vinnare utifrån sparade bud | Ett fejkat repository kan inte hitta SQL-fel | Varje PR och varje push till `dev` |
| API-tester (Postman och Newman) | Hela flöden med inloggning, cookies och statuskoder | Testar API:et på samma sätt som en klient använder det | Varje PR och varje push till `dev` |
| Säkerhetskontroller (Gitleaks, NuGet-audit, CodeQL) | Läckta hemligheter, sårbara paket och osäker kod | Svårt att upptäcka i en granskning | Varje PR och varje push till `dev` |
| Röktest | `/health` och `/api/auctions` på det driftsatta API:et | Visar att appen och databasen svarar | Efter varje deploy |

De flesta av våra tester är enhetstester, eftersom de är snabba och visar exakt vilken regel som är trasig. Integrationstesterna och API-testerna är färre, eftersom de är långsammare.

## 3. Testdata och testmiljö

| Miljö | Databas | Används till |
| --- | --- | --- |
| Lokalt | `simple_auctions` för appen, `simple_auctions_test` för testerna | Utveckling och manuella tester |
| GitHub Actions | En ny MySQL 8.4-container i varje körning, med tabeller från `Database/script.sql` | Integrationstester och API-tester |
| Render | Molndatabas | Röktest och några manuella kontroller |

- Integrationstesterna läser anslutningen från `TEST_DB_CONNECTION`. Inget lösenord ligger i koden.
- Några integrationstester raderar först alla användare, auktioner och bud. **De får aldrig köras mot molndatabasen.**
- Testerna skapar sina egna användare, auktioner och bud. All testdata är påhittad.
- Tester som använder databasen körs ett i taget, så att de inte stör varandra.
- Postman-samlingarna börjar och slutar utloggade, så att en samling inte påverkar nästa.

## 4. Resultat

Från [körning 50145666348](https://github.com/noxsaid/simple-auctions/actions/runs/50145666348) på `dev`, 2026-12-17:

| Test | Resultat |
| --- | --- |
| Enhetstester | 78 av 78 godkända |
| Integrationstester | 22 av 22 godkända |
| API-tester | 72 av 72 kontroller godkända (25 + 23 + 24) |
| Säkerhetsskanning och CodeQL | Godkända |
| Röktest efter deploy | `/health` 200, `/api/auctions` 200 |

### Avvikelser som vi har hittat

| Vad som hände | Var felet låg | Status |
| --- | --- | --- |
| `abc@abc` och väldigt långa namn före `@` godkändes som e-post | Koden: regeln var för snäll | Åtgärdat, med enhetstester och API-tester |
| Inloggning gav 500 när det sparade lösenordet inte var en giltig hash | Koden och gammal testdata | Åtgärdat, ger 401, med enhetstest |
| En auktion som inte hade börjat visades som `ongoing` | Koden: bara sluttiden kontrollerades | Åtgärdat före merge (PR #21), med enhetstester |
| Registrering gav 400 i stället för 201 i CI | Testdata: en ogiltig e-post låg kvar i Postman-anropet | Åtgärdat |
| Många Postman-tester misslyckades efter att ett nytt anrop lagts till | Testet: samlingen slutade inte utloggad | Åtgärdat, den loggar nu ut i slutet |
| CI stannade innan testerna började (429 från Docker Hub) | Miljön: MySQL-imagen kunde inte laddas ner | Godkänd när vi körde samma commit igen |
| Att avbryta en auktion gav 500 på en dator | Miljön: den lokala tabellen var gammal och saknade kolumner | Inget fel i koden |
| Registrering och inloggning utan body ger 500 | Koden: vi förväntar oss 400 | **Öppen** |
| Lika höga bud som skickas samtidigt kan alla godkännas | Koden: högsta budet läses innan det nya budet sparas, utan lås | **Öppen**, känd begränsning (avsnitt 5) |

### Kan våra tester misslyckas?

Ett test som aldrig kan bli rött är värdelöst. Därför har vi förstört saker med flit:

- **Integrationstest:** vi ändrade `Create_ThenGetByEmail_ReturnsSameUser` så att det sökte efter en annan e-post. Testet blev rött, och sedan ändrade vi tillbaka.
- **Röktest:** vi tog bort kolumnen `is_cancelled` från en tillfällig databas. `/health` gav fortfarande 200, men `/api/auctions` gav 500. Kontrollen misslyckades alltså som den skulle.

## 5. Kända begränsningar och kvarvarande risker

1. **Samtidiga bud.** Vi skickade 20 lika höga bud samtidigt, fem gånger, mot en tillfällig databas. I fyra av omgångarna godkändes alla 20. Vid lika bud vinner fortfarande det tidigaste, men budhistoriken innehåller bud som borde ha nekats. *Förslag:* lås auktionens rad i en transaktion (`SELECT ... FOR UPDATE`) medan budet kontrolleras och sparas.
2. **Anrop utan body ger 500.** Det borde vara 400. Ingen data ändras.
3. **Ingen gräns för inloggningsförsök.** 20 felaktiga lösenord i rad gav alla 401, och inget hindrade fler försök. *Förslag:* begränsa antalet försök (rate limiting).
4. **Registreringen avslöjar om en e-post finns.** Den ger 409 när e-postadressen redan är registrerad.
5. **Några funktioner saknar API-test i CI.** Att avbryta, sortera, filtrera på status och visa en auktion testas på andra sätt, till exempel med enhetstester och för hand. Det finns ingen Postman-samling för att avbryta. Samlingarna för de andra tre ligger inte i pipelinen och är inaktuella: de skapar auktioner utan de fält som API:et nu kräver. Eftersom CI inte kör dem upptäcktes det först vid en granskning.
6. **Röktestet körs efter driftsättningen.** Det upptäcker fel, men den förra versionen kommer inte tillbaka automatiskt.
7. **Databasändringar görs för hand.** Om `script.sql` ändras måste någon uppdatera molndatabasen före merge.
8. **Lint varnar bara.** Den stoppar inte en PR.
