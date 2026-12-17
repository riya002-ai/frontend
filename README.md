# MEMORA: Unity project (from scratch)

A fresh Unity project for MEMORA, an AR app that keeps photos and videos with their date, time and place and lets you
relive them on a real surface. **Written with AI assistance (Claude). It has not been compiled or run yet**, so expect to
fix a few small errors on the first build. It is a new codebase, not the source of the earlier APKs.

## What you need (one time)
1. **Unity Hub** and **Unity 2022.3 LTS**. In the Install dialog tick **Android Build Support** with **OpenJDK** and **Android SDK & NDK Tools**.
2. **Git** (https://git-scm.com). Unity needs it to download the camera and gallery plugins.
3. An Android phone that supports **ARCore**, with USB debugging on (only needed to install the APK).

## Open and build (about 20 minutes)
1. Unity Hub > **Add > Add project from disk** > choose this `MEMORA-Unity` folder. Open it with 2022.3.
   Wait while Unity downloads the packages listed in `Packages/manifest.json` (first open takes several minutes).
2. Top menu **MEMORA > 1. Configure project for Android**. Click OK. If Unity asks to restart, choose **Yes**.
3. **Edit > Project Settings > XR Plug-in Management > Android tab > tick ARCore.** (The only manual tick.)
4. **MEMORA > 2. Create AR scene.** This builds the AR rig, the app object and saves `Assets/MEMORA/Scenes/Main.unity`.
   If it says the rig could not be added, add **GameObject > XR > AR Session** and **XR Origin (Mobile AR)** by hand, then run **MEMORA > 3. Wire up scene**.
5. **MEMORA > 4. Build APK.** The file appears at `Builds/MEMORA.apk`. Copy it to your phone and install it.
6. If anything fails, open **Window > General > Console**, copy the red error text and send it to Claude.

## What the app does
Splash, **Sign in / Create account (or continue as guest)**, Home, Camera (photo or video), Details (description, date, time, place), Gallery, Memory View (AR placement on
a floor or table), Nearby (memories with a place, with distance), Friends (placeholder for sharing) and Settings
(reminders on/off, test reminder, About).

## The scripts (`Assets/MEMORA/Scripts`)
| Script | Plain-English job |
|---|---|
| `Core/MemoryRecord.cs` | The shape of one memory: id, time, photo or video, description, place |
| `Core/MemoryStore.cs` | Saves and loads memories in `memory.json` on the phone; deletes a memory |
| `Core/MemoraAccounts.cs` | Sign in and create account, with passwords stored as salted PBKDF2 hashes on the phone |
| `Core/MemoraSettings.cs` | Remembers the reminders on/off choice |
| `Core/MemoraLocation.cs` | Asks for location permission, keeps the GPS position, measures distance |
| `Core/AddressLookup.cs` | Turns GPS into an address using OpenStreetMap (the only online service) |
| `Core/PhotoUtil.cs` | Copies a photo into app storage and loads it as a picture |
| `Core/ReminderService.cs` | Notifies you within 150 m of a saved memory |
| `AR/ARMemoryController.cs` | Finds a floor or table with ARCore, shows the ring, places the memory on tap |
| `AR/ARMemoryCard.cs` | The floating polaroid card showing the photo or video |
| `UI/MemoraApp.cs` | All screens, built in code with Unity UI Toolkit |
| `Editor/MemoraSetup.cs` | The MEMORA menu: configure project, create scene, build APK |

## Known limits
- Reminders only work **while the app is open** (background reminders need a native Android plugin).
- Nearby is a list with distances, not a map. No AR capture mode or confetti effect.
- **Login is local only.** Accounts exist on the phone where they were created (no server, no password reset, no sync). Each account sees only its own memories; guests see guest memories. For real cloud accounts, replace `MemoraAccounts.cs` with Firebase Authentication.
- Data stays on the phone; the only online use is the OpenStreetMap address lookup.
- No AI feature in the app itself. AR surface detection is Google ARCore.
