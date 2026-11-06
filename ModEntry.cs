using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Monsters;

namespace RandomMonsterDrops
{
    internal sealed class ModEntry : Mod
    {
        public static IMonitor ModMonitor;
        public static List<string> AllItemIds = new List<string>();

        public override void Entry(IModHelper helper)
        {
            ModMonitor = this.Monitor;

            var harmony = new Harmony(this.ModManifest.UniqueID);
            harmony.PatchAll();

            // Build the item catalog when the day starts so all Content Patcher 
            // and modded items are guaranteed to be loaded and registered.
            helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        }

        private void OnDayStarted(object sender, DayStartedEventArgs e)
        {
            BuildItemCatalog();
        }

        public static void BuildItemCatalog()
        {
            AllItemIds.Clear();

            // Loop through every item category in the game (Objects, Weapons, Furniture, Hats, Modded, etc.)
            foreach (IItemDataDefinition itemType in ItemRegistry.ItemTypes)
            {
                foreach (string id in itemType.GetAllIds())
                {
                    ParsedItemData data = itemType.GetData(id);

                    // Skip broken/invalid error items
                    if (data != null && !data.IsErrorItem)
                    {
                        AllItemIds.Add(data.QualifiedItemId);
                    }
                }
            }

            ModMonitor.Log($"Item catalog built! Ready to randomize from {AllItemIds.Count} total vanilla and modded items.", LogLevel.Info);
        }
    }

    [HarmonyPatch(typeof(GameLocation), nameof(GameLocation.monsterDrop))]
    public class GameLocation_MonsterDrop_Patch
    {
        public static void Postfix(GameLocation __instance, Monster monster, int x, int y, Farmer who)
        {
            // Fallback in case a monster is killed before the catalog is populated
            if (ModEntry.AllItemIds.Count == 0)
            {
                ModEntry.BuildItemCatalog();
            }

            if (ModEntry.AllItemIds.Count == 0)
                return;

            // Pick a random QualifiedItemId from the master list
            int randomIndex = Game1.random.Next(ModEntry.AllItemIds.Count);
            string randomQualifiedId = ModEntry.AllItemIds[randomIndex];

            // Create a fresh instance of the item
            Item randomItem = ItemRegistry.Create(randomQualifiedId, 1);

            if (randomItem != null)
            {
                // Spawn the item physically in the world at the monster's death coordinates (x, y)
                Game1.createItemDebris(
                    item: randomItem,
                    pixelOrigin: new Vector2(x, y),
                    direction: Game1.random.Next(4),
                    location: __instance
                );

                ModEntry.ModMonitor.Log($"{monster.Name} dropped bonus random item: {randomItem.DisplayName} ({randomQualifiedId})", LogLevel.Debug);
            }
        }
    }
}