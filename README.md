# PoE2 Temple Overlay

An overlay for the Temple Console in Path of Exile 2 (version 1.0). It shows which room card to place where, what to do with your medallions, and which atlas tree and master to take.

The program only reads the screen. It never clicks, sends no input to the game, and uses no AI. It connects to the internet only when you click **Check for updates**.

![Advice in raw currency mode](docs/mode-raw.jpg)

## Installation

1. Download [Poe2TempleOverlay.exe](https://github.com/Klosiek/poe2-temple-overlay/raw/main/Poe2TempleOverlay.exe). It is a single file, so you can keep it anywhere.
2. Set the game to Windowed Fullscreen (borderless).
3. Double-click the file. You don't need to install anything.
4. An icon appears in the system tray. Right-click it to open the menu or exit.

The file is not signed, so Windows SmartScreen may warn you. To run it anyway, click **More info**, then **Run anyway**. All the code is in the `src` folder, and you can [build the file yourself](#building-from-source).

To update, right-click the tray icon and choose **Check for updates**. The program shows what is new, asks you, downloads the new version from this repository, and restarts. Version 1.0 has no such option, so download the file again.

## Hotkeys

| Hotkey | Action |
| --- | --- |
| Alt+F | Show or hide the advice on the console |
| F | Read the console again and refresh the advice. Works only while the advice is visible |
| Alt+G | Show or hide the 36/36 atlas tree and the master |
| Alt+T | Switch mode: 1. Atziri rush, 2. raw currency |

While the advice is visible and the game is the active window, the game doesn't receive the F key. Hide the advice with Alt+F to get the key back.

## How to use it

1. Open the Temple Console and press **Alt+F**.
2. Check the mode in the box at the top. Press **Alt+T** to change it.
3. Find the card with number 1 and place it on the tile with number 1. Continue with number 2 and so on. For paths, the tile also shows the shape.
4. Leave the cards marked "skip".
5. After you place a card, move the mouse off the board and press **F**. The overlay reads the console again and updates the marks. It never refreshes by itself. When you close the console, the advice disappears.
6. The top line of the box tells you what to do now. Orange means keep building. Green means that the temple is ready, so click Run Temple.

The game asks you to place at least one card. If no card helps, the overlay marks the one that hurts least.

After you kill the Architect, you get restricted room cards. They fit only on tiles the game chooses. Click the card marked "click this card", then press **F**, and the overlay marks the best green tile. In Atziri rush, Royal Access always goes first.

## Modes

### 1. Atziri rush

Works in two steps. In step 1 it looks for the shortest way to the Architect, because killing him gives you the Royal Access Chamber. In step 2 it connects both Atziri's door and the Royal Access Chamber, because completing Royal Access unlocks Atziri. It reaches the door first, since Royal Access destabilises once you can get to it. A gold frame marks the goal, and dashed tiles show the shortest way that is still missing. The tile next to Royal Access can hold a path or any room, because every room joins Royal Access. When the way isn't ready, the box shows how many tiles are missing. Run the temple, leave without clearing, and come back for new cards. The mode aims to kill Atziri as often as possible, so it also counts destabilisation. Closing a temple removes the ends of branches, about 10% of the tiles, and about 30% after a boss. Spare tiles next to the route disappear first and protect it. The overlay places just enough of them to cover the loss after a boss, because more tiles would only add rooms to clear and to lose. The box shows this as **Buffer**.

![Advice in Atziri rush mode](docs/mode-atziri.jpg)

### 2. Raw currency (post-nerf)

Collects loot bonuses. The fourth room of a kind gives half the bonus and the fifth a quarter, so aim for about 25 rooms and at most 3 of a kind. Loops are penalised, because players report that they speed up destabilisation.

## Atlas tree and master

**Alt+G** shows the order of all 36 points for the current mode. Take the green ones first and the orange ones last. In Atziri's Assets, choose Temple Currency.

![Tree in Atziri rush mode](docs/tree-atziri.jpg)

![Tree in raw currency mode](docs/tree-raw.jpg)

## Temple level 81

The overlay shows a reminder in step 2 of Atziri rush, and the full list under **Alt+G**:

1. Collect crystals only on maps of area level 80 or higher: T15 irradiated or T16. A plain T15 is level 79.
2. Spend older crystals first, down to 0, so that crystals from lower maps don't mix in.
3. Take Training and Preparation on the temple tree. It gives +1 temple area level.
4. Enter from the Vaal Ruins on the Atlas, with the map device. Don't use the portal inside a map or the waypoint.
5. Check the monster level once you are inside. If it shows 80, use crystals from level 81 maps (T16 irradiated).

GGG confirms only that the temple level [comes from the areas where you collected the crystals](https://www.pathofexile.com/forum/view-thread/3931686), and that Training and Preparation adds 1. The rest comes from [player](https://www.pathofexile.com/forum/view-thread/3955373) [reports](https://www.pathofexile.com/forum/view-thread/3962552), mostly from before patch 0.5.4b, which [fixed temples created at the wrong level](https://www.pathofexile.com/forum/view-thread/3980516). Those reports don't fully agree, so this list doesn't guarantee 81. No source confirms that lineage gems need level 81.

## Medallions

The program reads the medallions in the panel on the right. The label says what to do. A letter (A, B, C) marks the room to use the medallion on.

![Advice for medallions](docs/medallions.jpg)

| Medallion | In-game effect | Advice |
| --- | --- | --- |
| Uromoti | Adds the room shown on it | Gets a number like a card when it clearly helps |
| Juatalotli | Prevents the next destabilisation of a room. Doesn't work on Royal Access | Mode 1: the tile at Atziri's door, right before you run the temple for a boss. Mode 2: Spymaster, then Commander or Legion |
| Quipolatl | +1 room tier, does not stack | Mode 2: the room that gains the most |
| Puhuarte | Rerolls the room cards, except restricted ones | When no card helps |
| Hayoxi | Rerolls a restricted room | Mode 2: Tablet Vault or Jiquani's Vault |
| Estazunti | One more restricted card after the Architect | Right after the Architect dies |
| Zantipi | +1 random waystone modifier on the temple | Mode 2 only |
| Xopec | +6 crystal capacity, up to 60 | When your cap is below 60 |
| Azcapa | +1 medallion capacity, up to 6 | When your cap is below 6 |

## Limitations

- Don't cover the board with the mouse or a tooltip. The program sees covered tiles as empty.
- The Sacrifice Room card isn't a room to place. It destroys a room and upgrades the Sacrificial Chamber. In Atziri rush the overlay always skips it. In raw currency it marks a room with **S** only when losing that room costs less than the upgrade gives. Which rooms the game accepts is not confirmed, so check the highlighted tiles after you click the card.
- It doesn't read the roman numerals for room tiers. It works tiers out from the connected rooms.
- It doesn't read your crystal and medallion caps. Check them yourself before you use Xopec or Azcapa.
- The bonus weights in mode 2 are assumptions, not GGG data.
- What joins is read from the screen: the golden wall between two tiles means they don't join. For tiles that aren't placed yet, the overlay uses these rules. *Seen* means checked on game screenshots, *data* means taken from the room upgrade lists and planners.
  - Two paths join when both have an opening on the shared side (seen).
  - A path joins any room next to it (seen).
  - The Architect's chamber and Royal Access join any room next to them (seen). The other reward vaults follow the same rule (data).
  - Garrison joins Commander, Armoury (seen), Spymaster and Synthflesh (data).
  - Legion Barracks joins Spymaster (seen) and Armoury (data). Transcendent Barracks joins Synthflesh (seen) and Commander (data).
  - Smithy joins Armoury and Golem Works (seen). Alchemy Lab joins Armoury and Thaumaturge (data).
  - Synthflesh joins Flesh Surgeon (data). Thaumaturge, Sacrificial, Corruption and Generator join each other, except Generator with Corruption (data).
  - A Dynamo goes only next to an open side of a path (seen). The Sealed Vault is treated the same way (assumption). Armoury and Smithy also fit at a closed side (seen), and so do other rooms in the plan (assumption).
  - Sealed Vault joins only paths, the Architect and reward rooms (Royal Access seen, the rest data).
- The destabilisation numbers are estimates from players and planners. GGG doesn't publish them.
- Some special rooms, such as the Extraction Chamber, have no icon in the program, and the game draws some rooms without any icon. It treats them as rooms that join only paths and other special rooms.
- The console doesn't show the temple level, so the program can't read it. See [Temple level 81](#temple-level-81).
- HDR or exclusive fullscreen may give a black picture and no reading.
- Room and tree images belong to Grinding Gear Games. This project is not affiliated with them.

## Troubleshooting

| Problem | Fix |
| --- | --- |
| "Temple Console not found" | Open the console, use Windowed Fullscreen, and turn HDR off. |
| A hotkey does nothing | Another program may have taken it. Use the tray icon menu. |
| Wrong card or tile | Move the mouse off the board and press F. If that doesn't help, take a full-screen screenshot and open an issue. |
| The update fails | Move the program to a folder you can write to, such as Desktop, or download the file again. |
| "Temple Overlay is already running" | It is in the system tray. Exit it there before you start a new version. |

## Building from source

Download the repository and run `build.bat`. It uses the C# compiler that ships with Windows and creates `Poe2TempleOverlay.exe`.

## Testing the reader on a screenshot

```
mcs -langversion:5 -r:System.Drawing.dll -out:test.exe src/Assets.cs src/Vision.cs src/Rules.cs src/Ways.cs src/Planner.cs src/TreePlan.cs test/Test.cs
mono test.exe icons screenshot.png
```
