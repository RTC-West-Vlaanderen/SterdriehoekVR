# Tutorial-scene — wat er nog aangeleverd moet worden

De scene `Assets/Scenes/TutorialScene.unity` is klaar en werkt al zonder video en audio
(er verschijnt dan "Video volgt" op het scherm en de stap blijft gewoon doorklikbaar).
Hieronder staat precies welke bestanden erin moeten en waar je ze koppelt.

## De volgorde in de scene

1. **Uitlegscherm** — tweetalig, legt uit hoe je een knop indrukt. De knop *Verder / Continuer*
   erop is meteen de oefening: wie die indrukt, kan het.
2. **Taalkeuze** — NL of FR, met dezelfde hint er nog eens kort onder.
3. **De 9 tutorialstappen**, in de gekozen taal, met *Overslaan* op elk moment.
4. Door naar `MainScene`, die de gekozen taal overneemt.

De teksten van het uitlegscherm en van de taalkeuze staan **rechtstreeks in de scene**, niet in
`languageData.json`: ze moeten allebei de talen tegelijk tonen, want er is op dat moment nog
geen taal gekozen. Wil je ze aanpassen, doe dat op `TutorialCanvas/HelpPanel` en
`TutorialCanvas/LanguagePanel`.

## Hoe je de bestanden inschuift

1. Zet de video's in `Assets/Video/Tutorial/` en de mp3's in `Assets/Audio/TTS/`.
2. Open `TutorialScene`, selecteer het object **TutorialManager** in de Hierarchy.
3. Sleep de clip van het uitlegscherm in het veld **Help Video Clip**.
4. Daaronder staat de lijst **Steps** met 9 stappen. Elke stap heeft drie lege slots:
   `Video Clip`, `Voice NL` en `Voice FR`. Sleep de juiste bestanden erin.
5. Meer niet — de teksten en de knoppen zijn al gekoppeld.

## De stem

De voice-overs zijn gemaakt met **Artlist AI, stem "Suburb", model "Eleven v3"** — in het
Nederlands heet die stem "Allemansvriend", in het Frans "Proche". Artlist tagt hem als
*Tutorials* en omschrijft hem als dependable, friendly en approachable. Beide talen gebruiken
dezelfde stem, zodat de tutorial consistent klinkt.

Hoe we aan die keuze komen: de oefening zelf speelt op dit moment de **niet**-artlist bestanden
af (`step01_netspanning_nl.mp3` en zo verder; dat staat zo gekoppeld in `MainScene`). De drie
`_artlist`-varianten van step01 in deze map zijn audities die nooit gekoppeld zijn. Uit de
downloadnamen blijkt welke stem elk van die audities is:

| Bestand | Stem | Model |
|---|---|---|
| `step01_netspanning_nl_artlist.mp3` | Suburb | Eleven v3 |
| `step01_netspanning_nl_artlist_v2.mp3` | Gravity | Eleven Multilingual v2 |
| `step01_netspanning_nl_artlist_v3.mp3` | Path | Eleven Multilingual v2 |

Wil je de tutorial liever in Gravity of Path, dan is dat zo opnieuw gegenereerd: in de Artlist
AI-toolkit de stem wisselen, de taal op Nederlands of Frans zetten en de zinnen hieronder
opnieuw ingeven.

## Video's — opnemen in de app zelf

**Alle clips worden opgenomen in `MainScene`, in de app zelf.** Geen beelden van buitenaf en
geen gemaakte animaties: de leerling moet in de tutorial exact zien wat hij straks voor zich
krijgt — dezelfde werkplaats, dezelfde controllers en handen, dezelfde kabels en connectoren.

Richtlijn per clip: 10–20 seconden, loopbaar (begin en eind ongeveer dezelfde situatie),
16:9, 1920×1080, H.264 in een `.mp4`. Ze lopen automatisch in herhaling. Geluid maakt niet
uit: de video wordt stil afgespeeld (`Audio Output Mode = None`), dus je hoeft de audio van
de opname niet te verwijderen.

### De clips zijn gemaakt

Alle clips bestaan al in `Assets/Video/Tutorial/` en zijn gekoppeld aan de stappen. Ze zijn
geregisseerd opgenomen in de scene zelf met `Assets/Tools/VideoCapture/TutorialCapture.cs`,
een play-mode hulpmiddel dat géén deel uitmaakt van de app. Dat script zet de tracking van de
controllers uit, beweegt ze met de hand, bedient de knoppen van het PICO 4 Ultra-model, laat de
juiste knop oplichten en schrijft de beelden weg op 24 fps.

