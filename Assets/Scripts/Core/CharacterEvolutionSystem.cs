using UnityEngine;

/// <summary>
/// Charge les apparences de Rowan et du catalogue actif.
/// </summary>
public static class CharacterEvolutionSystem
{
    public const int MinLevel = 1;
    public const int MaxLevel = 5;

    // Rowan utilise désormais une apparence unique définitive.
    // La version 5 est conservée comme visuel de référence car c'est la plus aboutie.
    private const int RowanFixedAppearanceLevel = 5;

    private static readonly int[] RankThresholds =
    {
        1,
        10,
        20,
        35,
        50
    };

    public static string GetCharacterName(int characterId)
    {
        switch (characterId)
        {
            case 1: return "EVORA";
            case 2: return "HÉLINE";
            case 3: return "KAËLYS";
            case 4: return "GAVRON";
            case 5: return "ANTHOR";
            case 6: return "STICKMAN";
            default: return "ROWAN";
        }
    }

    /// <summary>
    /// Indique si le personnage possède encore plusieurs apparences visuelles.
    /// Rowan n'évolue plus visuellement : sa progression cosmétique repose sur
    /// les arcs, les flèches et leurs effets.
    /// </summary>
    public static bool HasVisualEvolution(int characterId)
    {
        return false;
    }

    public static int GetEvolutionLevel(
        SaveData save,
        int characterId)
    {
        if (save == null)
            return MinLevel;

        int savedLevel = characterId == 1
            ? save.lyraEvolutionLevel
            : save.rowanEvolutionLevel;

        int rankLevel = GetLevelFromRank(save.playerRank);

        return Mathf.Clamp(
            Mathf.Max(savedLevel,rankLevel),
            MinLevel,
            MaxLevel
        );
    }

    public static int GetLevelFromRank(int rank)
    {
        int level = MinLevel;

        for (int i = 0; i < RankThresholds.Length; i++)
        {
            if (rank >= RankThresholds[i])
                level = i + 1;
        }

        return Mathf.Clamp(level,MinLevel,MaxLevel);
    }

    public static int GetNextRequiredRank(int currentLevel)
    {
        int nextIndex = Mathf.Clamp(currentLevel,0,MaxLevel - 1);

        if (currentLevel >= MaxLevel)
            return -1;

        return RankThresholds[nextIndex];
    }

    /// <summary>
    /// Charge d'abord un sprite d'évolution dédié. S'il n'existe pas encore,
    /// utilise automatiquement l'apparence actuelle du personnage.
    ///
    /// Nommage attendu pour les futurs visuels :
    /// Trois poses logiques sont utilisées :
    /// 0 = statique, 1 = tir/arc armée, 2 = relâché/recul.
    ///
    /// Compatibilité avec les sprites actuels à cinq images :
    /// pose 0 -> ancienne image 0
    /// pose 1 -> ancienne image 2
    /// pose 2 -> ancienne image 3
    /// </summary>
    public static Sprite LoadFrame(
        int characterId,
        int evolutionLevel,
        int frameIndex,
        float pixelsPerUnit)
    {
        if (characterId == 6)
        {
            int[] poseMap = { 0, 3, 6 };
            int pose = poseMap[Mathf.Clamp(frameIndex, 0, poseMap.Length - 1)];
            Texture2D stickman = Resources.Load<Texture2D>(
                "Textures/Characters/Roster/Gameplay/Stickman/stickman_pose_" + pose);
            return stickman == null ? null : Sprite.Create(
                stickman, new Rect(0f, 0f, stickman.width, stickman.height),
                new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        if (characterId >= 1 && characterId <= 5)
        {
            string[] rosterIds = { "", "evora", "heline", "kaelys", "gavron", "anthor" };
            string gameplayAsset = characterId == 1
                ? "evora_gameplay_dynamic"
                : rosterIds[characterId] + "_gameplay";
            Texture2D rosterTexture = Resources.Load<Texture2D>(
                "Textures/Characters/Roster/Gameplay/" + gameplayAsset);
            if (rosterTexture == null)
                return null;

            return Sprite.Create(
                rosterTexture,
                new Rect(0f, 0f, rosterTexture.width, rosterTexture.height),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);
        }

        string hero = "rowan";
        int safeEvolution = RowanFixedAppearanceLevel;

        int safePose = Mathf.Clamp(frameIndex,0,2);

        int assetFrame = safePose;

        string evolutionPath =
            "Textures/Characters/Evolutions/" +
            hero + "_evo_" + safeEvolution + "_" + assetFrame;

        Texture2D texture = Resources.Load<Texture2D>(evolutionPath);

        if (texture == null)
        {
            string fallbackPath =
                "Textures/Characters/Skins/archer_skin_" +
                "0_" + assetFrame;

            texture = Resources.Load<Texture2D>(fallbackPath);
        }

        if (texture == null)
            return null;

        return Sprite.Create(
            texture,
            new Rect(0f,0f,texture.width,texture.height),
            new Vector2(0.5f,0.5f),
            pixelsPerUnit,
            0,
            SpriteMeshType.FullRect
        );
    }
}
