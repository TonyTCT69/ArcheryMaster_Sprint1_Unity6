using System;
using UnityEngine;

[Serializable]
public sealed class GameplayLayoutSettings
{
    [Serializable]
    public sealed class CharacterWeaponVisualProfile
    {
        public Vector2 idleWeaponOffset;
        public float idleWeaponRotation;
        public Vector2 aimingWeaponOffset;
        public float aimingWeaponRotation;
        public Vector2 loadedArrowOffset;
        public Vector2 muzzleOffset;
        public Vector2 aimBodyOffset;
        public float aimBodyRotation;
        public Vector2 recoilWeaponOffset;
        public Vector2 recoilBodyOffset;
        public float recoilWeaponRotation;
        public float recoilBodyRotation;
        public Vector2 reloadWeaponOffset;
        public float reloadWeaponRotation;
        public float aimDuration;
        public float fireAnticipationDuration;
        public float recoilDuration;
        public float recoverDuration;
        public float reloadDuration;
        public float returnToIdleDuration;
        public int weaponSortingOrder;
        public int arrowSortingOrder;
    }

    public const float RequiredCharacterScaleMultiplier = 1.5f;
    public const float RequiredBowScaleMultiplier = 1.3f;
    public const float CharacterVisualReduction = 0.8f;
    public const float CentimeterInWorldUnits = 0.01f;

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
        new Vector2(0.93f, 1.04f), // Anthor
        new Vector2(1.05f, 1.02f)  // Stickman (Rowan anchors)
    };

    [SerializeField]
    private Vector2 firePointOffset = new Vector2(0.62f, 0.08f);

    [SerializeField]
    private Vector2 shooterFootViewport = new Vector2(0.338088f, 0.184151f);

    [SerializeField]
    private Vector2 targetContactViewport = new Vector2(0.857298f, 0.460233f);

    [SerializeField]
    private Vector2 weaponSpawnViewport = new Vector2(0.357729f, 0.413001f);

    [SerializeField]
    private Vector2 evoraWeaponSpawnViewport = new Vector2(0.386f, 0.354f);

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
        new Vector2(0.3111f, -0.5222f), // Anthor
        new Vector2(0.2861f, -0.6056f)  // Stickman (Rowan feet anchor)
    };

    [SerializeField]
    private CharacterWeaponVisualProfile evoraWeaponVisual = new CharacterWeaponVisualProfile
    {
        idleWeaponOffset = new Vector2(-0.035f, -0.20f),
        idleWeaponRotation = -8.5f,
        aimingWeaponOffset = new Vector2(0.015f, -0.085f),
        aimingWeaponRotation = -7.5f,
        // The arrow centre lies on Evora's rail. All arrow sprites point along
        // local +X; the spawn offset reaches the centre of their visible tip.
        loadedArrowOffset = new Vector2(0.0245f, 0.0509f),
        muzzleOffset = new Vector2(0.6755f, -0.0059f),
        aimBodyOffset = new Vector2(0.025f, -0.01f),
        aimBodyRotation = -0.8f,
        recoilWeaponOffset = new Vector2(-0.075f, -0.012f),
        recoilBodyOffset = new Vector2(-0.035f, -0.008f),
        recoilWeaponRotation = -2.2f,
        recoilBodyRotation = 1.2f,
        reloadWeaponOffset = new Vector2(-0.08f, -0.18f),
        reloadWeaponRotation = -10f,
        aimDuration = 0.14f,
        fireAnticipationDuration = 0.055f,
        recoilDuration = 0.09f,
        recoverDuration = 0.22f,
        reloadDuration = 0.38f,
        returnToIdleDuration = 0.18f,
        weaponSortingOrder = 9,
        arrowSortingOrder = 10
    };

    [SerializeField]
    private CharacterWeaponVisualProfile rowanWeaponVisual = new CharacterWeaponVisualProfile
    {
        idleWeaponOffset = Vector2.zero,
        idleWeaponRotation = 0f,
        aimingWeaponOffset = new Vector2(0.018f, 0.012f),
        aimingWeaponRotation = -1.5f,
        loadedArrowOffset = new Vector2(0f, 0.0615f),
        muzzleOffset = new Vector2(0.62f, 0f),
        aimBodyOffset = Vector2.zero,
        aimBodyRotation = 0f,
        recoilWeaponOffset = new Vector2(-0.045f, -0.006f),
        recoilBodyOffset = new Vector2(-0.012f, 0f),
        recoilWeaponRotation = -1.8f,
        recoilBodyRotation = 0.35f,
        reloadWeaponOffset = new Vector2(-0.028f, -0.018f),
        reloadWeaponRotation = -2.5f,
        aimDuration = 0.14f,
        fireAnticipationDuration = 0.055f,
        recoilDuration = 0.09f,
        recoverDuration = 0.12f,
        reloadDuration = 0.14f,
        returnToIdleDuration = 0.14f,
        weaponSortingOrder = 8,
        arrowSortingOrder = 9
    };

    public float ShooterScaleMultiplier => shooterScaleMultiplier;
    public float VictimScaleMultiplier => victimScaleMultiplier;
    public float ShooterScreenMargin => shooterScreenMargin;
    public float VictimScreenMargin => victimScreenMargin;
    public float TargetVerticalGap => targetVerticalGap;
    public Vector2 FirePointOffset => firePointOffset;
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

    public Vector2 GetWeaponSpawnViewport(int characterId)
    {
        return characterId == 1
            ? evoraWeaponSpawnViewport
            : weaponSpawnViewport;
    }

    public CharacterWeaponVisualProfile GetWeaponVisualProfile(int characterId)
    {
        if (characterId == 0 || characterId == 6)
            return rowanWeaponVisual;
        return characterId == 1 ? evoraWeaponVisual : null;
    }

    public Vector3 GetBowScale(Vector3 referenceScale)
    {
        return referenceScale * RequiredBowScaleMultiplier;
    }

    public static float ScaleFromFixedBaseline(
        float value,
        float baseline,
        float scale)
    {
        return baseline + (value - baseline) * scale;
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
