# Reviderede kapitler til hovedopgaven

Dette udkast erstatter kapitel 3 til 6 i den tidligere hovedopgave, hvor beskrivelsen af en Python, Flask, Celery og Redis-løsning samt en gennemført Hetzner-deployment ikke længere svarer til det projekt, der kan dokumenteres i dette repository. Teksten beskriver den afgrænsede DarkVessels-rekonstruktion, dens arbejdsproces og dens dokumenterede resultater. Den må ikke bruges til at hævde, at der er sat en produktionsløsning i drift, at systemet har detekteret fartøjer, eller at en kundeordre har kørt hele vejen til Copernicus.

## 3 Udviklingsproces og teknisk afgrænsning

### 3.1 Formål og arbejdsform

Jeg har udviklet DarkVessels som en afgrænset rekonstruktion af et maritimt dataflow. Formålet har været at undersøge, hvordan en bruger kan afgrænse et geografisk område, gennemføre et simuleret datakøb og følge en sikker behandlingsproces til et resultat. Projektet er ikke en kopi af virksomhedens platform, og det er heller ikke et system, der dokumenterer faktisk skibsdetektion. I demonstrationsforløbet anvendes kontrollerede fixture-data. De gør det muligt at teste ejerskab, bestilling, kø, resultater og fejl uden at kalde en ekstern satellittjeneste.

Arbejdet er gennemført iterativt. Hver ændring starter med en konkret adfærd, der kan observeres i en test. Først afgrænses acceptkriteriet og den sikkerhedsmæssige konsekvens. Derefter tilføjes en test, som fejler, fordi adfærden endnu ikke findes. Implementeringen holdes så lille som muligt, hvorefter den kontrolleres med enhedstest, integrationstest eller HTTP-test efter behov. Til sidst opdateres sporbarhed, arkitekturbeskrivelse og evidenslog. Denne arbejdsgang gør det muligt at skelne mellem det, der er implementeret og testet, og det, der fortsat kun er planlagt.

Det seneste eksempel er den afgrænsede retry-politik i live-providergrænsen. Først skrev jeg tests for den ønskede livscyklus: kun en utilgængelig provider, timeout eller rate-limit må sætte et aktivt job tilbage i køen; afvist request, credentials-/konfigurationsfejl og et fejlformet svar skal fortsat afslutte jobbet sikkert. Politikken tillader højst to nye forsøg, efter 30 og derefter 60 sekunder. Den gemmer retry-antal, forfaldstid og en allow-listet fejlkategori, mens workerens claim både i SQL og i domænet afviser at starte forsøget for tidligt. En tredje transient fejl bliver terminal. Dermed er opførselen testbar uden at gøre den til en ukontrolleret retry-løkke. Mekanismen er endnu ikke registreret i den almindelige Web- eller Worker-komposition og er derfor ikke et påstand om, at kundeordrer automatisk kalder Copernicus igen.

En tilsvarende afgrænset politik gælder oprydning af private preview-stagingfiler. Den registrerer ikke en produktionsjobkørsel, men fastlægger og tester en 24-timers maksimal alder og en timebaseret sweep-grænse. Kun et præcist privat navn på formen `.preview-{32-heksadecimale-tegn}.tmp` er kandidat til sletning. Færdigpublicerede opaque PNG-previewfiler, ukendte filer, mapper og reparse-points bevares. Hver gennemløb gemmer kun UTC-tid, cutoff, tællinger og et fast udfald i et separat auditspor — aldrig en filsti, preview-reference eller exceptiontekst. En I/O- eller adgangsfejl bliver derfor et synligt, sikkert `cleanup_failed`-spor uden at ændre et eksisterende resultat. Også denne worker og filstore er bevidst uregistrerede i den almindelige applikationskomposition.

### 3.2 Arkitektur og ansvar

Løsningen er bygget i .NET med en klar opdeling mellem Domain, Infrastructure, Web og Worker. Domain-laget indeholder forretningsreglerne for valg, ordre og undersøgelse. Infrastructure-laget indeholder PostgreSQL/PostGIS-adgang, fixture-data, providergrænser og baggrundsarbejde. Web-laget håndterer den beskyttede brugeroplevelse, mens Worker-laget udfører den afgrænsede baggrundscyklus. Denne opdeling gør det muligt at teste domæneregler uden database, teste persistence mod en rigtig, midlertidig PostGIS-database og teste de beskyttede HTTP-ruter med en testhost.

