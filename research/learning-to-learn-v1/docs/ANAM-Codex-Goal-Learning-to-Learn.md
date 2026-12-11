# ANAM — Goal pro Codex: naučit se učit

**Identifikátor:** ANAM-L2L-01  
**Stav:** připravené výzkumné zadání; tato kampaň zde nebyla spuštěna ani vědecky zmrazena.  
**Repozitář pro implementaci:** D:/02_DEV/GIT/Anam  
**Výchozí výsledek:** dokončené ANAM-008D-v3 a jeho opravený běhový a diagnostický režim.

## 1. Cíl

Najdi, implementuj a nezávisle ověř takovou kombinaci lokální paměti a plasticity, aby ANAM díky předchozí zkušenosti zlepšil způsob, kterým se učí nové vztahy.

Pracuj jako autonomní výzkumný a implementační agent. Prostuduj aktuální architekturu, formuluj hypotézy, vytvářej kandidáty, prováděj vývojové pokusy a podle výsledků rozhoduj, které mechanismy zachovat, upravit nebo opustit. Výsledkem má být fungující implementace s reprodukovatelným ověřením, případně přesně doložená hranice toho, čeho se v rozpočtu podařilo dosáhnout.

Konkrétní kombinace mechanismů není předem určená. Neexistuje požadavek použít současně glie, synapse i samomodifikaci. Každá složka má mít vysvětlenou funkci a ověřitelný přínos.

Hlavní schopnost vyjádřená běžným jazykem:

> ANAM získá zkušenost s několika úlohami. Když následně dostane nové vztahy, jejichž odpovědi dosud nezná, dokáže se je díky této zkušenosti naučit lépe než stejný ANAM bez získaného nastavení učení.

Úspěch nevyžaduje správné odpovědi před prvním pozorováním nového vztahu. Vyžaduje lepší osvojování nového vztahu ze stejných dostupných informací.

## 2. Výchozí poznatky

008-D v3 podle dodaného reportu dokončilo 240 primárních případů a jejich 240 nezávislých procesních replayů nad 40 párovanými historiemi. Akumulátor s evidencí −3 až +3 měl ve stabilním hlučném prostředí přesnost 79,60 % proti 70,57 % pravidla posledního pozorování. Při změně vztahu měl horší průběžné skóre, ale nižší souhrnnou chybovost v hodnocené stacionární a změnové části. Kódová, RAM a konvenční FSM implementace akumulátoru se v pozorovaných neintervenčních průbězích shodovaly. [R1]

Z toho pro tuto kampaň plyne pracovní hypotéza: ANAM už má použitelný způsob uchovávání evidence; další přínos může přinést zkušeností měněná citlivost, konsolidace, zapomínání nebo jiná regulace osvojování vztahů.

Tato hypotéza není výsledek nového experimentu. Samotný lepší pevný akumulátor ani přepis kódu nejsou důkazem učení způsobu učení.

Před implementací ověř zdroje a aktuální stav repozitáře. Výchozí report uvádí prospektivní freeze commit f86627fa9000e21847aec6277be60d32141c3735, ale aktuální pracovní strom může obsahovat důležitou necommitnutou práci a výsledky. Pouhé přepnutí na uvedený commit nemusí obnovit všechny potřebné závislosti. [R1, R3]

## 3. Rozliš dvě úrovně hledání

### Codex hledá konstrukci

Během vývoje smíš měnit počáteční neuronové programy, pravidla, propojení, rozložení paměti, lokální regulátory a tréninkové prostředí. Smíš automatizovat porovnání kandidátů a vybírat podle vývojových výsledků.

Tato činnost je vývoj ANAMu řízený Codexem. V evidenci kampaně ji tak označ.

### ANAM získává způsob učení zkušeností

Po zmrazení kandidáta probíhají jeho změny činností ANAMu z povolených pozorování. Hostitel ani Codex během závěrečného testu nevybírá jeho parametry podle skrytého typu úlohy, nepřepisuje jeho stav podle skóre a nedodává hotové odpovědi.

