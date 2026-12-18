# Arbetsfördelning och individuella bidrag

Vi delade upp arbetet efter användarberättelser på en Trello-tavla. Den som tog en berättelse ansvarade för kod, tester och dokumentation. Varje ändring gick genom en pull request som någon annan i gruppen godkände. Auktionsreglerna bestämde vi tillsammans. Vi utgick från ett startprojekt med en enkel version av API:et, så listan nedan visar vad var och en har lagt till eller ändrat.

## Översikt

| Person | GitHub | Huvudansvar |
| --- | --- | --- |
| Ahmad Al Sibai | `noxsaid` | Registrering, inloggning, admin-egenskap, CI/CD och testplan |
| Rameel Siddiqui | `rameelsgit` | Skapa auktion, egna auktioner och budregler för starttid och startpris |
| Talha Malik | `talhamalik8934` | Budgivning och dokumentet med auktionsregler |
| Ramez Khurshid | `RamzoCodes` | Visa, lista, sortera och filtrera auktioner samt vinnare |
| Rojvan Qasim | `roshh00` | Auktioner man har lagt bud på och avbryta auktion som admin |

## Individuella bidrag

### Ahmad Al Sibai

- Registrering och inloggning: e-postregler som skrevs med TDD, enhetstester, integrationstester och Postman-samling.
- Admin-egenskapen `is_admin` med integrationstester, och API-testet för att avbryta en auktion.
- Pipelinen i GitHub Actions: tester, säkerhetskontroller och driftsättning till Render med röktest.
- Testplan, CI/CD-dokument och manuella testmanus för användare, inloggning och admin.
- Granskade bland annat PR #18 och #26.

### Rameel Siddiqui

- Skapa auktion (`POST /api/auctions`): nya fält i databasen för beskrivning, startpris, kategori och starttid, med validering.
- Egna auktioner (`GET /api/auctions/myauction`) med status som räknas ut från tiden och buden, och filtrering på kategori i databasen.
- Satte upp testprojektet med de första enhets- och integrationstesterna.
- Budregler för starttid och startpris.
- Enhetstester, integrationstester, Postman-samling och manuellt testmanus för auktioner samt den delen av README.
- Granskade bland annat PR #10, #15, #16, #17 och #24.

### Talha Malik

- Budgivning (`GET` och `POST /api/auctions/{id}/bids`): de första reglerna i `BidRules` och ordningen de kontrolleras i, databaslogiken i `BidRepository` och omarbetade endpoints.
- Enhetstester för reglerna, endpointtester med NSubstitute och integrationstester mot MySQL.
- Talha beskriver själv att testerna för budreglerna i `BidRules.Validate` skrevs före koden (TDD).
- Postman-samling och manuellt testmanus för bud samt den delen av README.
- Sammanställde auktionsreglerna i `AuctionRules.md`.
- Granskade bland annat PR #11, #12, #13, #14, #22 och #27.

### Ramez Khurshid

- Visa en auktion med budhistorik, pris och vinnare (`AuctionResultRules`).
- Lista aktiva auktioner med sortering och filtrera på kategori och status. Enhetstesterna för sorteringen skrevs innan koden.
- Integrationstester för vinnare och pris, Postman-samlingar och manuella tester för kort 13–15.
- Upptäckte och rättade inaktuella samlingar och README (PR #28).
- Granskade bland annat PR #5, #6, #23, #25 och #29–#32.

### Rojvan Qasim

- Auktioner man har lagt bud på (`GET /api/users/me/bids`), även avslutade: databasfråga, endpoint och dokumentation, med integrationstest och manuella tester.
- Avbryta auktion som admin: endpoint, databaskolumn och regler för bud, vinnare och aktiva listan.
- Enhetstester för att avbryta och integrationstest för bud på en avbruten auktion.
- Uppdaterade auktionsreglerna och README för avbrutna auktioner.
- Hjälpte Ahmad med CI/CD-pipelinen.
- Granskade PR #21 och #28.

## Gemensamt arbete

- Auktionsregler, Git-regler och planering i Trello.
- Den sista uppdateringen av auktionsreglerna (PR #34): Ahmad tog fram texten med AI-stöd, och Ramez lade in den i repot.
- Presentation av API, tester och pipeline.

Antalet commits visar inte hur mycket var och en har gjort, eftersom vi gjorde olika stora commits.
