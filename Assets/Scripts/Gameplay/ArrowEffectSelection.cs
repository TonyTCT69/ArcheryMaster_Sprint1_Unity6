using UnityEngine;

public enum EquippedArrowEffect
{
    Spark = 0,
    Ice = 1,
    Poison = 2,
    Fire = 3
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

            int selected =
                save != null
                ? save.selectedEffect
                : 0;

            return
                (EquippedArrowEffect)
                Mathf.Clamp(
                    selected,
                    0,
                    3
                );
        }
    }

    public static Color GetColor()
    {
        switch (Current)
        {
            case EquippedArrowEffect.Ice:
                return new Color(0.38f,0.86f,1f);

            case EquippedArrowEffect.Poison:
                return new Color(0.36f,1f,0.24f);

            case EquippedArrowEffect.Fire:
                return new Color(1f,0.24f,0.04f);

            default:
                return new Color(1f,0.92f,0.45f);
        }
    }
}
