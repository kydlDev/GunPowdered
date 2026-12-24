# GunPowdered

Gather guano, water and sulfur, mill gunpowder, and build grenades, cannons, a musket, explosive arrows and dynamite.

## Make gunpowder

| Step | How |
|---|---|
| **Bat Guano** | Rare deposits in Troll Caves, Burial Chambers, mountain caves and Swamp bat caves; any pickaxe |
| **Water** | Fill a Bucket in any water, or let a Rain Barrel collect it when it rains |
| **Sulfur** | Sulfurous Mud in the swamp; Blobs, Oozers and some Writhans drop it |
| **Leaching Station** | Guano, water and wood become Saltpeter in one in-game day. Five extensions make it bigger and faster |
| **Powder Mill** | 3 Saltpeter, 1 Charcoal and 1 Sulfur become 5 Gunpowder in 10 minutes. Three extensions |

Both stations work by themselves while they are filled. Emptied deposits refill after 2 in-game days. Extensions count within 5 m of their station.

![Bat Guano](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/BatGuano.gif) ![Rain Barrel](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/RainBarrel.gif) ![Sulfurous Mud](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/SulfurousMud.gif) ![Leaching Station](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/LeachingStation.gif) ![Powder Mill](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/PowderMill.gif) ![Gunpowder](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/Gunpowder.gif)

## Weapons
- **Spiked Grenade:** hold the attack button to see where it lands, release to throw, block to cancel. It hurts creatures, buildings, trees and rocks and digs a hole.
- **Cannon:** build the stock, mount the cannon, load the ball at the muzzle and light the fuse with a Torch.
- **Iron Musket:** holds 5 cartridges, **R** reloads. Running lowers it to your side, which leaves your left hand free for a Torch or a Shield; click the **mouse wheel** to raise it again.
- **Explosive Arrow:** for any bow, bursts on impact.
- **Dynamite:** set it down, light it with a Torch and run. It breaks buildings, rocks, trees and ore within 4 m and leaves a crater.
- **Deep North Dynamite Pack** (after Fader): a 20 m blast that breaks even the frozen gammel trolls.
- **Mobile Cannon** (Ashlands): a field gun on wheels. Push it by the handle, set its height with the mouse wheel at the crank, load gunpowder and a Flametal Cannon Ball, and light it.
- **Asksvin Harness:** a saddled Asksvin tows the Mobile Cannon at full speed.

![Spiked Grenade](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/SpikedGrenade.gif) ![Cannon](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/Cannon.gif) ![Musket](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/Musket.gif) ![Explosive Arrow](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/ExplosiveArrow.gif) ![Dynamite](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/Dynamite.gif) ![Deep North Pack](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/DeepNorthPack.gif) ![Mobile Cannon](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/MobileCannon.gif) ![Asksvin Harness](https://raw.githubusercontent.com/kydlDev/GunPowdered/main/GunPowdered-Mod/images/AsksvinHarness.gif)

**Skills:** Explosives (shorter fuses), Muskets (faster reloading) and Cannons (faster loading, harder shots) rise as you use the weapons.

Recipes, damage, unlocks and tricks are in the FAQ on the mod page. All build pieces are in the hammer's **KY-Items** category.

## Settings
Press **F6** and pick GunPowdered, or edit `BepInEx/config/com.kydldev.GunPowdered.cfg`.

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | The whole mod |
| Enable Grenades, Cannons, Musket, Explosive Arrows, Dynamite | true | One switch per weapon type |
| Enable Guano, Water, Saltpeter, Sulfur, Gunpowder | true | One switch per resource |
| Reload Key, Aim Key | R, mouse wheel click | Musket keys |
| Reload Gamepad Button, Aim Gamepad Button | Use, SecondaryAttack | Musket buttons (not tested with a real controller yet) |
| Recipes | | Station, station level, amount and ingredients of every item and piece (admin only) |
| DebugLog / Enable | false | Detailed log lines for bug reports |

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Every player and the server need the mod and KydlCore, in exactly the same version.

## For mod makers
`GunPowderedApi` gives you the prefab names, the load and stats of the musket and a `ShotFired` event.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
