using System;
using UnityEngine;

[Serializable]
public sealed class GameplayLayoutSettings
{
    public const float RequiredCharacterScaleMultiplier = 1.5f;

    [SerializeField]
    private float shooterScaleMultiplier = RequiredCharacterScaleMultiplier;

    [SerializeField]
    private float victimScaleMultiplier = RequiredCharacterScaleMultiplier;

    [SerializeField, Min(0f)]
    private float shooterScreenMargin = 0.72f;

    [SerializeField, Min(0f)]
    private float victimScreenMargin = 0.72f;

    [SerializeField, Min(0f)]
    private float targetVerticalGap = 0.002f;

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

    public float ShooterScaleMultiplier => shooterScaleMultiplier;
    public float VictimScaleMultiplier => victimScaleMultiplier;
    public float ShooterScreenMargin => shooterScreenMargin;
    public float VictimScreenMargin => victimScreenMargin;
    public float TargetVerticalGap => targetVerticalGap;
    public Vector2 FirePointOffset => firePointOffset;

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