En ordre er knyttet til en undersøgelse med en tydelig livscyklus. Et job går fra `Queued` til `Acquiring` før ekstern I/O og kan derefter få en terminal tilstand som `Succeeded`, `NoData` eller `Failed`. For live-arbejde bruges en kort PostgreSQL-transaktion med `FOR UPDATE SKIP LOCKED` til at tage ét kølagt job. Den worker, der vinder låsen, gemmer overgangen til `Acquiring`, før den kontakter en provider. Dermed bliver samtidige eller gentagne leveringer ikke til dobbelte provider-kald. Denne mekanisme er testet med kontrollerede providers og en separat PostGIS-container.

Resultatvisningen er kildebevidst. Fixture-resultater kan vise tydeligt mærkede, simulerede markører. Et live-resultat viser derimod kun sikker proveniens, tidspunkt, behandlingstid og en fast tekst om, at previewet ikke er en fartøjsdetektion. Resultatsiden indeholder ikke resultat-id, filsti eller den opaque `preview://`-reference. Den nuværende webkomposition kan derfor heller ikke udlevere en live preview-fil. Denne begrænsning er bevidst: adgang til filsystemet og provider-kredentialer er ikke blevet koblet ind i kundevejen.

En maritim analytiker kan desuden udføre én afgrænset operationel anvendelighedskontrol på en afsluttet ordre fra sin egen organisation. Kontrollen har kun udfaldene `Usable` og `Requires follow-up`. Systemet gemmer den autentificerede analytiker, et UTC-tidspunkt og udfaldet som en separat post; den oprindelige preview, proveniens og livscyklus ændres ikke. Ordreejeren kan se, at der foreligger en operationel status, men ikke analytikerens identitet. Dermed kan projektet kontrollere, om leveringsforløbet er brugbart i organisationen, uden at påstå, at en analytiker har valideret en skibsdetektion eller foretaget videnskabelig analyse.

For at gøre den operationelle proces målbar gemmer den afgrænsede live-worker også den observerede køtid, når både den oprindelige `Queued`-hændelse og den efterfølgende `Acquiring`-claim findes i den vedvarende livscyklus. Providerens varighed registreres kun, når den faktisk måles. Hvis den kontrollerede retry-politik efterfølgende når et terminalt udfald, gemmes det vedvarende retry-antal som en del af den samme performance-evidens; et planlagt retry-forsøg har derimod endnu ikke et terminalt målepunkt. I fixture-forløb og historiske forløb uden nødvendig hændelseshistorik vises målet som utilgængeligt i stedet for at blive beregnet eller sat til nul. Det er vigtigt metodisk: målingen dokumenterer et konkret systemforløb, ikke generel ydeevne eller en benchmark.

### 3.3 Data, sikkerhed og begrænsninger

Det primære demonstrationsflow er offline og fixture-baseret. Brugeren kan oprette en konto til demonstrationen, afgrænse et område på kortet, vælge en gyldig periode, bekræfte et simuleret køb og efterfølgende se en beskyttet ordre og et resultat. En køber kan kun se egne data, mens en maritim analytiker kun kan se data fra sin egen organisation. Ukendte og uautoriserede ressourcer returnerer samme sikre `404`-grænse, så systemet ikke afslører, om en ordre findes.

Der findes samtidig en isoleret Sentinel-1-providergrænse. Den er begrænset til en AOI, en datoafgrænsning og en lille 256 × 256 preview-udgave. Den håndterer kun Sentinel-1-radarprodukter og anvender ikke cloud-cover-filtrering, fordi den type filter ikke er relevant for radar. En tidligere kontrolleret prøve viste, at den eksterne tjeneste kunne returnere ét gyldigt preview, men dette er ikke evidens for et live kundesystem. Der er ikke oprettet en almindelig kundeordre, der kalder Copernicus, og der er ikke gemt et rigtigt satellitresultat som en del af demonstrationens normale data.

