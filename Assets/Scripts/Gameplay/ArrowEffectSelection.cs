using UnityEngine;

public enum EquippedArrowEffect
{
    Standard = 0,
    Phoenix = 1,
    Royal = 2,
    Hunting = 3,
    DragonScale = 4,
    Divine = 5,
    Ice = 6
}

public static class ArrowEffectSelection
{
    public static EquippedArrowEffect Current
    {
        get
        {
            SaveData save =
                GameManager.Instance != null
                ? GameManager.Instance.Save
                : SaveSystem.Load();

            int selected = save != null ? save.selectedEffect : 0;
            if (save != null && save.selectedProjectileSkinId == "arrow_ice_rare")
                return EquippedArrowEffect.Ice;
            if (save != null &&
                save.selectedProjectileId == EvolvingEquipmentFamilies.ArrowFamilyId)
            {
                EvolvingEquipmentFamily family = EvolvingEquipmentFamilies.Arrow;
                for (int i = 0; i < family.Tiers.Count; i++)
                    if (family.Tiers[i].Id == save.selectedArrowId)
                        selected = i;
            }
            if (save != null &&
                ArrowEvolutionSystem.IsEvolutionProgression(
                    save.selectedProjectileSkinId))
            {
                EquipmentSkinDefinition visual =
                    ArrowEvolutionSystem.GetVisualSkin(
                        save, save.selectedProjectileSkinId);
                if (visual != null && visual.LegacyId >= 0)
                    selected = visual.LegacyId;
            }

            return
                (EquippedArrowEffect)
                Mathf.Clamp(
                    selected,
                    0,
                    6
                );
        }
    }

    public static Color GetColor()
    {
        switch (Current)
        {
            case EquippedArrowEffect.Phoenix:
                return new Color(1f,0.30f,0.055f);

            case EquippedArrowEffect.Royal:
                return new Color(1f,0.72f,0.18f);

            case EquippedArrowEffect.Hunting:
                return new Color(0.34f,0.48f,0.20f);

            case EquippedArrowEffect.DragonScale:
                return new Color(0.64f,0.18f,0.08f);

            case EquippedArrowEffect.Divine:
                return new Color(1f,0.93f,0.68f);
            case EquippedArrowEffect.Ice:
                return new Color(0.42f,0.88f,1f);

            default:
                return new Color(0.72f,0.76f,0.78f);
        }
    }

    public static float GetTrailDuration()
    {
        switch (Current)
        {
            case EquippedArrowEffect.Hunting: return 0.12f;
            case EquippedArrowEffect.Royal: return 0.20f;
            case EquippedArrowEffect.Phoenix: return 0.30f;
            case EquippedArrowEffect.DragonScale: return 0.18f;
            case EquippedArrowEffect.Divine: return 0.34f;
            case EquippedArrowEffect.Ice: return 0.24f;
            default: return 0.10f;
        }
    }

    public static float GetTrailStartWidth()
    {
        switch (Current)
        {
            case EquippedArrowEffect.Hunting: return 0.035f;
            case EquippedArrowEffect.Royal: return 0.055f;
            case EquippedArrowEffect.Phoenix: return 0.085f;
            case EquippedArrowEffect.DragonScale: return 0.070f;
            case EquippedArrowEffect.Divine: return 0.095f;
            case EquippedArrowEffect.Ice: return 0.060f;
            default: return 0.025f;
        }
    }
}
