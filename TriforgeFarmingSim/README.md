# Farming Sim (a Triforge mod)

Grow crops in the holes you dig.

## Playing
1. Rescue Zelda, then talk to the man outside Link's house. He gives you the shovel.
2. Get magic powder (take the mushroom to the witch).
3. Dig soft ground with the shovel.
4. Face the hole and use the powder to sow a random crop. It costs no magic.
5. When the crop is ripe, face it and press A.
6. Dig a hole again to fill it in. A crop growing there is lost.

| Crop | Days | Rupees |
|---|---|---|
| Radish | 2 | 10 |
| Carrot | 4 | 30 |
| Pumpkin | 6 | 60 |

Days come from the **Living World** mod. **Keep the Shovel** is also required.
Dug holes and crops are kept when you save the game.

## Building (Windows, .NET 9 SDK)
You need Triforge installed and started once with your own ROM.
1. Run `dotnet build`. The first time, a window asks for the folder holding `Triforge.exe`.
2. Copy the Living World and Keep the Shovel `.tfmod` files (or installed folders) into `.triforge\Mods`.
3. Run `dotnet run` to play-test.
4. Run `dotnet publish -p:PublishProfile=Triforge` to make the `.tfmod` in `.triforge\Packages`.

## Status
Compiles against Triforge 1.0.5. Not yet play-tested.
