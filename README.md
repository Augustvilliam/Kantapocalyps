# Kantarellworld

Version **0.1.2 — Local Root Seeking**. Unity 6.3 (6000.3.11f1), C#, 2D side-view prototype.

## Versionshantering

Den verifierade baslinjen är **0.1.2**, inklusive 0.1 och 0.1.1. Version **0.2 —
Growth & Evolution** är kommande utveckling; se [ROADMAP.md](ROADMAP.md).
Ingen 0.2-spellogik ingår i baslinjen. Tidiga, overifierade 0.2A-ändringar har
arkiverats lokalt i `.local-backups/deferred-0.2a-before-git.zip` och tagits ur
den aktiva koden; arkivet är ignorerat av Git och ingår inte i en klon.

`main` innehåller stabila versioner, `develop` används för integration och varje
0.2-fas får en separat `feature/0.2x-...`-gren från `develop`. Skapa bara den
aktuella fasens gren. Använd konventionella commitmeddelanden och verifiera före
commit. Sammanslagning av en fas till `develop`, sammanslagning till `main` och
push kräver användarens godkännande. De permanenta reglerna finns i [AGENTS.md](AGENTS.md).

`origin` pekar på [GitHub-projektet](https://github.com/Augustvilliam/Kantapocalyps).
Ingen push har gjorts som del av Git-konfigurationen. Git LFS behövs inte för
nuvarande små tillgångar. Unity använder **Visible Meta Files** och **Force Text**.
Spårade `.meta`-filer, `Packages/manifest.json`, `Packages/packages-lock.json` och
`ProjectSettings/` ska följa med vid kloning. Öppna med exakt Unity-version ovan;
`Library/` och andra lokala genererade mappar återskapas av Unity.

En ny baslinjekörning 2026-11-28 godkände samtliga **288 automatiska kontroller**
och avslutades med kod 0. Se [verifieringsrapporten](Verification/VERSION-CONTROL-BASELINE.md)
för omfattning och kvarstående manuellt speltest.

## Starta

1. Lägg till den här mappen som projekt i Unity Hub och öppna med **6000.3.11f1**.
2. Öppna `Assets/_Project/Scenes/ForestPrototype.unity`.
3. Tryck **Play**.

**A/D eller vänster/högerpil** panorerar. **Mushjulet** zoomar. **Space** återställer kameran till originalkantarellen och inspektionszoomen. Knappen i kontrollpanelen gör samma sak.

**1 / 2 / 3** väljer Mycel / Ny svamp / Sporer. Zoomningen håller punkten under musen på samma horisontella plats och bevarar markens höjd i vyn. Kameran panorerar med jämförbar hastighet på skärmen vid olika zoomnivåer. Mushjulet över UI-panelen ändrar inte kameran. Dessa tillägg är provisoriska kontroller och kan justeras i fortsatt speltest.

## 0.1.2 — Kantarellernas rötter söker anslutning

Levande frånkopplade kantareller letar nu regelbundet efter närmaste anslutna nod i närheten. Finns en giltig väg genom jorden växer en synlig rot från kantarellens egen nod till nätverket. **Närhet ger fortfarande ingen omedelbar anslutning**: den nya grafkanten måste växa klart innan svampen blir ansluten och hälsotappet upphör.

Detta löser bland annat fallet med en tom ansluten nod precis under en sporfödd kantarell. Både sporfödda och passiva svampar använder samma regel om de är levande och frånkopplade. Inga nya noder skapas; lokal rotsökning kopplar endast ihop befintliga noder och ersätter inte manuell utbyggnad av nätverket.

Inställningarna finns på **Colony → Mycelium Growth Controller → Local root seeking — 0.1.2**:

| Inspector-fält | Standard |
| --- | --- |
| Automatic Root Seeking Enabled | På |
| Root Seeking Range | 2 världs­enheter mellan noderna |
| Root Seeking Speed | 0,7 enheter per sekund längs roten |
| Root Seeking Interval | 1 sekund mellan sökningar |

Flera kantareller kan söka samtidigt, och spelaren kan fortsätta bygga manuellt. En redan påbörjad manuell anslutning till svampen får fortsätta utan dubbla automatiska trådar. En manuell räddning från en annan nod kan hinna före och avbryter då den överflödiga automatiska roten. Rötter avbryts också om svampen dör, målet tappar anslutningen till originalet eller markbanan blir ogiltig. Dött mycel återupplivar inte en död svamp.

Spelarens valda nod, verktyg och inspektion ändras inte av rotsökningen. Återställning rensar sökningar och växande rötter. Kantareller utan en lämplig nod inom räckhåll fortsätter vara frånkopplade och kan fortfarande räddas manuellt.

Verifiera med `-batchmode -projectPath <projektmapp> -executeMethod Kantarellworld.Tests.RootSeekingVerification.RunAll -logFile <loggfil>` utan `-quit`, när projektet inte redan är öppet i Unity. Sviten återkör de tidigare 214 kontrollerna och 74 nya kontroller för rotsökning, totalt **288**. De täcker bland annat närmaste anslutna nod, räckvidd, progressiv rot från rätt ände, fortsatt hälsotapp under tillväxt, avbrott, dubbla anslutningar, manuell räddning, samtidiga rötter, passiva svampar, återställning och oberoende av tidssteg.

Unity-kompilering och Play Mode-kontroller passerar utan kompileringsfel eller körundantag; slutloggen finns i `unity-root-seeking-final.log`. Kamerabilderna `Verification/root-seeking-growing.png` och `Verification/root-seeking-connected.png` visar rotens tillväxt och den färdiga anslutningen och har granskats visuellt. Manuellt speltest av den nya rotsökningen återstår.

## 0.1.1 — Passiv fruktsättning

Färdiga, anslutna mycelnoder utan en egen svamp kan långsamt bilda en liten kantarell utan fler klick. Svampen växer på ytan rakt ovanför sin ursprungliga nod, även när noden ligger djupare i jorden. Den behåller samma nodreferens och befintliga regler för anslutning, hälsa, frånkoppling och återanslutning. Det tunna underjordiska fästet är svampens visuella koppling till noden, inte en ny grafkant. **Fruktsättning skapar inga noder eller nätverksanslutningar.** Den separata lokala rotsökningen i 0.1.2 kan skapa en anslutning mellan befintliga noder.

Varje nod får en egen storlek, tillväxttid och fördröjning före första kontrollen. En liten knopp växer sedan med samma animationskomponent som manuella svampar. Passiv tillväxt ändrar inte spelarens valda källa, inspektion eller verktyg. Svamparna använder de befintliga tre utseendena.

Alla värden finns på **Colony → Mycelium Growth Controller → Passive fruiting — 0.1.1**:

| Inspector-fält | Standard | Betydelse |
| --- | --- | --- |
| Passive Fruiting Enabled | På | Tillåt nya passiva svampar; redan etablerade svampar finns kvar om funktionen stängs av |
| Passive Size Range | 0,4–0,6 | Slutstorlek relativt en manuellt planterad avkomma, alltså normalt 24–36 % av originalet |
| Passive Growth Duration Range | 90–180 s | Varierad tid från knopp till mogen svamp |
| Passive Recheck Interval Range | 5–12 s | Varierad startfördröjning och nytt kontrollintervall om platsen är blockerad |
| Passive Placement Tolerance | 0,15 | Tillåten överlappning som andel av den mindre svampens färdiga bredd; 15 % som standard, högst 25 % |

Placeringen reserverar den **färdigvuxna** bredden direkt, så att små knoppar inte senare växer in i en tät klump. Viss överlappning mellan hattar tillåts, men stenars blockerade yta får aldrig överlappas. Passiv fruktsättning respekterar också den striktare ursprungliga platsreservationen för manuella planteringar och sporer som är på väg. De manuella verktygens avstånds- och placeringsregler har inte ändrats.

En blockerad nod förblir tom och kontrolleras igen efter sitt nästa intervall, med en ny provstorlek inom det inställda intervallet så att ett trängre utrymme senare kan få en mindre svamp. Redan etablerade svampars storlek och tillväxttid ändras inte. En nod med en svamp är upptagen, även om svampen har vissnat och markerats död enligt de befintliga reglerna. Ingen automatisk ersättning av döda svampar har lagts till. **Återställ kolonin** rensar också väntande fruktsättning.

För att prova: väx ett par grenar till lediga platser i jorden och låt sedan kolonin stå. Efter 5–12 sekunder börjar de första knopparna synas, och deras slutstorlek nås efter ytterligare 90–180 sekunder. Täta noder eller noder under stenen kan förbli tomma. Se även [CHANGELOG.md](CHANGELOG.md).

## Spela fas B

1. **Mycel** är valt från början. Klicka i jorden nedanför originalkantarellen. En gul tråd växer successivt mot målet.
2. Vänta tills tråden når fram. Den nya noden blir automatiskt källa för nästa tråd.
3. Klicka på en äldre ansluten nod med **Mycel** valt för att förgrena nätet därifrån. En vit ring visar vald källa. Högerklick väljer originalets rotnod och mycelverktyget.
4. Välj **Ny svamp** och klicka nära mossan, inom räckvidd från vald nod. Först växer en tråd till ytan, sedan växer en mindre kantarell fram. En redan ansluten nod precis under ytan kan också få en svamp.
5. **Återställ kolonin** tar bort nät och avkommor, även pågående tillväxt, så att du kan börja om.

Grön förhandsvisning visar en giltig bana. Röd visar ett ogiltigt mål; kontrollpanelen förklarar varför. En tråd kan växa åt gången. Väx via mellanliggande noder för att nå längre. Stenen blockerar svampar på ytan, men mycel får växa i jorden under stenen och genom de dekorativa trädrötterna.

Mycelhastighet, räckvidd, linjebredd, färg, kurvvariation, nodavstånd, avkommornas storlek och tillväxttid kan ändras på **Colony → Mycelium Growth Controller** i Inspector. Standarderna och kontrollerna är provisoriska.

## Spela fas C

1. Välj **Sporer** och klicka vid markytan. Sporen flyger i en synlig båge innan en ny svamp etableras.
2. Den nya svampen börjar **frånkopplad**. Den är mindre, har en varmare färgton och märks med hälsoprocent. Standardhälsan är 100 och tappet är 2 per sekund, vilket ger ungefär 50 sekunder från landning till död.
3. Välj **Mycel**, välj en ansluten källnod och klicka på den frånkopplade svampens underjordiska nod eller på själva svampen. Använd mellannoder om avståndet är för långt. Hälsan fortsätter minska tills hela tråden är klar.
4. En färdig väg till roten stoppar hälsotappet och svampen kan växa till normal avkommestorlek. Förlorad hälsa återställs inte automatiskt.
5. Klicka på en levande ansluten svamp med **Mycel** valt, växla till **Sporer** och skicka nästa spor därifrån. Om vald nod saknar en levande ansluten svamp används originalet; panelen visar den faktiska sporkällan.

En vissnad svamp blir grå och hopfallen. Den kan inte sprida sporer eller återuppstå genom anslutning. Dess nod finns kvar i grafen och kan användas som en vanlig underjordisk nod när den anslutits, men den döda svampen reserverar fortfarande sin ytposition tills kolonin återställs. Originalet tar ingen frånkopplingsskada.

Sporer kostar inga resurser. En spor kan färdas samtidigt som en myceltråd växer. Landningsytan reserveras under färden för att undvika dubbla placeringar. Närhet till nätverket ger aldrig automatisk anslutning. Stenen, befintliga svampar och redan upptagna ytnoder kan inte användas som nya sporlandningar.

På **Colony → Spore Propagation Controller** kan räckvidd (standard 9), färdhastighet och båghöjd ändras. Hälsa, frånkopplingsskada och mindre storlek finns på **Mycelium Growth Controller**. Alla värden är provisoriska.

Två transparenta PNG-sprites, **Chanterelle_Wavy** och **Chanterelle_Slender**, finns i `Assets/_Project/Art/Mushrooms/`. Avkommorna växlar mellan dem och den ursprungliga formen i en bestämd cykel. Det är visuell variation utan egenskapsskillnader. Originalkantarellens utseende är oförändrat.

## Implementerat — fas A

- En stillastående originalkantarell i en 96 enheter bred testskog.
- Samtidig vy av skogsyta och jordprofil, med mossa, sten och träd med dekorativa rötter.
- Ortografisk kamera med konfigurerbar hastighet, zoomgränser och fokuszoom. Vygränserna tar hänsyn till bildformatet.
- Separat terrängdata för stenens blockerade yta inför kommande tillväxt.
- Enkla geometriska platshållare med komposition baserad på den bifogade konceptbilden.

Kamerans inställningar finns på **Main Camera → Camera Controller 2D**. Terränggränser och stenintervall finns på **Forest → Forest Terrain**. Om stenen flyttas måste dess blockerade intervall uppdateras samtidigt.

## Implementerat — fas B

- Nodgraf med stabila identifierare, världspositioner och anslutningar med tillväxtstatus. Anslutning beräknas genom räckbarhet från roten när topologin ändras.
- Förhandsvisning, räckvidd, jordvalidering, skydd mot dubbla placeringar och spärr för upprepade klick under tillväxt.
- Organiska polylinjer som avslöjas längs banans längd med förgreningsmöjlighet. Den lagrade, validerade banan används även för renderingen.
- Nya anslutna svampar med synlig tillväxt från marken och separata nodreferenser.
- Verktygsval och återställning för att kunna prova fas B.

## Implementerat — fas C

- Riktade sporer med förhandsvisning, synlig färd, ytvalidering och ansluten levande svamp som källa.
- Frånkopplad etablering, mindre storlek, tidsbaserad hälsa, död och inspektionsinformation.
- Explicit återanslutning till befintliga noder. Hälsotapp beräknas fram till anslutningens sluttid, även vid stora tidssteg.
- Två alternativa svampsprites med genomskinlig bakgrund och automatisk variation bland avkommorna.
- Återställning av pågående sporfärd, mycel, avkommor, döda svampar och hälsotillstånd.

## Implementerat — fas D

- Rättat nodval vid utzoomning: förhandsvisning och klick använder samma träffade nod. Klick nära en frånkopplad nod inom markörens träffradie återansluter den i stället för att skapa en ny nod bredvid.
- Zoom mot muspekarens horisontella position, med bibehållen markhöjd och befintliga vygränser. Panoreringshastigheten följer zoomnivån. **Scale Pan With Zoom** och **Zoom Towards Cursor** kan stängas av på kameran i Inspector.
- Mindre huvudpanel, verktygsval med 1–3 och separat valbar **Visa testdata**-panel. En avstängd UI-komponent lämnar inga osynliga klickspärrar.
- Återställning väljer Mycel och originalets rot samt rensar inspektion och gammal måltext.
- Utökad scen-, kamera- och interaktionsverifiering. Bildgranskning av den riktiga Game-vyn, även med testdata öppet.

Användaren har bekräftat fungerande fas A och B, utfört och godkänt UI-testet i fas C samt därefter speltestat och godkänt fas D. Version 0.1 är därmed en fungerande, användartestad baslinje. Manuellt speltest av den nya passiva fruktsättningen i 0.1.1 återstår; automatiska tester ersätter inte den bedömningen.

### Provisoriska standardvärden

Tillväxt- och hälsovärdena som redan provats i fas C behålls. En fullång myceltråd tar ungefär 2,5 sekunder plus banans kurvvariation. En spor kan nå ungefär två mycelsteg bort; 50 sekunders isolerad livslängd lämnar utrymme att välja mellanliggande noder och prova räddning.

| Inställning | Värde |
| --- | --- |
| Mycelräckvidd / hastighet | 4,5 / 1,8 enheter per sekund |
| Svampens tillväxttid / avkommestorlek | 2 sekunder / 60 % av originalet |
| Sporräckvidd / färdhastighet | 9 / 5 enheter per sekund |
| Hälsa / frånkopplingsskada | 100 / 2 per sekund |
| Frånkopplad storlek | 55 % av normal avkommestorlek |
| Kamera: min / fokus / max ortografisk storlek | 3 / 7 / 14 |
| Panoreringshastighet vid fokuszoom | 12 enheter per sekund |

## Fortsatt speltest

Prova passiv fruktsättning längs både täta och glesa grenar, under stenen och nära manuellt planterade svampar. Bedöm om 90–180 sekunders tillväxt känns lagom och om överlappningen skapar en naturlig koloni. Prova även en sporfödd kantarell nära en ansluten nod: roten ska söka sig dit medan hälsan fortsätter minska, och sedan stoppa hälsotappet när den når fram. Utanför den lokala sökradien behöver nätverket fortfarande byggas ut manuellt.

## Verifiering

**Kantarellworld → Verify Phase A** kontrollerar kamerafokus, panoreringsgränser, zoomgränser, ultrabrett bildformat, att originalet står stilla samt stenens ytintervall. Kontrollen öppnar den sparade prototypscenen; spara eget arbete först. Den ändrar kameran tillfälligt utan att spara scenen.

**Kantarellworld → Verify Phase B Domain Rules** kör graf- och terrängkontroller utan att öppna en annan scen. De omfattar ofullständiga och ogiltiga anslutningar, återanslutning, riktning, dubletter, tidssteg, jordgränser och stenens yta.

Fas B har kompilerats och verifierats i Unitys Edit Mode och Play Mode via egna kontrollmetoder under `Assets/_Project/Tests/Editor/`. Play Mode-kontrollerna använder spelets riktiga tillväxtkod med bestämda tidssteg och testar förgrening, progressiv linjerendering, svamptillväxt, ogiltiga mål samt återställning. Detta är en lokal kontrollsvit utan extra testpaket, inte NUnit-tester i Unity Test Runner.

Hela sviten kan köras från kommandoraden med Unitys `-batchmode -projectPath <projektmapp> -executeMethod Kantarellworld.Tests.PhaseBVerification.RunAll -logFile <loggfil>`. Använd inte `-quit`: körningen går in i Play Mode och avslutar själv med kod 0 eller 1. Den kopplar in fas B om det saknas, sparar scenen och producerar kamerabilder i `Verification/mycelium-growing.png` och `Verification/colony-grown.png`. Kör när projektet inte redan är öppet i en annan Editor.

Kamerabilder från Play Mode har granskats visuellt. Användaren har speltestat fas B och bekräftat förväntat beteende. Kamerabilderna från fas B visar världen utan GUI-panelen.

För fas C används `-executeMethod Kantarellworld.Tests.PhaseCVerification.RunAll` med samma övriga flaggor och utan `-quit`. Den kör även kontrollerna från fas B, kopplar in fas C och sparar scenen. Den senaste körningen i originalprojektet godkände **97 kontroller**: 17 för graf/terräng, 6 för hälsa, 26 för fas B i Play Mode och 48 för fas C i Play Mode. Inga kompilerings- eller körfel rapporterades i den slutliga körningen (`unity-phase-c-main.log`). Kontrollsviten testar bland annat upprepade sporklick, landningsreservationer, explicita anslutningar, fortsatt skada under tillväxt, stoppad skada efter anslutning, död, uteslutna döda sporkällor, storleksändring, alla tre utseenden och återställning under samtidig sporfärd och myceltillväxt.

**Kantarellworld → Verify Phase C Health Rules** kör hälsoreglerna separat. **Kantarellworld → Add Phase C To Current Scene** kan koppla in fas C i en befintlig fas B-scen utan att bygga om skogen; spara scenen efteråt. Den levererade `ForestPrototype` är redan uppdaterad.

Kamerabilder från fas C finns i `Verification/phase-c-spore-flight.png` och `Verification/phase-c-colony.png`. De har granskats visuellt och visar världen utan GUI. Användaren utförde och godkände UI-testet för fas C den 26 november 2026. En ignorerad projektkopia under `Verification/UnityProject/` användes för tidigare verifiering när originalprojektet var öppet.

För fas D används `-executeMethod Kantarellworld.Tests.PhaseDVerification.RunAll`. Den kör även alla kontroller från fas A–C och sparar den uppdaterade scenen. Kör utan `-quit`. Med `-batchmode` verifieras regler och interaktioner; Game-vyns OnGUI-bildfångst hoppas uttryckligen över. Utan `-batchmode` öppnar körningen Game-vyn, fångar huvudpanelen och testpanelen och avslutar sedan Editor automatiskt. Kör när projektet inte redan är öppet.

Fas D omfattar **24 nya interaktionskontroller** utöver de 97 från fas B/C, samt 9 scen- och kamerakontroller från fas A: **130 kontroller totalt**. De nya kontrollerna täcker pekarens förhandsvisning och utförande, nodträffar vid utzoomning, upprepade klick, återställning av verktyg, panorering vid olika zoom och tidssteg, zoomankare, vygränser, zoom över UI, inaktiv UI och simuleringens oberoende av kameran. Resultatet loggas i `unity-phase-d-final.log`.

Den riktiga Game-vyn med UI finns i `Verification/phase-d-ui.png` och `Verification/phase-d-debug.png`. Det är faktiska Editor-renderingar, inte mockuper. Användaren har även manuellt godkänt fas D-kontrollerna.

### Verifiering av patch 0.1.1

Använd `-batchmode -projectPath <projektmapp> -executeMethod Kantarellworld.Tests.PassiveFruitingVerification.RunAll -logFile <loggfil>` utan `-quit` när projektet inte redan är öppet. Körningen sparar scenens Inspector-fält och går sedan in i Play Mode. Ingen paket-, inputsystems- eller renderpipelineändring behövs.

Den nya sviten återkör kontrollerna från fas A–D. De ursprungliga manuella scenarierna stänger tillfälligt av ny fruktsättning för att isolera 0.1-reglerna; separata integrationstester kör manuella planteringar och sporfärder med passiv fruktsättning på. Passivtesterna täcker varierad storlek och tid, synlig tillväxt, en svamp per nod, mognadsreservation, mindre överlappning, skydd mot kluster, blockerat terrängutrymme och senare återförsök, anslutning/hälsa/död/återanslutning, återställning, olika tidssteg och oförändrat antal noder och kanter efter lång inaktivitet.

Slutkörningen i Unity 6000.3.11f1 godkände **214 kontroller**: de 130 från version 0.1 och **84 nya** för patchen. Körningen avslutades med kod 0 utan kompileringsfel eller körundantag; se `unity-patch-011-final.log`.

| Acceptanskrav för 0.1.1 | Verifiering |
| --- | --- |
| Tom ansluten nod producerar en svamp utan fler klick | Play Mode: fördröjning, knopp, gradvis tillväxt och mognad |
| Passiva svampar är mindre än manuella | Storleksintervall och renderad jämförelse med en verklig manuell avkomma |
| Olika slutstorlekar och tillväxthastigheter | Flera noders profiler och utveckling över simulerad tid |
| Mindre överlappning men inga täta kluster | Mogna fotavtryck, justerbar tolerans, stor överlappning nekas |
| Inga svampar på blockerad mark | Nod under sten och hatt intill sten; återförsök efter frigjord yta |
| Högst en svamp per nod | Upprepade kontroller, manuell dubbelplantering och befintliga dödsregler |
| 0.1-funktionerna fungerar fortsatt | Hela tidigare sviten plus sporer och manuell plantering med passiv tillväxt på |
| Ingen passiv nätverksexpansion | Nod- och kantantal oförändrade efter fruktsättning och lång inaktivitet |

Unity-kamerabilder från Play Mode sparas i `Verification/passive-fruiting-*.png`, inklusive växande och mogna kolonier samt jämförelse med en faktiskt manuellt planterad svamp. Tester använder produktionens tillväxtkod med bestämda tidssteg; bilderna innebär inte att en hel 180-sekundersperiod har speltestats manuellt i realtid.

### MVP-acceptans

| Krav | Verifiering |
| --- | --- |
| En stillastående originalkantarell vid start | Scen- och Play Mode-kontroller; tidigare användartest |
| Yta och underjord syns samtidigt | Granskade bilder från Unitys kamera och Game-vy |
| Panorering utanför startvyn och zoom | Kameragränser, zoomnivåer och tidigare användartest |
| Space fokuserar originalet vid användbar zoom | Bindningen kvar; fokuseringskontroller och tidigare användartest |
| Progressiv myceltillväxt | Play Mode kontrollerar linjens spets före målet; bildgranskning |
| Förgrening och tillväxt via flera noder | Fas B Play Mode |
| Svamp från giltig ansluten nod | Fas B Play Mode |
| Sporer skapar mindre frånkopplad svamp | Fas C Play Mode och bildgranskning |
| Frånkopplingsskada och död | Hälsoregler och fas C Play Mode |
| Återanslutning stoppar skada | Fas C och D Play Mode, inklusive stora tidssteg |
| Ofullständiga och ogiltiga trådar ger ingen anslutning | Grafkontroller och fas C Play Mode |
| Ingen svamp på stenen | Terrängkontroller samt mycel- och sporvalidering i Play Mode |
| Mycel och rötter kan skiljas åt | Bildgranskning: ljust gult mycel, tjocka bruna rötter |
| Ingen resursförbrukning eller ekonomi | Kodgranskning av expansion; inga sådana system finns |
| Inga fiender, strider eller färdighetsträd | Granskning av scen och projektkod |
| Återställning och omspelning utan gammalt tillstånd | Fas B–D Play Mode, även under samtidig sporfärd och tillväxt |

Scenbyggaren under `Assets/_Project/Editor/` användes för den första scenen. Den vägrar skriva över en befintlig scen. Redigera normalt den sparade scenen i Unity.