Vývojářem napsaný počáteční mechanismus učení je povolen. Přínos předchozí zkušenosti však musí přenášet stav, který vznikl činností ANAMu během expozice. Autonomní objev celého aktualizačního algoritmu je případná další schopnost; nesmí se automaticky tvrdit na základě tohoto goalu.

## 4. Co smíš zkoušet

Máš volnost kombinovat zejména:

- rychlé lokální stopy, časová okna a pracovní paměť;
- déle přetrvávající paměť konkrétních vztahů;
- přetrvávající regulaci rychlosti nebo podmínek učení;
- citlivost na jednotlivý rozpor a na opakované rozpory;
- konsolidaci, zapomínání a selektivní přepis;
- lokální synaptické změny;
- glialní nebo jiné explicitně modelované lokální regulační mechanismy;
- parametrovou či strukturální plasticitu neuronových programů, pokud je její rozsah bezpečně definován a měřen.

Začni nejjednoduššími kandidáty, které mají šanci splnit cíl. Více časových stop nebo zkušeností měněná citlivost jsou možné počáteční hypotézy, nikoli povinné řešení.

Samomodifikující program je legitimní způsob reprezentace vlastností neuronu. Netlač výzkum do centrálního generátoru hotových řešení. Pokud RAM nebo jednoduchý referenční stroj realizuje stejný mechanismus, použij ho ke kontrole a výsledek pravdivě popiš.

Změna rozsahu akumulátoru sama o sobě může být užitečná vývojová varianta. Pokud je její hodnota vybrána Codexem a pak se nikdy nemění zkušeností ANAMu, nepředstavuje splnění celého cíle.

## 5. Funkční oddělení stavu

U kandidáta vysvětli a zdokumentuj tři role:

| Role | Co typicky obsahuje | Zachování při hlavním testu přenosu |
|---|---|---|
| Rychlý stav | Právě probíhající události, eligibility, časování, dočasné stopy | Obnovit na společný korektní počáteční stav |
| Znalost konkrétní úlohy | Například naučené přiřazení podnětu k výsledku | Vyčistit stejně v porovnávaných větvích |
| Naučená regulace učení | Stav ovlivňující osvojování, uchovávání nebo využití nové evidence | Zachovat v zkušené větvi; obnovit na počáteční hodnotu v kauzální kontrole |

Není předepsáno, že tyto role musí být tři fyzicky oddělené struktury. Mohou být distribuované nebo zakódované v programu. Je však nutné vytvořit důvěryhodný zásah, který odliší přenesené odpovědi od přenesené regulace učení.

Reset nesmí rozbít invarianty, pending události ani konzistenci systému. Jeho legitimitu ověř mechanicky. Jestli nelze vytvořit odpovídající kontrolu, omez závěr na pozorovaný funkční přenos a netvrď jeho konkrétní příčinu.

Každá změna podstatného stavu musí mít dohledatelný původ: vlastníka, povolené pozorování, předchozí a následný stav a skutečné použití při další činnosti. U změn kódu navíc issuing PC, změněné bajty, commit a následné vykonání.

## 6. Vývojové prostředí a zkušenost

Jako první prostředí můžeš využít stávající kontextové asociace a hlučné výsledky. Rozšiř je v tom směru, který umožní věcně testovat učení způsobu učení.

Ve vývojových rodinách obměňuj přinejmenším konkrétní přiřazení odpovědí a vlastnosti prostředí relevantní pro učení, například míru šumu nebo četnost neohlášených změn. Skryté parametry, cílové tabulky, skóre a označení změn zůstávají u evaluátoru.

Zdrojové a nové úlohy mohou sdílet určitou vlastnost prostředí, ze které je možné získat užitečnou zkušenost. Tuto souvislost přesně deklaruj. Například zkušenost s častými změnami může být užitečná pro nové vztahy v podobně proměnlivém prostředí. Nové konkrétní odpovědi však nesmějí být určeny starými odpověďmi.

Mezi metahistoriemi vlastnosti prostředí obměňuj. Jedna natrvalo optimální konfigurace nemá být jediným prostředím kampaně. Ověř také alespoň vývojovou kontrolu, ve které předchozí zkušenost novému prostředí neodpovídá; přenos může mít i cenu.

