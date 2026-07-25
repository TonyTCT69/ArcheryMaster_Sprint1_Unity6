using System;
using UnityEngine;

[Serializable]
public sealed class GameplayLayoutSettings
{
    public const float RequiredCharacterScaleMultiplier = 1.5f;
    public const float RequiredCrossbowScaleMultiplier = 1.3f;

    // Identifiant du personnage Evora dans la Collection.
    public const int EvoraCharacterId = 1;

    [SerializeField]
    private float shooterScaleMultiplier = RequiredCharacterScaleMultiplier;

    [SerializeField]
    private float victimScaleMultiplier = RequiredCharacterScaleMultiplier;

    [SerializeField, Min(0f)]
    private float shooterScreenMargin = 0.72f;

    [SerializeField, Min(0f)]
    private float victimScreenMargin = 0.72f;

    [SerializeField]
    private float targetVerticalGap = -0.4124f;

    [SerializeField]
    private Vector2[] weaponOffsets =
    {
        new Vector2(1.05f, 1.02f), // Rowan
        new Vector2(0.93f, 1.05f), // Evora
        new Vector2(0.93f, 1.03f), // Heline
        new Vector2(0.93f, 1.02f), // Kaelys
        new Vector2(0.93f, 1.05f), // Gavron
        new Vector2(0.93f, 1.04f)  // Anthor
    };

    [SerializeField]
    private Vector2 firePointOffset = new Vector2(0.62f, 0.08f);

    // Décalage local du carreau tenu avant le tir, appliqué uniquement à
    // Evora afin que le carreau repose dans le rail central de son arbalète.
    [SerializeField]
    private Vector2 evoraLoadedBoltLocalPosition = new Vector2(0.06f, -0.045f);

    [SerializeField]
    private float evoraLoadedBoltLocalRotation;

    [SerializeField]
    private Vector2 shooterFootViewport = new Vector2(0.338088f, 0.184151f);

    [SerializeField]
    private Vector2 targetContactViewport = new Vector2(0.857298f, 0.460233f);

    [SerializeField]
    private Vector2 weaponSpawnViewport = new Vector2(0.357729f, 0.413001f);

    [SerializeField]
    private Vector2 victimFootViewport = new Vector2(0.744500f, 0.148028f);

    [SerializeField]
    private Vector2 victimFootLocalAnchor = new Vector2(0.1778f, -0.6861f);

    [SerializeField]
    private Vector2[] frontFootLocalAnchors =
    {
        new Vector2(0.2861f, -0.6056f), // Rowan
        new Vector2(0.3083f, -0.5417f), // Evora
        new Vector2(0.3167f, -0.5806f), // Heline
        new Vector2(0.3333f, -0.5528f), // Kaelys
        new Vector2(0.3028f, -0.5806f), // Gavron
        new Vector2(0.3111f, -0.5222f)  // Anthor
    };

    public float ShooterScaleMultiplier => shooterScaleMultiplier;
    public float VictimScaleMultiplier => victimScaleMultiplier;
    public float ShooterScreenMargin => shooterScreenMargin;
    public float VictimScreenMargin => victimScreenMargin;
    public float TargetVerticalGap => targetVerticalGap;
    public Vector2 FirePointOffset => firePointOffset;
    public Vector2 EvoraLoadedBoltLocalPosition => evoraLoadedBoltLocalPosition;
    public float EvoraLoadedBoltLocalRotation => evoraLoadedBoltLocalRotation;
    public Vector2 ShooterFootViewport => shooterFootViewport;
    public Vector2 TargetContactViewport => targetContactViewport;
    public Vector2 WeaponSpawnViewport => weaponSpawnViewport;
    public Vector2 VictimFootViewport => victimFootViewport;
    public Vector2 VictimFootLocalAnchor => victimFootLocalAnchor;

    public Vector2 GetFrontFootLocalAnchor(int characterId)
    {
        if (frontFootLocalAnchors == null || frontFootLocalAnchors.Length == 0)
            return Vector2.zero;

        return frontFootLocalAnchors[
            Mathf.Clamp(characterId, 0, frontFootLocalAnchors.Length - 1)];
    }

    public static float AlignRootX(
        float rootX,
        float currentAnchorX,
        float desiredAnchorX)
    {
        return rootX + desiredAnchorX - currentAnchorX;
    }

    public Vector2 GetLoadedBoltLocalPosition(int characterId)
    {
        return characterId == EvoraCharacterId
            ? evoraLoadedBoltLocalPosition
            : Vector2.zero;
    }

    public float GetLoadedBoltLocalRotation(int characterId)
    {
        return characterId == EvoraCharacterId
            ? evoraLoadedBoltLocalRotation
            : 0f;
    }

    public Vector2 GetWeaponOffset(int characterId)
    {
        if (weaponOffsets == null || weaponOffsets.Length == 0)
            return Vector2.zero;

        return weaponOffsets[Mathf.Clamp(characterId, 0, weaponOffsets.Length - 1)];
    }

    public Vector3 GetShooterScale(Vector3 referenceScale)
    {
        return referenceScale * shooterScaleMultiplier;
    }

    public Vector3 GetVictimScale(Vector3 referenceScale)
    {
        return referenceScale * victimScaleMultiplier;
    }

    public Vector3 GetCrossbowScale(Vector3 referenceScale)
    {
        return referenceScale * RequiredCrossbowScaleMultiplier;
    }

    public static Vector2 GetSafeWorldHorizontalRange(Camera camera, Rect safeArea)
    {
        if (camera == null)
            return Vector2.zero;

        float screenWidth = Mathf.Max(1f, Screen.width);
        float leftViewport = Mathf.Clamp01(safeArea.xMin / screenWidth);
        float rightViewport = Mathf.Clamp01(safeArea.xMax / screenWidth);
        float halfWidth = camera.orthographicSize * camera.aspect;
        float cameraX = camera.transform.position.x;

        return new Vector2(
            cameraX + Mathf.Lerp(-halfWidth, halfWidth, leftViewport),
            cameraX + Mathf.Lerp(-halfWidth, halfWidth, rightViewport));
    }

    public static float PlaceLeft(float safeWorldLeft, float margin, Bounds bounds)
    {
        return safeWorldLeft + margin + (bounds.center.x - bounds.min.x);
    }

    public static float PlaceRight(float safeWorldRight, float margin, Bounds bounds)
    {
        return safeWorldRight - margin - (bounds.max.x - bounds.center.x);
    }
}
