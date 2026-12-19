using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace ReducedGrinding.Common.ModSystems
{
    public partial class RGWorldGen
    {
        public class MissingShroomLootGen(string name, float loadWeight) : GenPass(name, loadWeight)
        {
            protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
            {
                progress.Message = ReducedGrinding.GetText("Misc.WorldGeneration.MissingShroomLoot");

                List<int> missingMushroomItems = [ItemID.ShroomMinecart, ItemID.MushroomHat];
                SearchChestsForMissingItems(missingMushroomItems, mushroomChest);

                while (missingMushroomItems.Count > 0)
                {
                    if (!TryToPlaceMushroomChest(missingMushroomItems))
                    {
#if DEBUG
                        ModContent.GetInstance<ReducedGrinding>().Logger.Debug($"Couldn't place Mushroom Chest!");
#endif
                        missingMushroomItems.RemoveAt(0); //Remove even if it failed, to prevent an unlikely infinite loop.
                    }
                }
            }

            private static bool TryToPlaceMushroomChest(List<int> missingMushroomItems)
            {
                bool placedItem = false;
                bool foundPositionForChest = false;
                int attempts = 0;
                int chestIndex = -1;
                int posX = -1;
                int posY = -1;

                while (!foundPositionForChest && attempts < Main.maxTilesX)
                {
                    attempts++;
                    int shroomGrassFindingAttempts = 0;
                    int mushroomTileX = -1;
                    int mushroomTileY = -1;
                    while (shroomGrassFindingAttempts < Main.maxTilesY)
                    {
                        mushroomTileX = WorldGen.genRand.Next(1, Main.maxTilesX + 1);
                        mushroomTileY = WorldGen.genRand.Next(2, Main.maxTilesY + 1);
                        Tile tileSafely = Framing.GetTileSafely(mushroomTileX, mushroomTileY);
                        if (tileSafely.HasTile && tileSafely.TileType == TileID.MushroomGrass)
                        {
                            posX = mushroomTileX - 1;
                            posY = mushroomTileY - 2;
                            break;
                        }
                        shroomGrassFindingAttempts++;
                    }
                    if (shroomGrassFindingAttempts == Main.maxTilesY)
                    {
                        continue;
                    }
                    if (!WorldGen.AddBuriedChest(posX + 1, posY + 1, Style: 32))
                    {
                        continue;
                    }
                    for (; posY < Main.maxTilesY; posY++)
                    {
                        chestIndex = Chest.FindChest(posX, posY);
                        if (chestIndex != -1)
                        {
                            break;
                        }
                    }
                    if (posY == Main.maxTilesY)
                    {
                        continue; //Possible if every tile in invalid all the way to the bottom edge of the world.
                    }

                    foundPositionForChest = true;
                    break;
                }

                if (!foundPositionForChest)
                {
                    return placedItem;
                }

#if DEBUG
                ModContent.GetInstance<ReducedGrinding>().Logger.Debug($"Valid chest position found at {posX}, {posY}");
#endif
                attempts = 0;
                while (!placedItem && attempts < 10000)
                {
                    attempts++;
                    Chest chest = Main.chest[chestIndex];

                    //In special world types, it's possible for a chest to generate with more than 1 missing item.
                    List<int> missingMushroomItemsCopy = [.. missingMushroomItems];
                    for (int i = 0; i < 40; i++)
                    {
                        foreach (int item in missingMushroomItemsCopy)
                        {
                            if (chest.item[i].type == item)
                            {
                                placedItem = true;
                                missingMushroomItems.Remove(item);
                            }
                        }
                        if (missingMushroomItems.Count == 0)
                        {
                            break;
                        }
                    }
                    if (!placedItem)
                    {
                        Chest.DestroyChestDirect(posX, posY, chestIndex);
                        Main.tile[posX, posY].ClearTile();
                        Main.tile[posX, posY + 1].ClearTile();
                        Main.tile[posX + 1, posY].ClearTile();
                        Main.tile[posX + 1, posY + 1].ClearTile();
                        WorldGen.AddBuriedChest(posX + 1, posY + 1, Style: 32);
                        chestIndex = Chest.FindChest(posX, posY);
                        continue;
                    }

#if DEBUG
                    ModContent.GetInstance<ReducedGrinding>().Logger.Debug($"Mushroom Chest placed at {posX}, {posY}");
#endif
                }
                return placedItem;
            }
        }
    }
}
