using System;
using Dalamud.Game.Inventory;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Excel.Sheets;

namespace RelicTracker;

/// <summary>Collects relics and materials from game memory. It never sends anything to the game server.</summary>
public sealed class GameReader(RelicData data, IPlayerState player, IGameInventory inventory, IUnlockState unlocks, IDataManager excel)
{
    private static readonly GameInventoryType[] Containers =
    [
        GameInventoryType.Inventory1, GameInventoryType.Inventory2, GameInventoryType.Inventory3, GameInventoryType.Inventory4,
        GameInventoryType.EquippedItems, GameInventoryType.ArmoryMainHand,
    ];

    /// <summary>Must run on the framework thread. Returns null when no character is loaded.</summary>
    public Snapshot? Read()
    {
        if (!player.IsLoaded || player.HomeWorld.ValueNullable is not { } world) return null;
        var snapshot = new Snapshot { Character = $"{player.CharacterName}@{world.Name.ExtractText()}" };
        foreach (var material in data.Materials) snapshot.Materials[material] = 0;

        foreach (var container in Containers)
        foreach (var item in inventory.GetInventoryItems(container))
            Add(snapshot, item.ItemId, item.Quantity);

        ReadItemFinder(snapshot);

        if (unlocks.IsAchievementListLoaded)
        {
            snapshot.Sources.Achievements = true;
            var sheet = excel.GetExcelSheet<Achievement>();
            foreach (var id in data.Achievements)
                if (sheet.GetRowOrDefault(id) is { } row && unlocks.IsAchievementComplete(row))
                    snapshot.Achievements.Add(id);
        }

        return snapshot;
    }

    /// <summary>Reads the cache behind the game's own item search, which remembers places that are not open now.</summary>
    private unsafe void ReadItemFinder(Snapshot snapshot)
    {
        var finder = ItemFinderModule.Instance();
        if (finder == null) return;

        if (finder->IsSaddleBagCached)
        {
            snapshot.Sources.Saddlebag = true;
            AddAll(snapshot, finder->SaddleBagItemIds, finder->SaddleBagItemCount);
            AddAll(snapshot, finder->PremiumSaddleBagItemIds, finder->PremiumSaddleBagItemCount);
        }

        if (finder->IsGlamourDresserCached)
        {
            snapshot.Sources.Dresser = true;
            foreach (var id in finder->GlamourDresserItemIds) Add(snapshot, id, 1);
        }

        foreach (var (_, pointer) in finder->RetainerInventories)
        {
            var retainer = pointer.Value;
            if (retainer == null) continue;
            snapshot.Sources.Retainers++;
            AddAll(snapshot, retainer->ItemIds, retainer->ItemCount);
            foreach (var id in retainer->EquippedItemIds) Add(snapshot, id, 1);
        }
    }

    private void AddAll(Snapshot snapshot, ReadOnlySpan<uint> ids, ReadOnlySpan<ushort> counts)
    {
        for (var i = 0; i < ids.Length; i++) Add(snapshot, ids[i], counts[i]);
    }

    private void Add(Snapshot snapshot, uint itemId, int quantity)
    {
        // High quality and collectable items are offset by 1,000,000 and 500,000.
        var id = itemId % 500_000;
        if (data.Weapons.Contains(id)) snapshot.Weapons.Add(id);
        else if (data.Materials.Contains(id)) snapshot.Materials[id] += quantity;
    }
}
