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
                    if (!TryToPlaceMissingItem(missingMushroomItems))
                    {
#if DEBUG
                        ModContent.GetInstance<ReducedGrinding>().Logger.Debug($"Couldn't place Mushroom Chest!");
#endif
                        missingMushroomItems.RemoveAt(0); //Remove even if it failed, to prevent an unlikely infinite loop.
                    }
                }
            }

            private static bool TryToPlaceMissingItem(List<int> missingMushroomItems)
            {
                if (!FindValidChestLocation(out int chestIndex, out int posX, out int posY))
                {
                    return false;
                }
#if DEBUG
                ModContent.GetInstance<ReducedGrinding>().Logger.Debug($"Valid chest position found at {posX}, {posY}");
#endif
                return RollMissingItem(missingMushroomItems, chestIndex, posX, posY);
            }

            private static bool RollMissingItem(List<int> missingMushroomItems, int chestIndex, int posX, int posY)
            {
                for (int attempts = 0; attempts < 10000; attempts++)
                {
                    Chest chest = Main.chest[chestIndex];
                    bool placedItem = false;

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
                    return true;
                }

                return false;
            }

            private static bool FindValidChestLocation(out int chestIndex, out int posX, out int posY)
            {
                chestIndex = posX = posY = -1;
                for (int attempts = 0; attempts < (Main.maxTilesX * Main.maxTilesY); attempts++)
                {
                    posX = WorldGen.genRand.Next(1, Main.maxTilesX + 1);
                    posY = WorldGen.genRand.Next(2, Main.maxTilesY + 1);
                    Tile tileSafely = Framing.GetTileSafely(posX, posY);
                    if (!tileSafely.HasTile || tileSafely.TileType != TileID.MushroomGrass)
                    {
                        continue;
                    }

                    posX -= 1;
                    posY -= 2;
                    if (!WorldGen.AddBuriedChest(posX + 1, posY + 1, Style: 32))
                    {
                        continue;
                    }
                    for (; posY < Main.maxTilesY; posY++)
                    {
                        chestIndex = Chest.FindChest(posX, posY);
                        if (chestIndex != -1)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
        }
    }
}
