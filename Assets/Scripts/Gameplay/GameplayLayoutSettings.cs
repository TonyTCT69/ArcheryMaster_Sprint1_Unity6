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
    private float shooterScreenMargin = 0.42f;

    [SerializeField, Min(0f)]
    private float victimScreenMargin = 0.42f;

    [SerializeField, Min(0f)]
    private float targetVerticalGap = 0.002f;

    public float ShooterScaleMultiplier => shooterScaleMultiplier;
    public float VictimScaleMultiplier => victimScaleMultiplier;
    public float ShooterScreenMargin => shooterScreenMargin;
    public float VictimScreenMargin => victimScreenMargin;
    public float TargetVerticalGap => targetVerticalGap;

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