Sikkerheden består også i det, systemet endnu ikke gør. Credentials og tokens ligger ikke i repositoryet. Web og Worker registrerer ikke den reelle provider som standard. Systemet downloader ikke native satellitprodukter, og Sentinel-2 er ikke implementeret. Den snævre retry-politik og staging-retention findes kun ved uregistrerede live-grænser. Retentionen fjerner efter 24 timer kun gamle private `.preview-...tmp`-filer; færdigpublicerede opaque previews bevares. Quarantine af fejlbehæftede jobs er fortsat planlagt arbejde. Den aktuelle preview-kompensation, retry-politikken og staging-retentionen må derfor ikke beskrives som en færdig kundevej, filudlevering eller produktionsoprensning.

## 4 Containerisering og deploymentparathed

### 4.1 Lokal containerplatform

Projektet kan startes lokalt som adskilte Web-, Worker- og PostGIS-services med en separat one-shot Migrator. Denne opdeling gør det muligt at genstarte webapplikationen uden at genstarte database og worker. Images bygges i flere trin, så SDK-værktøjer ikke følger med i runtime-images. Web, Worker og Migrator kører som ikke-root med skrivebeskyttet filsystem, begrænsede capabilities og begrænsede midlertidige områder. PostGIS er isoleret fra værtsnetværket i den almindelige runtime-topologi.

Databaseændringer kører ikke automatisk ved opstart. Migrator er en særskilt, eksplicit handling, og der findes en kontrolleret adopter for den tidligere `EnsureCreated`-databaseform. Det forhindrer, at en almindelig Web- eller Worker-start uventet ændrer skemaet. Den eksisterende dokumentation viser også, at en Web-container kan erstattes, mens data i de navngivne volumes bevares.

### 4.2 Hvad der er verificeret

Containeriseringen er verificeret lokalt og i en særskilt CI-kontrol. Den lokale kontrol har bygget images, kørt migrationen to gange, startet de tre langvarige services og målt liveness og readiness. Web blev derefter genstartet alene, mens Worker og PostGIS fortsatte. Det viser en reproducerbar lokal runtime, men det er ikke en produktionsdeployment.

Den tidligere hovedopgaves kapitel om en gennemført Hetzner-opsætning og automatisk CD bør derfor erstattes med dette afsnit. Hetzner, domæne, TLS, firewall, produktionshemmeligheder, registry-digests, database-backup og recovery er ikke udført i dette projekt. De kræver adgang til infrastruktur og en særskilt godkendelse fra ejeren. Det er mere præcist at kalde resultatet deploymentparathed end deployment.

## 5 Kvalitetssikring og automatisering

### 5.1 Kvalitetsporten

Alle ændringer udvikles på korte feature branches og samles gennem pull requests til `develop`. Før en pull request kan merges, køres formatering, Release-build med advarsler som fejl, relevante .NET-testpakker og ved klientændringer også JavaScript-test og coverage. Pull requesten kører desuden hosted CI, containerkontrol og SonarCloud-analyse. Når de relevante checks er grønne, merges feature-branchen til `develop`, og den kortlivede branch slettes. En promotion fra `develop` til `main` er fortsat en særskilt releasebeslutning.

Denne proces er tæt koblet til dokumentationen. Acceptance catalogue beskriver forventet adfærd, traceability forbinder den med krav, og logbogen registrerer, hvad en konkret test faktisk viste. Når en test bruger en ny PostGIS-container, registreres også, at den almindelige demonstration ikke blev påvirket. Det er nødvendigt, fordi flere tests bevidst nulstiller deres egen database.

Et konkret eksempel er den operationelle review-funktion. Først beskrev jeg den som én immutabel status adskilt fra resultatet og skrev domænetests for terminal tilstand, tilladte udfald og afvisning af en gentagen review. Derefter blev persistence- og HTTP-tests brugt til at dokumentere, at en Analyst fra samme organisation kan indsende status med antiforgery-beskyttelse, mens Buyer og Platform Operator afvises. Til sidst blev der tilføjet en database-migration, hvis rollback eksplicit nægter at slette eksisterende reviews. Det viser, at kvaliteten ikke kun er en grøn brugerflade, men også beskyttelse af allerede registreret audit-information.