U nového fyzického kódování dovol skutečné přeučení. Automatické hostitelské přemapování na správnou odpověď není přenos ANAMu. Přejmenování identifikátorů při stejném rozhraní a změnu fyzického vstupu reportuj odděleně.

Pokud experiment používá vnější hranice úloh nebo laboratorní reset jejich paměti, uveď to jako součást protokolu. Takový výsledek neznamená, že ANAM hranice úloh sám objevil.

Přenos mezi odlišnými strukturami úloh je vyšší milník. Lze ho zkoumat v rámci kampaně, ale úspěch v jedné deklarované rodině nesmí být popisován jako obecná schopnost učit se libovolné úlohy.

## 7. Minimální rozhodující porovnání

Po zdrojové zkušenosti vytvoř následující větve pro stejné nové úlohy:

| Větev | Počáteční stav nové úlohy | Regulace učení |
|---|---|---|
| A — zkušený ANAM | Společný vyčištěný stav úlohy a rychlého stavu | Zachovaná regulace získaná zkušeností |
| B — reset regulace | Shodný se A | Stejný learner, regulace obnovena na výchozí hodnoty |
| C — silná pevná reference | Srovnatelný počáteční stav a stejné rozhraní | Nejlepší pevné pravidlo vybrané jen z vývojových dat |

A a B musí být stejný zmrazený learner a lišit se pouze zamýšleným legitimním zásahem. Na nové úloze se mohou dál učit podle stejného programu; liší se předchozí zkušeností zachovanou v regulaci.

Pevná reference nesmí být záměrně slabá. Vývoj zahrne dosavadní akumulátor, poslední pozorování a relevantní pevné varianty. Kde to dává smysl, zahrň i kandidáta s regulací fixovanou na nejlepší hodnotu nalezenou během vývoje. Jedna reference pro konečné srovnání se zvolí před závěrečnou validací a nesmí se měnit podle skrytého režimu jednotlivé testové úlohy.

Větve dostanou stejné nové pozorování, stejnou kapacitu pro dané srovnání a stejný limit nové práce. Skutečnou práci měř; nemusí mít přesně stejný počet vykonaných instrukcí.

Zdrojovou zkušenost, její náklady a všechny klony účtuj. Nepředstavuj zkušenému ANAMu minulý trénink jako bezplatnou výhodu. Uveď zvlášť výkon při nové úloze a cenu celé historie. Vedle porovnání se stejnou zdrojovou expozicí lze popisně uvést i pevnou referenci, která předchozí trénink nepotřebuje.

Pro lokalizaci mechanismu proveď reset, zmrazení nebo výměnu získaného regulačního stavu. Prokaž, že zásah ovlivňuje osvojování nových vztahů, nikoli pouze přenáší starou správnou odpověď.

## 8. Co bude znamenat splnění goalu

### Funkční a kauzální podmínky

Musí současně platit:

1. ANAM získá změněný regulační stav vlastní činností z povolených pozorování.
2. Tento stav přetrvá do nové úlohy při odstranění paměti konkrétních starých odpovědí.
3. Novou úlohu se musí naučit z nových dat; hostitel její řešení neinstaluje.
4. Zachování versus legitimní reset regulace způsobí reprodukovatelný rozdíl v učení.
5. Výhodu nelze vysvětlit skrytými labely, výběrem režimu hostitelem, různou dostupnou informací nebo neúčtovanou kapacitou.
6. Výsledek se potvrdí na oddělených nových metahistoriích po zmrazení implementace.

### Praktický cílový práh pro tuto kampaň

Primární metrikou bude kumulativní predikční chyba při osvojování nových úloh, včetně počátku učení. Předpověď zaznamenej před obdržením příslušného výsledku; potom dovol normální aktualizaci.

Cílový práh navržený pro tento goal:

- alespoň 10% relativní snížení průměrné chyby A proti B;
- alespoň 10% relativní snížení průměrné chyby A proti C;
- kladná dolní hranice 95% intervalu párového rozdílu pro obě srovnání a průchod předem zvolenou korekcí dvou primárních testů;
- splněná kauzální, reprodukční a zdrojová kritéria.

