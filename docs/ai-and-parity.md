# AI-stöd och paritet

Paritet betyder att regler, kod, tester och dokumentation säger samma sak. Här visar vi ett exempel där de inte gjorde det, hur vi rättade det och hur vi har kontrollerat det som AI har skrivit.

## 1. Exempel: en granskning som ledde till flera uppdateringar

**Vad som hände.** Den 10 december fick auktionerna nya obligatoriska fält: `description`, `startPrice`, `category` och `startTime`. Kategorin måste dessutom vara `Automatic` eller `Manual`. Postman-samlingarna för att lista, filtrera och visa auktioner följde inte de nya reglerna. De skickade inte med alla fält, och en av dem använde kategorierna `SUV` och `Sedan`. README beskrev också gamla värden, till exempel `sort=price`.

**Hur vi upptäckte det.** Ramez granskade `dev` den 17 december och såg att filerna var inaktuella. CI var grön hela tiden, eftersom den inte körde de tre samlingarna.

**Vad vi uppdaterade:**

| Underlag | Ändring | PR |
| --- | --- | --- |
| Tester | De tre samlingarna skickar alla fält och använder rätt kategorier och sorteringar | [#28](https://github.com/noxsaid/simple-auctions/pull/28) |
| README | Rätt värden för `category`, `status` och `sort` | [#28](https://github.com/noxsaid/simple-auctions/pull/28) |
| CI | Samlingarna körs i varje PR, 35 av 35 kontroller godkända | [#30](https://github.com/noxsaid/simple-auctions/pull/30) |
| Testplan | Avvikelsen och orsaken är dokumenterade | [#30](https://github.com/noxsaid/simple-auctions/pull/30) |

**Vad vi lärde oss.** Koden var rätt, men testerna och dokumentationen hade halkat efter. Ett test som inte körs automatiskt kan bli fel utan att någon märker det. Den viktigaste åtgärden var därför att köra samlingarna i CI, inte bara att rätta dem.

## 2. Hur vi har kontrollerat AI-genererade tester

Ahmad använde Claude för att skriva Postman-samlingen som testar att en admin avbryter en auktion ([#31](https://github.com/noxsaid/simple-auctions/pull/31)). Så här kontrollerades den:

1. **Kan testet bli rött?** Samlingen kördes först mot en tillfällig databas utan admin. Fem kontroller misslyckades, från admin-inloggningen och framåt. Med en admin i databasen blev alla gröna. Testet kontrollerar alltså verkligen admin-regeln.
2. **Testar det rätt sak?** En kontroll av att den avbrutna auktionen försvinner från `/active` lades till. Samlingen kontrollerar också att auktionen finns där innan, annars hade testet kunnat bli grönt av fel anledning.
3. **Egen körning.** Ahmad körde samlingen själv i Postman.
4. **CI.** Den första körningen blev röd, eftersom filen hade fel namn. Efter rättningen blev alla 14 kontroller gröna.
5. **Granskning.** Ramez granskade och godkände PR:en.

## 3. När något blev fel

- **Fel slutsats om testnivå.** Claude sa först att `AuctionCancellationTests` räknades som API-tester. När vi läste koden såg vi att de är enhetstester med mockade repositories, som aldrig skickar ett riktigt HTTP-anrop. Därför skrevs den riktiga API-testsamlingen i avsnitt 2.
- **Ofullständiga regler.** Claudes första förslag till uppdaterade auktionsregler saknade två regler som fanns i koden: att bud på en avbruten auktion nekas före tidskontrollen, och att en admin kan avbryta en auktion som inte har startat. Det upptäcktes när Ahmad bad om en ny jämförelse mot all kod.
- **Trasig tabell.** När texterna lades in i PR #34 hamnade två tabellrader på samma rad i `ci-cd-revision.md`. CI var grön, och PR:en godkändes ändå. Både Claude och Gemini hittade felet när de jämförde filerna på `dev`.

## 4. AI-stöd i dokumentationen

Ahmad använde Claude för att ta fram texten till testplanen, de senaste auktionsreglerna (PR #34) och det här dokumentet. Auktionsreglerna skrevs utifrån koden på `dev`. Ramez lade in dem och lät Gemini jämföra dem med koden för att lista, filtrera och visa auktioner. Gemini hittade inga avvikelser i reglerna, men några gamla kommentarer och en inaktuell rad i testplanen.

## 5. Övriga gruppmedlemmars AI-användning

**Ramez** har använt AI som stöd när det körde fast: för att förklara begrepp, felsöka lokala problem med databas och Postman och putsa formuleringar i egna sammanfattningar. Ramez kontrollerade resultatet genom att läsa koden och ändringarna, köra testerna lokalt mot MySQL och se till att CI var grön.

**Rameel** har använt AI för att förbättra dokumentation och granska färdiga tester, för att hitta missade gränsfall och fel. Rameel kontrollerade resultatet manuellt i Postman och med enhetstesterna och integrationstesterna mot MySQL.

**Talha** har använt AI främst för struktur, förklaringar och granskning av kod och tester. Talha kontrollerade förslagen genom att köra testerna, få tester att misslyckas med flit och granska resultatet.

**Rojvan** har använt AI för att skriva en del av koden, förklara saker och hitta fel. Rojvan kontrollerade resultatet genom att själv testa det i Postman.

## 6. Så håller vi underlagen samstämmiga

- Auktionsreglerna i `AuctionRules.md` är grunden. Om en regel ändras uppdateras dokumentet, koden och testerna.
- Varje ändring går genom en PR som någon annan i gruppen godkänner.
- CI kör enhetstester, integrationstester och alla Postman-samlingar i varje PR.
- Det AI skriver behandlas som ett förslag. Det jämförs med koden och körs innan det slås ihop.

**Kvarvarande risk:** CI kontrollerar inte att README och `AuctionRules.md` stämmer med koden. Det måste en människa göra i granskningen.