Wil je een clip anders kaderen, dan hoef je geen code te wijzigen: zet een leeg object in de
scene, hang er `TutorialCapture` op, en pas de velden aan (camerapositie en -hoek, lens, welke
knop oplicht, welk voorwerp vastgenomen wordt). Druk op play en de beelden verschijnen in de
opgegeven map. Daarna plak je ze samen met:

```powershell
ffmpeg -framerate 24 -i f_%05d.jpg -c:v libx264 -profile:v baseline -level 3.1 -pix_fmt yuv420p -crf 20 -color_primaries bt709 -color_trc bt709 -colorspace bt709 -movflags +faststart uit.mp4
```

Belangrijk voor wie het script aanpast: het terugleren van beelden gebeurt **asynchroon** via
`AsyncGPUReadback`, en pas nadat de frame volledig gerenderd is. Een gewone `ReadPixels` per
beeld blokkeert de GPU zo lang dat Windows de grafische driver reset — dat liet de editor drie
keer crashen met `DXGI_ERROR_DEVICE_REMOVED`. Laat die opzet dus staan.

Een eigen opname met de headset blijft natuurlijk mogelijk en is op sommige punten
overtuigender; hieronder staat per clip wat erin zit en waar die opgenomen is.

### Hoe opnemen

Twee manieren, allebei goed:

1. **De ingebouwde recorder van de Pico** (snelmenu → schermopname). Geeft precies het beeld
   van één oog, inclusief de stralen en de handen. Daarna ophalen:

```powershell
adb shell "ls -t /sdcard/Movies /sdcard/Pictures /sdcard/DCIM 2>/dev/null"
```

```powershell
adb pull /sdcard/Movies/<bestandsnaam>.mp4 "C:\StredriehoekVR\SterdriehoekVR\SterdriehoekVR\SterdriehoekSchakelingVR\Assets\Video\Tutorial\"
```

2. **`adb shell screenrecord`** als de recorder van de Pico niet meewerkt:

```powershell
adb shell screenrecord --time-limit 25 /sdcard/tut03_teleporteren.mp4
```

Knip daarna de aanloop en het staartje eraf (bijvoorbeeld in Shotcut of DaVinci Resolve) en
sla op als H.264 `.mp4`.

### Waar in MainScene je elke clip opneemt

De oefening is lineair, dus je werkt de app gewoon één keer door en neemt onderweg op. De
kolom "stap in de app" verwijst naar de stappen in `GameManager.InitializeSteps()`.

| Clip | Bestandsnaam | Stap in de app | Waar sta je en wat doe je |
|---|---|---|---|
| 0 | `tut00_knop_indrukken.mp4` | elk vraagpaneel in `MainScene` | Voor het **uitlegscherm** dat als allereerste verschijnt, nog vóór de taalkeuze. Toon enkel: straal op een knop richten en de trekker indrukken. Hou het kort en heel duidelijk, dit is het eerste wat de leerling ziet. Koppel deze clip aan het veld **Help Video Clip** op de TutorialManager, niet aan een stap in de lijst. |
| 2 | `tut02_bewegen.mp4` | meteen na het starten, op `SpawnPoint_Start` | Blijf bij het startpunt naast de werkbank. Linkse joystick: rustig vooruit, achteruit, opzij. Daarna rechtse joystick: een paar keer links en rechts draaien. |
| 3 | `tut03_teleporteren.mp4` | "StartInstruction" (naar de zekeringskast kijken) | Duw de linkse joystick naar voor zodat de gebogen straal verschijnt, richt op de teleportcirkel bij de zekeringskast (`TeleportTriggerFusebox`), laat los. Teleporteer daarna terug naar de werkbank. |
| 4 | `tut04_knoppen.mp4` | "Answer question 1" (Driefasen / Drijfkracht / Monofasen) | Richt de straal van op een halve meter op een antwoordknop en druk de trekker in. Ga daarna dicht bij het paneel staan en raak dezelfde knop met je vinger aan. Druk geen juist antwoord in als je nog verder wil opnemen. |
| 5 | `tut05_vastnemen.mp4` | "Unscrew the lid" (schroevendraaier ligt klaar) | Richt op de schroevendraaier op de werkbank, knijp de grijpknop in, til hem op, draai hem even in je hand, leg hem terug. |
| 6 | `tut06_schroeven.mp4` | "Unscrew the lid" | Zet de punt van de schroevendraaier op een schroefkop van de motor en draai je pols rond tot de schroef zichtbaar loskomt. Twee omwentelingen volstaan. |
| 7 | `tut07_kabels.mp4` | "Place the cables" en "Place the connectors" | Neem een kabel vast, steek hem in de **juiste** klem zodat die groen kleurt, neem dan een tweede kabel en steek die in een **foute** klem zodat die rood kleurt, en trek hem er weer uit. Mag één clip zijn met beide gevallen. |
| 8 | `tut08_toetsenbord.mp4` | "Answer question 2" (spoelspanning invullen) of de code op het eindscherm | Raak het invulvak aan, laat het toetsenbord verschijnen, typ een paar cijfers met de straal en daarna één met je vinger, en druk op Bevestig. |

