# WareHouse360 opnieuw installeren op een Pico-headset

Deze handleiding verwijdert de app volledig van de headset en zet ze opnieuw met de juiste
permissies en het OBB-databestand. Reken op ongeveer vijf minuten per headset.

Je hebt nodig:

- de headset met een USB-kabel aan de pc
- de map met `adb.exe`: `C:\Users\Relinde Theunynck\AppData\Local\RTC XR Controller\platform-tools`
- de twee bestanden uit `C:\Users\Relinde Theunynck\Downloads\1.0\`:
  `VirtualTour360-Android-Shipping-arm64.apk` en `main.1.com.OneBonsai.WareHouse360.obb`

---

## 1. Voorbereiding

1. Zet de headset aan, log in en zet hem op tafel (niet in slaapstand).
2. Steek de USB-kabel in de pc. Zet in de headset de bril op en bevestig de melding
   **USB-foutopsporing toestaan**. Vink *Altijd toestaan vanaf deze computer* aan.
3. Open PowerShell in de platform-tools-map:

```bash
cd "C:\Users\Relinde Theunynck\AppData\Local\RTC XR Controller\platform-tools"
```

4. Controleer dat de headset gezien wordt:

```bash
.\adb devices
```

Je moet één regel krijgen die eindigt op `device`. Staat er `unauthorized`, dan is stap 2 niet
bevestigd. Staat er niets, probeer een andere USB-poort of kabel (een laadkabel zonder datalijnen
werkt niet).

---

## 2. Installeren

Voer deze zes commando's uit, in deze volgorde. Wacht telkens tot het vorige klaar is.

**Stap 1 — de oude app verwijderen.** Dit wist ook de oude OBB-map, daarom zetten we die later
opnieuw.

```bash
.\adb uninstall com.OneBonsai.WareHouse360
```

**Stap 2 — de nieuwe APK installeren.** `-r` vervangt een bestaande installatie, `-g` geeft meteen
alle permissies, zodat je de toestemmingspopup in de headset niet meer krijgt.

```bash
.\adb install -r -g "C:\Users\Relinde Theunynck\Downloads\1.0\VirtualTour360-Android-Shipping-arm64.apk"
```

**Stap 3 — de OBB-map aanmaken.**

```bash
.\adb shell mkdir -p /sdcard/Android/obb/com.OneBonsai.WareHouse360
```

**Stap 4 — het OBB-bestand pushen.** Dit duurt het langst (het bestand is groot); laat de kabel
zitten tot er een snelheidsregel verschijnt.

```bash
.\adb push "C:\Users\Relinde Theunynck\Downloads\1.0\main.1.com.OneBonsai.WareHouse360.obb" /sdcard/Android/obb/com.OneBonsai.WareHouse360/
```

**Stap 5 en 6 — opslagpermissies.** Normaal al geregeld door `-g` in stap 2, maar schaadt niet.

```bash
.\adb shell pm grant com.OneBonsai.WareHouse360 android.permission.READ_EXTERNAL_STORAGE
```

```bash
.\adb shell pm grant com.OneBonsai.WareHouse360 android.permission.WRITE_EXTERNAL_STORAGE
```

---

## 3. Controleren

Staat het OBB-bestand er, en is het even groot als op de pc?

```bash
.\adb shell ls -l /sdcard/Android/obb/com.OneBonsai.WareHouse360/
```

Zijn de permissies toegekend? Je zoekt regels met `granted=true`.

```bash
.\adb shell dumpsys package com.OneBonsai.WareHouse360 | findstr granted
```

Start daarna de app in de headset en kijk of de 360°-beelden laden. Laden ze niet, dan staat het
OBB-bestand op de verkeerde plaats of is het onvolledig gepusht: herhaal stap 3 en 4.

---

## 4. Problemen oplossen

| Melding of symptoom | Oorzaak | Oplossing |
| --- | --- | --- |
| `INSTALL_FAILED_UPDATE_INCOMPATIBLE` | de oude app is met een andere sleutel ondertekend | stap 1 opnieuw uitvoeren, daarna stap 2 |
| `INSTALL_FAILED_INSUFFICIENT_STORAGE` | headset vol | andere apps of oude OBB-mappen verwijderen |
| `adb: no devices/emulators found` | headset niet herkend of USB-foutopsporing niet bevestigd | stap 2 van de voorbereiding herhalen |
| `device unauthorized` | de melding in de headset is niet bevestigd | bril opzetten, melding bevestigen, dan `.\adb devices` |
| App vraagt toch om bestandstoegang | Android 11+ vraagt aparte toestemming voor alle bestanden | `.\adb shell appops set com.OneBonsai.WareHouse360 MANAGE_EXTERNAL_STORAGE allow` |
| Popup moet opnieuw verschijnen | app-data bevat al een antwoord | `.\adb shell pm clear com.OneBonsai.WareHouse360` (OBB blijft staan) |
| `Permission denied` bij het pushen | pad bestaat niet | stap 3 opnieuw uitvoeren |

---

## Alles in één blok

Voor wie het snel wil herhalen op een volgende headset:

```bash
.\adb uninstall com.OneBonsai.WareHouse360; .\adb install -r -g "C:\Users\Relinde Theunynck\Downloads\1.0\VirtualTour360-Android-Shipping-arm64.apk"; .\adb shell mkdir -p /sdcard/Android/obb/com.OneBonsai.WareHouse360; .\adb push "C:\Users\Relinde Theunynck\Downloads\1.0\main.1.com.OneBonsai.WareHouse360.obb" /sdcard/Android/obb/com.OneBonsai.WareHouse360/; .\adb shell pm grant com.OneBonsai.WareHouse360 android.permission.READ_EXTERNAL_STORAGE; .\adb shell pm grant com.OneBonsai.WareHouse360 android.permission.WRITE_EXTERNAL_STORAGE
```

Let op: bij een andere pc of gebruiker veranderen de twee paden naar de APK en het OBB-bestand.
