using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ArenaDefinition
{
    public string id;
    public string displayName;
    public string thumbnailResourcePath;
    public string gameplayBackgroundResourcePath;
    public string optionalForegroundResourcePath;
    public int displayOrder;
    public bool unlockedByDefault;

    public ArenaDefinition(string id, string displayName, string thumbnail,
        string background, string foreground, int displayOrder, bool unlockedByDefault)
    {
        this.id = id;
        this.displayName = displayName;
        thumbnailResourcePath = thumbnail;
        gameplayBackgroundResourcePath = background;
        optionalForegroundResourcePath = foreground;
        this.displayOrder = displayOrder;
        this.unlockedByDefault = unlockedByDefault;
    }
}

public static class ArenaCatalog
{
    public const string DefaultArenaId = "forest";

    private static readonly ArenaDefinition[] Definitions =
    {
        new ArenaDefinition(
            DefaultArenaId, "Forêt",
            "Textures/Environment/Previews/arena_forest_preview",
            "Textures/Environment/forest_background", "", 0, true),
        new ArenaDefinition("tropical", "Île tropicale",
            "Textures/Environment/Previews/arena_tropical_preview",
            "Textures/Environment/arena_tropical", "", 1, true),
        new ArenaDefinition("colosseum", "Colisée",
            "Textures/Environment/Previews/arena_colosseum_preview",
            "Textures/Environment/arena_colosseum", "", 2, true),
        new ArenaDefinition("knightly", "Cour royale",
            "Textures/Environment/Previews/arena_knightly_preview",
            "Textures/Environment/arena_knightly", "", 3, true),
        new ArenaDefinition("halloween", "Nuit d’Halloween",
            "Textures/Environment/Previews/arena_halloween_preview",
            "Textures/Environment/arena_halloween", "", 4, true),
        new ArenaDefinition("christmas", "Forêt de Noël",
            "Textures/Environment/Previews/arena_christmas_preview",
            "Textures/Environment/arena_christmas", "", 5, true)
    };

    public static IReadOnlyList<ArenaDefinition> GetOrderedDefinitions()
    {
        List<ArenaDefinition> result = new List<ArenaDefinition>(Definitions);
        result.Sort((left, right) =>
        {
            int order = left.displayOrder.CompareTo(right.displayOrder);
            return order != 0 ? order : string.CompareOrdinal(left.id, right.id);
        });
        return result;
    }

    public static ArenaDefinition Find(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;
        for (int i = 0; i < Definitions.Length; i++)
            if (string.Equals(Definitions[i].id, id, StringComparison.Ordinal))
                return Definitions[i];
        return null;
    }

    public static ArenaDefinition ResolveAndRepair(SaveData save)
    {
        ArenaDefinition selected = save != null ? Find(save.equippedArenaId) : null;
        if (selected != null)
            return selected;
        ArenaDefinition fallback = Find(DefaultArenaId);
        if (save != null)
        {
            save.equippedArenaId = fallback != null ? fallback.id : "";
            save.selectedArenaId = save.equippedArenaId;
        }
        return fallback;
    }

    public static bool EquipArena(SaveData save, string arenaId, bool persist = true)
    {
        ArenaDefinition arena = Find(arenaId);
        if (save == null || arena == null || !arena.unlockedByDefault)
            return false;
        save.equippedArenaId = arena.id;
        save.selectedArenaId = arena.id;
        if (persist)
            SaveSystem.Save(save);
        return true;
    }

    public static bool Validate(bool logWarnings = true)
    {
        bool valid = true;
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        HashSet<int> orders = new HashSet<int>();
        for (int i = 0; i < Definitions.Length; i++)
        {
            ArenaDefinition arena = Definitions[i];
            bool complete = arena != null &&
                !string.IsNullOrWhiteSpace(arena.id) &&
                !string.IsNullOrWhiteSpace(arena.thumbnailResourcePath) &&
                !string.IsNullOrWhiteSpace(arena.gameplayBackgroundResourcePath);
            if (!complete || !ids.Add(arena != null ? arena.id : "") ||
                (arena != null && !orders.Add(arena.displayOrder)))
            {
                valid = false;
                if (logWarnings)
                    Debug.LogWarning("Définition d'arène absente, incomplète ou dupliquée.");
            }
        }
        return valid && Find(DefaultArenaId) != null;
    }
}
