# Making a level in Google Sheets

Every cell is one tile. The colour says what it is, and the text says who it belongs to.

| Cell colour | Text | Meaning |
|---|---|---|
| White or none | | Floor |
| Black | | Wall |
| Green | `Hikaru` or `Kage` | Where that brother starts |
| Red | `E1` or `E1:scout` | Where enemy E1 starts, and its type |
| Yellow | `E1_1`, `E1_2`, … | E1's patrol points, in order |

- Use the pure colours from the top rows of the Google palette. The import tells you about any colour it doesn't know.
- With only one green cell, the other brother starts on the closest free tile.
- The enemy types are the ones in `Enemy Catalog`: `guard`, `scout`, `monk`, `rider` and `wallguard`, and the bosses `bishop`, `knight`, `rook`, `queen` and `king`. An enemy with no type keeps the one it has in the level file. A new one becomes a guard.

## Importing

1. Share the sheet as "Anyone with the link can view". No key is needed.
2. Select the level file in `Assets/Dev/ScriptableObject/Level` and press **Import from Google Sheet**.
   `Tools > Shinobi > Import Level From Sheet` does the same for the level in the open scene.
3. If the sheet has a mistake, the message names the cell, and the level file stays as it was.

For a new level, use `Create > ScriptableObject > Level > Definition`, paste the sheet's link and the tab name, then import. To play it, set it on the **Level Loader** object in the scene.

The game reads only the level file, so it never contacts Google while running.
