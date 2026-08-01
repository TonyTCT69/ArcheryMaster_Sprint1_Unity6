using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class ArrowVisualCalibration
{
    public string arrowId;
    public string gameplayResourcePath;
    public int firstVisibleX;
    public int lastVisibleX;
    public int firstVisibleY;
    public int lastVisibleY;
    public float visibleWidth;
    public float visibleHeight;
    public float visualScaleMultiplier = 1f;
    public Vector2 visualPositionOffset;
    public bool visuallyValidated;
}

[CreateAssetMenu(menuName = "Archery Master/Arrow Visual Settings")]
public sealed class ArrowVisualSettings : ScriptableObject
{
    public const string ResourcePath = "Configuration/ArrowVisualSettings";
    public string referenceArrowId = "arrow_ice_rare";
    public float referenceVisibleLength = 1f;
    public float referenceVisibleHeight = 0.25f;
    public float defaultArrowVisualScale = 0.58f;
    public float targetWorldLength = 1.750592f;
    [Range(0.001f, 1f)] public float alphaThreshold = 0.04f;
    public List<ArrowVisualCalibration> arrows = new List<ArrowVisualCalibration>();

    private static ArrowVisualSettings instance;
    public static ArrowVisualSettings Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<ArrowVisualSettings>(ResourcePath);
            return instance;
        }
    }

    public ArrowVisualCalibration Find(string arrowId)
    {
        return arrows.Find(entry => entry != null && entry.arrowId == arrowId);
    }

    public static void ApplyArrowVisualSize(
        SpriteRenderer renderer, Transform visual, string arrowId)
    {
        if (visual == null || renderer == null) return;
        ArrowVisualSettings settings = Instance;
        ArrowVisualCalibration entry = settings != null ? settings.Find(arrowId) : null;
        float global = settings != null ? settings.defaultArrowVisualScale : 0.58f;
        visual.localScale = Vector3.one * global;
        ApplyNormalizedArrowVisualSize(renderer, visual,
            settings != null ? settings.targetWorldLength : 1.750592f);
        visual.localPosition = entry != null ? (Vector3)entry.visualPositionOffset : Vector3.zero;
    }

    public static void ApplyNormalizedArrowVisualSize(
        SpriteRenderer renderer, Transform visualTransform,
        float targetWorldLength)
    {
        if (renderer == null || visualTransform == null || renderer.sprite == null ||
            !IsValidDimension(targetWorldLength))
            return;

        // SpriteRenderer.bounds is an axis-aligned box and changes when the bow
        // rotates. Measure the same rendered bounds along the sprite's local X,
        // which is the longitudinal arrow axis, so rotation cannot change length.
        float currentWorldLength = renderer.sprite.bounds.size.x *
            Mathf.Abs(visualTransform.lossyScale.x);
        if (!IsValidDimension(currentWorldLength))
            return;

        float correction = targetWorldLength / currentWorldLength;
        visualTransform.localScale *= correction;
    }

    public static Vector2 GetPositionOffset(string arrowId)
    {
        ArrowVisualSettings settings = Instance;
        ArrowVisualCalibration entry = settings != null ? settings.Find(arrowId) : null;
        return entry != null ? entry.visualPositionOffset : Vector2.zero;
    }

    public static bool IsValidMultiplier(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;
    }

    private static bool IsValidDimension(float value)
    {
        return IsValidMultiplier(value);
    }
}