Relativní přínos vůči každé referenci počítej jako 1 − průměrná_chyba_A / průměrná_chyba_reference. Oba průměry používají stejné předem stanovené váhy celých metahistorií a případných strat. Nepoužívej průměr jednotlivých procentních zlepšení historií.

Jde o předem navržené kritérium praktického úspěchu, ne o očekávaný nebo zaručený výsledek. Interval nad nulou dokládá podporu kladného rozdílu; nedokládá automaticky, že skutečný přínos převyšuje 10 %. Tuto druhou věc by vyžadovala i odpovídající spodní mez intervalu. Při nulové chybě reference relativní zlepšení nedělit nulou a nepovažovat tento práh za dosažený.

Pokud vyjde kauzální přínos předchozí zkušenosti proti B, ale nepodaří se překonat silnou pevnou referenci C, jde o užitečný částečný výsledek. Označ ho tak; celkové kritérium goalu nesnižuj po zhlédnutí dat.

## 9. Vývoj a závěrečný test

### Vývojová část

Průběžně zkoušej a vyřazuj kandidáty. Každý musí mít krátce zaznamenané:

- hypotézu a změnu proti předchozí verzi;
- hash konfigurace a implementace;
- použitá vývojová data a prostředky;
- výsledky, včetně neúspěchu;
- rozhodnutí pokračovat, upravit nebo opustit.

Pro každý vývojový pokus není potřeba nová rozsáhlá vědecká preregistrace. Je potřeba reprodukovatelný záznam a jasné oddělení od finálního ověření.

Běžné opravy, izolované větve, lokální experimenty a další iterace v rozsahu goalu řeš samostatně. Nepředávej uživateli každé běžné implementační rozhodnutí.

### Uzavření kandidáta

Před závěrečným testem vyber jednoho kandidáta a jednu silnou pevnou referenci. Zmraz:

- kód, závislosti a konfigurace;
- stavy, které se přenášejí a resetují;
- generátor zdrojových i cílových úloh, jejich oddělení a informační rozhraní;
- délku zkušenosti a nového učení;
- metriky, dvě primární hypotézy a statistickou analýzu;
- prostředky, počty případů, chybové klasifikace a pravidla dokončení;
- nové seeds a mechanismus ochrany odděleného hodnocení.

Nepoužívej vědecké historie 008-D v3 ani vlastní vývojové historie jako nové potvrzující výsledky.

### Oddělené hodnocení

Výchozí plán je nejméně 40 nezávislých úplných metahistorií. Každá obsahuje vlastní zdrojovou zkušenost a své nové cílové úlohy se všemi porovnávanými větvemi. Rozsah lze před freeze upravit podle vývojové variability a proveditelnosti; finální počet není dovoleno měnit podle průběžné významnosti.

Stejná zdrojová zkušenost s více cílovými úlohami je jeden cluster. Klony, epizody, resetované větve ani replaye nepřidávají nezávislé pozorování.

Použij párovou analýzu celých metahistorií. Lze navázat na 20 000 bootstrapů celých clusterů a přesný oboustranný znaménkový test se dvěma Holm-korigovanými srovnáními. V takovém případě explicitně odliš interval průměru od testu vyváženosti znamének nenulových rozdílů. Nulové rozdíly zachovej v reportu; degenerované intervaly nejsou důkaz ekvivalence.

Pokud je historie stratifikována podle rodiny prostředí, předem urči váhy a resampling uvnitř strat. Přenos do jednotlivých rodin a směry přenosu reportuj, i když hlavní souhrn vyjde kladně.

Při spojování znaménkových počtů napříč stratami formuluj nulovou hypotézu jako vyváženost znamének nenulových párových rozdílů v každé stratě. Přesný binomický test spojených počtů není automaticky přesným testem pouze nulového agregovaného průměru nebo mediánu směsi.

Vývoj nesmí mít přístup ke konkrétním finálním výsledkům pro ladění. Technické ověření tvaru schedule a nákladové obálky může provádět oddělený validátor bez změny kandidáta. Zveřejnění konkrétního testového výkonu uzavírá daný testovací panel pro další nezávislé potvrzování.