Et andet eksempel viser værdien af kvalitetsporten efter den første funktionelle implementering. Den nye målepost for køtid, provider-varighed og retry-status var testet og merged, men den statiske analyse pegede på, at dens konstruktion havde tolv valgfrie parametre. I stedet for at ignorere analysen blev fundet behandlet som en lille, isoleret forbedring: en navngivet inputmodel gør det synligt, hvilke målinger der faktisk er til stede, og hvilke der er bevidst utilgængelige. Valideringen forblev i domænemodellen, så negative tider og retry-tal fortsat afvises, og betydningen af `null` kontra `0` ændrede sig ikke. Pull requesten gennemgik igen formattering, Release-build, test, containerkontrol og Sonar-analyse, før den blev merged og branchen slettet. Processen er vigtig som metode: automatiseret analyse erstatter ikke faglig vurdering, men den kan udpege et konkret, testbart forbedringsarbejde uden at udvide produktets scope.

### 5.2 Eksempel på testniveauer

Kvalitetssikringen bruger flere testniveauer. Domain-tests kontrollerer regler uden infrastruktur. Infrastructure-tests kontrollerer providergrænser, persistence og livscyklus. PostGIS-tests kører kun mod en eksplicit, lokal og midlertidig database. Web-tests kontrollerer autorisation, sikre `404`-grænser og det HTML, som den beskyttede bruger ser. Denne opdeling gjorde det muligt at teste preview-kompensationen med både filsystemtest og en kontrolleret databasefejl uden at starte den reelle provider.

På tidspunktet for denne revision var den almindelige lokale regression grøn med 99 Domain-tests, 277 Infrastructure-tests og 137 Web-tests. 61 Infrastructure-tests og 21 Web-tests, herunder de eksplicitte PostGIS-scenarier, var bevidst sprunget over uden en fungerende lokal Docker-daemon. De køres i stedet målrettet mod en separat container og af den hosted CI-kontrol. Testtallene er øjebliksbilleder; den vigtigste evidens er kommandoerne og resultaterne i projektets logbog og CI-historik.

### 5.3 Næste kvalitetstrin

Det næste uafsluttede arbejde er ikke at tilføje mere funktionalitet ukritisk. Før et live kunde-flow kan aktiveres, skal projektet beslutte hvordan fejlbehæftede jobs isoleres, gøre det muligt for en operatør at følge processen uden at se tokens eller rå providerdata, og først derefter tage stilling til en udtrykkeligt godkendt applikationskomposition. Derefter kræves browserbaseret accepttest af det komplette fixture-flow. En rigtig deployment kræver desuden backup og restore, TLS, firewallregler, mindst privilegerede databaseroller og en dokumenteret rollback-procedure.

## 6 Konklusion

Projektet har etableret en testbar demonstrationsplatform for en afgrænset maritim dataarbejdsgang. Den centrale leverance er ikke en påstand om færdig skibsdetektion eller produktion i skyen. Den er en dokumenteret softwareproces, hvor kortvalg, simuleret køb, ejerskab, kø, resultatvisning, databaselivscyklus og kontrollerede fejl er gjort konkrete og verificerbare.

Jeg har især arbejdet med at gøre grænserne tydelige. Fixture-flowet er stabilt og offline. Den mulige live-provider er begrænset, uregistreret i den almindelige applikation og beskyttet af test; dens retry-politik er eksplicit begrænset i fejltyper, antal og tid, og dens staging-retention sletter kun præcist genkendelige, gamle private mellem-filer med et særskilt sikkert auditspor. Resultaterne undgår at fremstille simulerede markører som observationer, og de kan ikke lække opaque filreferencer. Containeriseringen giver en reproducerbar lokal runtime, mens deployment stadig er en planlagt, men ikke udført, aktivitet.

Arbejdet viser, at DevOps i denne sammenhæng handler om mere end automatisering af deployment. Det handler også om at holde ændringer små, gøre fejlscenarier testbare, lade kvalitetstjek styre integrationen og dokumentere begrænsninger lige så præcist som funktioner. Det gør projektets nuværende resultat anvendeligt som teknisk evidens og giver et klart grundlag for det videre arbejde.

## Kilder i repositoryet

- `specs/product/specs.md` og `docs/requirements/plan.md` for funktionel afgrænsning og planlagt arbejde.
- `docs/architecture/minimal-domain-and-lifecycle.md` og `docs/architecture/containerized-runtime.md` for arkitektur og runtime.
- `specs/verification/acceptance-catalogue.md`, `docs/testing/traceability.md` og `docs/testing/postgis-integration.md` for testgrundlag.
- `docs/thesis/evidence-index.md` og `docs/thesis/logbook.md` for verificerede resultater, begrænsninger og miljø.
