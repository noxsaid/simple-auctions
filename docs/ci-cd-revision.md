# CI/CD-revidering

Den här filen går igenom vår pipeline (`.github/workflows/ci.yml`) mot lärarens CI/CD-matris: vilka jobb som ska köras var i kedjan feature-branch → dev → main. Vi beskriver hur det såg ut före revideringen, vad vi har ändrat och vad vi medvetet har valt att inte göra än.

## Före revideringen

**Triggers:** PR till `dev` eller `main`, och push till `dev`.

**Jobb:**

| Jobb | Vad det gör |
|---|---|
| Security scan | Gitleaks (hemligheter i hela git-historiken) och NuGet-audit (paket med kända sårbarheter) |
| CodeQL | Statisk kodanalys (SAST), körs parallellt med Security scan |
| Unit tests | `dotnet test` utan databas. `AuctionRepositoryTests` filtrerades bort |
| API tests | MySQL i Docker, tabeller från `Database/script.sql`, API:et startas och Newman kör Postman-samlingen |
| Test overview | Samlar alla rapporter i en sammanfattning på körningens sida |

**Skydd:** ruleset på `dev` med krav på PR, 1 godkännande och gröna `Unit tests` och `API tests`. `main` saknade skydd.

### Jämförelse med matrisen

| Matrisen säger | Hos oss före |
|---|---|
| PR till dev: kompilering, enhetstester, snabba kontroller | ✅ `dotnet test` är både kompileringskontroll och testkörning. GitHub kör PR-jobben mot en provmerge med `dev` |
| Formatering och lint på PR | ❌ saknas |
| Push till dev: integrationstester mot testdatabas | ⚠️ bara via Newman. Repository-testerna mot databasen kördes inte alls i CI |
| Bygg artefakt och driftsätt till testmiljö | ❌ saknas |
| PR dev → main: kontrollera att versionen har godkända integrationstester | ❌ workflowen körs på PR till main, men inga checks krävs där |
| Push till main: driftsätt till produktion + röktest | ❌ ingen trigger på main, ingen driftsättning |

## Vad vi har ändrat

1. **Integrationstester mot riktig MySQL i CI.** Ett nytt steg i jobbet *API tests* kör `UserRepositoryTests` mot MySQL-containern innan API:et startas. Anslutningen kommer från miljövariabeln `TEST_DB_CONNECTION`, som byggs av secreten `CI_MYSQL_ROOT_PASSWORD`. Inget lösenord ligger i koden. Varje test använder en unik e-post (Guid), så testdatan påverkar inte Newman-testerna som körs efteråt i samma databas.
2. **Enhetstestjobbet hoppar över alla repository-tester** (`--filter "FullyQualifiedName!~RepositoryTests"`), eftersom det jobbet inte har någon databas.
3. **Rapport för integrationstesterna** (`report-integration-tests`) laddas upp och syns i *Test overview*.
4. **CodeQL v3 → v4.** v3 är utfasad.
5. **Ruleset på `main`** med krav på PR och gröna `Unit tests` och `API tests`. Det täcker matrisens rad "PR dev → main: kontrollera att versionen har godkända integrationstester", utan att workflowen behöver ändras.
6. **Lint på PR (ännu inte blockerande).** Ett nytt jobb, *Lint (format check)*, kör `dotnet format --verify-no-changes` på API- och testprojektet vid varje PR. Stegen har `continue-on-error: true`: fel syns i loggen men stoppar inte PR:en än. Samtidigt har vi formaterat våra egna filer (AuthEndpoints, UserEndpoints, UserRepository), så 39 av de 43 gamla felen på dev är borta.
7. **Byggartefakt vid push till dev.** Ett nytt jobb, *Build artifact*, körs bara efter merge till dev när API-testerna är gröna. Det kör `dotnet publish -c Release` och sparar resultatet som artefakten `simple-auctions-api` i 30 dagar. Render bygger sin egen version från vår Dockerfile, så artefakten används inte i driftsättningen.
8. **Driftsättning och röktest från CI.** Efter merge till dev startar jobbet *Deploy to Render* när alla checks är gröna. Det väntar tills den nya versionen är live och kontrollerar sedan `/health` och `/api/auctions`. Det andra anropet visar att databasen svarar. Auto-Deploy i Render är avstängt, så att varje merge bara driftsätts en gång.