Finální test spusť s jedním vybraným kandidátem. Negativní výsledek se nesmí napravit přeladěním na stejných datech. Technické přerušení zachovej a případnou opravu odděl verzí, novým freeze a novým panelem; dokončené staré případy selektivně nepřimíchávej.

## 10. Rozpočty a proveditelnost

Výchozí funkční reference je profil 008D2-I512-A160K-G320K:

| Prostředek | Referenční mez |
|---|---:|
| VM instrukcí na aktivaci | 512 |
| Auditní záznamy jedné VM | 160 000 |
| Agregátní audit a evidence původního případu | 320 000 |
| Kumulativní doručení původního případu | 8 192 |
| Kumulativní VM instrukce původního případu | 2 000 000 |
| Runtime process-sum working set | 512 MiB |
| Samostatná kompilace | 2 GiB |

Tyto per-case hodnoty pocházejí z původního protokolu, nikoli z libovolně dlouhé metahistorie. Nový protokol musí stanovit konečné celkové limity pro celou zdrojovou zkušenost, přenos, nové učení a diagnostiku. Nesmí je obcházet rozdělením stejné historie do procesů nebo resetem účetnictví.

Začni současnou modelovanou kapacitou: osm neuronů, 256 B RAM na neuron a 4 096 B kódu na neuron. Nejdřív hledej užitečnou kombinaci v této kapacitě. Její rozšíření je možné jako explicitně verzovaný vývojový kandidát s konkrétním zdůvodněním, samostatným účtováním a odpovídající stejně kapacitní kontrolou. Nesmí být vydáváno za přínos samotného učicího mechanismu.

Potřebné změny délky expozice nebo diagnostických limitů stanov před příslušným během z úplného pracovního protokolu. Ověř je na vývojových a zátěžových případech včetně všech větví, analýzy a exportu. Po zmrazení finálního testu jsou pevné. Runtime a build paměťové meze z tabulky zůstávají stropy této první kampaně.

Primární měření ber přednostně z živých předpovědí. Diagnostické klony používej pro skutečné kauzální otázky; jejich počet nesmí bezdůvodně růst s každým checkpointem. Streamování snižuje paměť, nikoli počet účtovaných událostí.

Zachovej opravený watchdog s PID a časem vzniku, kontrolu dokončení pracovníka i přesných počtů operací a testy timeoutu, potomků a překročení limitů. Vzorkovaný working set není OS vynucený hard cap. CPU, wall time, VM instrukce, FSM přechody a hostitelské regulační aktualizace jsou různé jednotky. [R2, R3]

### Mantinel první výzkumné kampaně

Pro tento goal navržený výchozí rozsah:

- nejvýše 24 významných kandidátních konfigurací;
- nejvýše tři vývojová kola s krátkým souhrnem rozhodnutí;
- nejvýše šest hodin součtu CPU všech experimentálních procesů a replayů;
- analýzu, kompilaci a export měřit a vykázat samostatně, se samostatnými konečnými timeouty;
- jeden závěrečný potvrzující panel vybraného kandidáta.

Před větším kolem odhadni náklady a vyhraď prostředky na závěrečnou validaci. Limit není cíl k vyčerpání. Jakmile máš dostatečně podloženého kandidáta, ukonči hledání a ověř ho.

Je-li limit vyčerpán bez kandidáta, kampaň uzavři s konkrétními poznatky. Neprodlužuj ji automaticky, dokud náhodně nevyjde příznivý výsledek.

## 11. Zachování projektu a praktická implementace

Před změnami přečti aktuální AGENTS.md a relevantní dokumentaci. Zachovej existující změny i výsledky; nepoužívej reset, stash ani clean jako zkratku k čistému stromu. Použij novou výzkumnou větev, například research/learning-to-learn-v1, pokud je název volný.

Nové mechanismy dělej opt-in. Historické implementace a výsledky nepřepisuj. Zkontroluj přesné závislosti skutečného pracovního stromu, nikoli jen HEAD. Zdrojový bundle a manifest musí zahrnovat i potřebné původně necommitnuté závislosti.

Používej cílené regresní a mechanické kontroly. Historické vědecké matice neopakuj bez konkrétního důvodu. Zachovej i nezdařené vývojové varianty a příčiny technických přerušení.

