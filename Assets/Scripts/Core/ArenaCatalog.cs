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
    public int displayOrder;
    public bool unlockedByDefault;

    public ArenaDefinition(string id, string displayName, string thumbnail,
        string background, int displayOrder, bool unlockedByDefault)
    {
        this.id = id;
        this.displayName = displayName;
        thumbnailResourcePath = thumbnail;
        gameplayBackgroundResourcePath = background;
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
            DefaultArenaId, "Forêt enchantée",
            "Textures/Environment/forest_background",
            "Textures/Environment/forest_background", 0, true)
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
        ArenaDefinition selected = save != null ? Find(save.selectedArenaId) : null;
        if (selected != null)
            return selected;
        ArenaDefinition fallback = Find(DefaultArenaId);
        if (save != null)
            save.selectedArenaId = fallback != null ? fallback.id : "";
        return fallback;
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
