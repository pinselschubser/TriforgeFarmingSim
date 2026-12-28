# Farming Sim (a Triforge mod)

Grow crops in the holes you dig.

## Playing
1. Rescue Zelda, then talk to the farmer in front of the house in the West Woods. He gives you the golden farm
   shovel, the seed pouches and three radish seeds.
2. On Uncle's estate, west of Link's house, dig soft ground with the farm shovel. It works nowhere else, and the
   game's own shovel does not work there.
3. In the item menu, go to the second page and choose your seeds. The number is how many you have.
4. Face the hole and use them.
5. A ripe crop is solid. Face it and press A to pull it up and collect harvest coins.
6. Dig a hole again to fill it in. A crop growing there is lost.
7. Buy more seeds from the farmer with rupees: radish 5, carrot 15, pumpkin 30.

| Crop | Days | Harvest coins |
|---|---|---|
| Radish | 2 | 10 |
| Carrot | 4 | 30 |
| Pumpkin | 6 | 60 |

Days come from the **Living World** mod.
Dug holes and crops are kept when you save the game.

## Map changes
Uncle's estate and the West Woods are rebuilt as farm land, the West Woods connects to Kakariko and the smithy,
and there are small changes around Link's house and Hyrule Castle. These areas have no enemies.

## Building (Windows, .NET 9 SDK)
You need Triforge installed and started once with your own ROM.
1. Run `dotnet build`. The first time, a window asks for the folder holding `Triforge.exe`.
2. Copy the Living World `.tfmod` file (or its installed folder) into `.triforge\Mods`.
3. Run `dotnet run` to play-test.
4. Run `dotnet publish -p:PublishProfile=Triforge` to make the `.tfmod` in `.triforge\Packages`.

## Status
Version 0.6.2, built for Triforge 1.0.5. Play-tested while in development.