Runtime ANAMu v této kampani používá CPU a vlastní modelované mechanismy. Externí LLM, Ollama nebo hostitelský optimalizátor nesmí za něj během hodnocení řešit úlohu nebo určovat aktualizace. Codexova pomoc při vývoji kódu není součástí učení testovaného learneru.

Hostitel může vytvářet prostředí, doručovat povolené skutečné události a vyhodnocovat výsledky. Bounded lokální regulační buňka může být implementována hostitelským kódem, pokud je explicitní součástí modelu, má deklarovaný stav, lokální vstupy, účtovanou práci a nemá přístup k privátním skóre. Takovou buňku odliš od obecného hostitelského řízení.

## 12. Požadované výstupy

Dodej:

1. Implementovaného nejlepšího kandidáta a reprodukovatelnou konfiguraci.
2. Stručný popis, co se v ANAMu učí, kde tento stav žije a jak ovlivňuje další učení.
3. Přehled kandidátů a výsledků včetně neúspěšných směrů.
4. Mechanické a kauzální ověření přenosu regulačního stavu.
5. Zmrazený závěrečný protokol, zdroje, seeds a manifest.
6. Úplné výsledky finálního porovnání, per-history data, měření prostředků a přesné nezávislé procesní replaye.
7. Reprodukční příkazy a stručný lidsky srozumitelný závěr.

Rozliš alespoň tyto výsledky:

| Výsledek | Význam |
|---|---|
| LEARNING_TO_LEARN_GOAL_MET | Splněna funkční a kauzální kritéria, praktický práh i finální ověření v deklarovaném rozsahu |
| EXPERIENCE_CONDITIONED_ADAPTATION_SUPPORTED | Doložen přínos získané regulace; silnější praktická podmínka goalu nebyla úplně splněna |
| BETTER_FIXED_RULE_FOUND | Codex našel lepší pevné pravidlo, ale přenos zkušeností změněného způsobu učení nebyl doložen |
| MECHANISM_ONLY | Technická adaptace funguje, funkční přenos na nové úlohy neprošel nebo nebyl ověřen |
| NOT_FOUND_WITHIN_BUDGET | Cíl v rozpočtu nenalezen; výsledky a konkrétní omezení jsou zachované |
| TECHNICALLY_BLOCKED | Úplný protokol nemá platné provedení; není dovoleno hlásit vědecký úspěch |

Samostatně uveď rozsah přenosu, srovnání kódu a dat, případný přínos glie či synapsí a případný objev nového pravidla. Nevyvozuj tyto schopnosti automaticky z hlavního štítku.

Závěrečná zpráva má nejprve odpovědět:

- Co se podařilo?
- Co se ANAM skutečně naučil ze zkušenosti?
- Proč víme, že nejde pouze o zapamatované odpovědi nebo ruční výběr Codexu?
- V jakých nových úlohách získal výhodu a kolik stála?
- Kde se výhoda neprojevila nebo kde přenos škodil?
- Jaký konkrétní další krok podporují získané výsledky?

## Zdroje výchozího stavu

[R1] [Experiment-008-D2-v3-report.md](https://chatgpt.com/library?file_id=libfile_fde3_f-78c05141433c81919721df47ba52d34e_1ca077b13e988191a4bd4d8d9589dc32&account_id=personal) — dokončená vědecká část, výsledky, meze interpretace a zachování verzí.

[R2] [Experiment-008-D3-engineering.md](https://chatgpt.com/library?file_id=libfile_fde3_f-acc9c29bdb3c8191971a9697fa9112eb_1ca077b13e988191a4bd4d8d9589dc32&account_id=personal) — engineering gate a oprava identifikace procesů.

[R3] [Experiment-008-D-v3-reproduction.md](https://chatgpt.com/library?file_id=libfile_fde3_f-6eada8e01c0c819195cfddc85c61797c_1ca077b13e988191a4bd4d8d9589dc32&account_id=personal) — reprodukční a zdrojový režim.

Číselné prahy nové kampaně v tomto dokumentu jsou návrhem zadání. Historická tvrzení jsou převzata z uvedených reportů; samotné jejich přečtení není nezávislým replayem historických běhů.