Våra rulesets på `dev` och `main` kräver fyra gröna checks: `Unit tests`, `API tests`, `Security scan` och `CodeQL`. De två sista lades till den 18 december, eftersom GitHub kan räkna överhoppade tester som godkända när *Security scan* är röd.

**Bevis:** körning [49283206171](https://github.com/noxsaid/simple-auctions/actions/runs/49283206171) (PR #7): Unit tests 12/12, integrationstest 1/1 mot MySQL, Newman 25 assertions med 0 fel.

### Efter revideringen

| Jobb | PR till dev | Push till dev | PR dev → main | Push till main |
|---|---|---|---|---|
| Hemlighetsskanning, NuGet-audit, CodeQL | ✓ | ✓ | ✓ (krävs) | — |
| Kompilering och enhetstester | ✓ | ✓ | ✓ (krävs) | — |
| Integrationstester mot testdatabas | ✓ | ✓ | ✓ (krävs) | — |
| API-tester med Newman | ✓ | ✓ | ✓ (krävs) | — |
| Formatering och lint | ✓ (varnar, blockerar inte) | — | ✓ (varnar) | — |
| Bygg artefakt | — | ✓ | — | — |
| Driftsätt och röktest | — | ✓ | — | — |

## Vad vi medvetet inte gör än (och varför)

- **Integrationstester redan på PR till dev.** Matrisen säger "vid behov". Vi kör dem på varje PR eftersom de tar under en sekund och MySQL-containern ändå startas för API-testerna. Felen hittas då före merge i stället för efter.
- **Lint som blockerande check.** Lint-jobbet varnar men stoppar inte PR:er. Vi kontrollerade de öppna branscherna lokalt: `feature/bidding` har 43 formateringsfel, `post-auctions` 16 och `Ramez` 11, och dev har 4 kvar i `AuctionEndpoints.cs`. Om lint blockerade nu skulle alla deras PR:er bli röda på deadlinedagen. Vi formaterade inte `AuctionEndpoints.cs` själva, eftersom `Ramez` och `post-auctions` ändrar den filen och det skulle ge mergekonflikter.
- **Separat testmiljö och driftsättning från `main`.** Vi har bara en miljö på Render, och den driftsätts från `dev`.
- **`AuctionRepositoryTests` i CI: åtgärdat i PR #12.** Alla repository-tester (Auction, Bid, User) läser nu `TEST_DB_CONNECTION` och körs i CI mot MySQL (8 tester). De tömmer tabeller, så de ligger i samma xUnit-collection och körs aldrig parallellt. Steget körs innan API:et startas, så Newman påverkas inte.

## Teknisk skuld från revideringen

| Skuld | Typ | Nästa steg |
|---|---|---|
| Gamla formateringsfel, lint blockerar inte | Kvalitetsskuld (passiv) | Alla kör `dotnet format` innan PR. När branscherna är mergade: ta bort `continue-on-error` så lint blockerar |
| `AuctionRepositoryTests` utanför CI, hårdkodat lösenord | Testskuld (aktiv) | Åtgärdad (PR #12) |
| Inget automatiskt röktest | Designskuld (aktiv) | Åtgärdad (PR #25) |

## Regel för dependency gate

Om NuGet-auditen hittar ett paket med en känd sårbarhet, oavsett allvarlighetsgrad, blir *Security scan* röd. Det gäller även indirekta paket. Då körs varken testerna eller driftsättningen, och versionen levereras inte förrän paketet är uppdaterat eller borttaget.