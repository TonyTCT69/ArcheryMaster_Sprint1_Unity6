using System.Collections.Generic;

/// <summary>Clés françaises centralisées, prêtes pour une table Unity Localization.</summary>
public static class CharacterLocalization
{
    private static readonly Dictionary<string, string> French = new Dictionary<string, string>
    {
        { "character_evora_name", "Evora" },
        { "character_heline_name", "Héline" },
        { "character_kaelys_name", "Kaëlys" },
        { "character_gavron_name", "Gavron" },
        { "character_anthor_name", "Anthor" },
        { "character_future_bonus", "Bonus futur" },
        { "character_bonus_coming_soon", "À venir" },
        { "character_unlocked_at_rank", "Débloqué au rang {0}" },
        { "character_locked", "Verrouillé" },
        { "character_available", "Disponible" },
        { "character_selected", "Sélectionné" }
    };

    public static string GetFrench(string key)
    {
        string value;
        return French.TryGetValue(key, out value) ? value : key;
    }
}
