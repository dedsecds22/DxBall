# DxBall

[Magyar](#magyar) | [English](#english)

## Magyar

A **DxBall** egy klasszikus téglatörő játék Unityben. Üsd vissza a labdát az ütővel, törd össze a téglákat, és használd ki az időszakosan megjelenő bónuszokat!

### Játékmenet

- Irányítsd az ütőt az egérrel, és tartsd játékban a labdát.
- Törd össze a pályán lévő törhető téglákat a szint teljesítéséhez.
- Gyűjtsd össze a leeső bónuszokat: többek között nagyobb vagy kisebb ütőt, extra labdát, fegyvert, extra életet, illetve robbanó vagy téglákon áthatoló labdát kaphatsz.
- A szintek rácsadatokból generálódnak; a projektben JSON-alapú pályaadatok találhatók.

### Irányítás

| Művelet | Irányítás |
| --- | --- |
| Ütő mozgatása | Egér mozgatása |
| Labda indítása az ütőről | Bal egérgomb |
| Lövés a fegyver bónusz ideje alatt | Bal egérgomb |

### Projekt megnyitása

1. Telepítsd a **Unity 6.3.9f1** verziót (a projektben rögzített Editor-verzió).
2. Nyisd meg a projekt gyökérmappáját a Unity Hubban.
3. Nyisd meg az `Assets/Scenes/Game.unity` jelenetet, majd indítsd el a Play módban.

A Unity a `Packages/manifest.json` alapján állítja vissza a szükséges csomagokat.

### Projekt felépítése

- `Assets/Scenes/` – játékjelenetek
- `Assets/Scripts/` – játékmenet, entitások, pályakezelés és felhasználói felület
- `Assets/Prefabs/` – játékobjektum-prefabok
- `Assets/Resources/` – erőforrások
- `map.json`, `normal_map1.json` – JSON-alapú pályaadatok

## English

**DxBall** is a classic brick-breaker game built with Unity. Bounce the ball with the paddle, break the bricks, and make the most of the power-ups that appear during play!

### Gameplay

- Move the paddle with the mouse and keep the ball in play.
- Break the destructible bricks to complete a level.
- Collect falling power-ups, including paddle size changes, extra balls, a gun, extra lives, and explosive or brick-penetrating balls.
- Levels are generated from grid data; the project includes JSON-based level data.

### Controls

| Action | Control |
| --- | --- |
| Move the paddle | Move the mouse |
| Launch the ball from the paddle | Left mouse button |
| Fire while the gun power-up is active | Left mouse button |

### Open the project

1. Install **Unity 6.3.9f1** (the Editor version recorded in the project).
2. Open the project root folder in Unity Hub.
3. Open the `Assets/Scenes/Game.unity` scene and press Play.

Unity restores the required packages from `Packages/manifest.json`.

### Project structure

- `Assets/Scenes/` – game scenes
- `Assets/Scripts/` – gameplay, entities, level management, and UI
- `Assets/Prefabs/` – game object prefabs
- `Assets/Resources/` – resources
- `map.json`, `normal_map1.json` – JSON-based level data