Optioneel, mogen leeg blijven — de tutorial toont dan "Video volgt":

| Clip | Bestandsnaam | Stap in de app | Waar sta je en wat doe je |
|---|---|---|---|
| 1 | `tut01_welkom.mp4` | meteen na het starten | Rustig rondkijken over de werkplaats: de motor op de werkbank en de zekeringskast in beeld. |
| 9 | `tut09_start.mp4` | meteen na het starten | Stilstaand beeld vanop `SpawnPoint_Start`, zodat de leerling herkent waar hij zal beginnen. |

## Voice-over — exacte teksten

**Deze 18 bestanden bestaan al** in `Assets/Audio/TTS/` en zijn gekoppeld aan de negen stappen.
Ze heten `tut01_welkom_nl_artlist.mp3` tot `tut09_start_fr_artlist.mp3`.

Dezelfde zinnen staan ook als ondertiteling op het paneel (ze komen uit
`Assets/StreamingAssets/languageData.json`, keys `tut_01_body` t/m `tut_09_body`), dus als je
een zin wijzigt, pas hem op beide plaatsen aan én genereer de bijbehorende mp3 opnieuw.

### Stap 1 — Welkom
`tut01_welkom_nl_artlist.mp3`
> Welkom bij de VR-oefening sterdriehoekschakeling. Voor we beginnen, leren we je in een paar korte stappen hoe je in deze app beweegt en dingen vastneemt. Wil je meteen starten, druk dan op Overslaan.

`tut01_welkom_fr_artlist.mp3`
> Bienvenue dans l'exercice VR du couplage étoile-triangle. Avant de commencer, nous t'expliquons en quelques étapes comment te déplacer et manipuler les objets dans cette application. Tu veux commencer tout de suite ? Appuie sur Passer.

### Stap 2 — Rondkijken en bewegen
`tut02_bewegen_nl_artlist.mp3`
> Kijk gewoon rond door je hoofd te draaien. Met de linkse joystick stap je vooruit, achteruit en opzij. Met de rechtse joystick draai je met korte sprongen naar links of rechts.

`tut02_bewegen_fr_artlist.mp3`
> Regarde autour de toi en tournant simplement la tête. Avec le joystick gauche, tu avances, recules et te déplaces sur les côtés. Avec le joystick droit, tu pivotes par petits sauts vers la gauche ou la droite.

### Stap 3 — Teleporteren
`tut03_teleporteren_nl_artlist.mp3`
> Wil je een grotere afstand overbruggen, duw dan de linkse joystick naar voor. Er verschijnt een gebogen straal. Richt ze op de vloer of op een teleportcirkel, bijvoorbeeld bij de zekeringskast of de werkbank, en laat de joystick los om er meteen te staan.

`tut03_teleporteren_fr_artlist.mp3`
> Pour parcourir une plus grande distance, pousse le joystick gauche vers l'avant. Un rayon courbé apparaît. Dirige-le vers le sol ou vers un cercle de téléportation, par exemple près du tableau électrique ou de l'établi, puis relâche le joystick pour t'y retrouver immédiatement.

### Stap 4 — Knoppen bedienen
`tut04_knoppen_nl_artlist.mp3`
> Op de panelen in de ruimte staan knoppen. Richt de straal uit je controller op een knop en druk de trekker in met je wijsvinger. Staat het paneel vlak voor je? Dan kan je de knop ook gewoon met je vinger aanraken.

`tut04_knoppen_fr_artlist.mp3`
> Les panneaux dans la salle comportent des boutons. Dirige le rayon de ta manette vers un bouton et appuie sur la gâchette avec l'index. Si le panneau est juste devant toi, tu peux aussi toucher le bouton avec ton doigt.

### Stap 5 — Voorwerpen vastnemen
`tut05_vastnemen_nl_artlist.mp3`
> Om iets vast te nemen, richt je de straal op het voorwerp en knijp je de grijpknop in aan de zijkant van je controller. Zo neem je de schroevendraaier, het deksel, de kabels en de bruggen vast. Laat de grijpknop los om het voorwerp weer neer te leggen.

`tut05_vastnemen_fr_artlist.mp3`
> Pour saisir un objet, dirige le rayon vers lui et presse le bouton de préhension situé sur le côté de ta manette. C'est ainsi que tu prends le tournevis, le couvercle, les câbles et les ponts. Relâche le bouton pour reposer l'objet.

### Stap 6 — Schroeven los- en vastdraaien
`tut06_schroeven_nl_artlist.mp3`
> Neem de schroevendraaier vast en zet de punt op de kop van een schroef. Draai daarna je pols rond, alsof je echt schroeft. Na enkele omwentelingen komt de schroef los en kan je het deksel afnemen.

`tut06_schroeven_fr_artlist.mp3`
> Prends le tournevis et place sa pointe sur la tête d'une vis. Tourne ensuite ton poignet, comme si tu vissais réellement. Après quelques tours, la vis se détache et tu peux retirer le couvercle.

### Stap 7 — Kabels en bruggen plaatsen
`tut07_kabels_nl_artlist.mp3`
> Neem een kabel of brug vast en breng ze naar de juiste klem. Zit ze juist, dan kleurt de klem groen en blijft ze vastzitten. Zit ze fout, dan kleurt de klem rood: laat gewoon los en probeer een andere klem.

`tut07_kabels_fr_artlist.mp3`
> Prends un câble ou un pont et amène-le vers la bonne borne. S'il est correct, la borne devient verte et la pièce reste en place. S'il est incorrect, la borne devient rouge : relâche simplement et essaie une autre borne.

### Stap 8 — Antwoorden intypen
`tut08_toetsenbord_nl_artlist.mp3`
> Bij sommige vragen moet je een waarde of een code invullen. Raak het invulvak aan en er verschijnt een toetsenbord. Typ de tekens met de straal of met je vinger en bevestig daarna je antwoord.

`tut08_toetsenbord_fr_artlist.mp3`
> Pour certaines questions, tu dois saisir une valeur ou un code. Touche le champ de saisie et un clavier apparaît. Tape les caractères avec le rayon ou avec ton doigt, puis confirme ta réponse.

### Stap 9 — Klaar om te starten
`tut09_start_nl_artlist.mp3`
> Je kent nu de besturing. Je start zo meteen naast de werkbank. Teleporteer eerst naar de zekeringskast om de netspanning te bekijken, en volg daarna de vragen op het scherm. Veel succes!

`tut09_start_fr_artlist.mp3`
> Tu maîtrises maintenant les commandes. Tu vas démarrer à côté de l'établi. Téléporte-toi d'abord vers le tableau électrique pour relever la tension du réseau, puis suis les questions à l'écran. Bonne chance !

## Bronvermelding 3D-modellen

De industriële omgeving gebruikt drie modellen van Sketchfab onder de licentie
**CC Attribution (CC-BY)**. Die licentie verplicht je om de makers te vermelden, bijvoorbeeld
op een bordje in de scene of in de app-info:

| Model | Bestand | Auteur | Licentie |
|---|---|---|---|
| 6 Axis Industrial Robot Arm | `Assets/3D Models/Industrial/Cobot.glb` | JaysonStauffer (Sketchfab) | CC-BY |
| Server Rack | `Assets/3D Models/Industrial/ServerRack.glb` | anais.fernandez (Sketchfab) | CC-BY |
| HAAS VF-2SS CNC | `Assets/3D Models/Industrial/CncMachine.glb` | Earnect (Sketchfab) | CC-BY |

De textures zijn teruggeschaald van 4096 naar 1024 pixels en als JPEG opgeslagen, zodat de
drie modellen samen ongeveer 2 MB wegen in plaats van ruim 35 MB.
