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
    public float referenceVisibleLength = 1f;
    public float referenceVisibleHeight = 0.25f;
    public float defaultArrowVisualScale = 0.58f;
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

    public static void ApplyArrowVisualSize(Transform visual, string arrowId)
    {
        if (visual == null) return;
        ArrowVisualSettings settings = Instance;
        ArrowVisualCalibration entry = settings != null ? settings.Find(arrowId) : null;
        float global = settings != null ? settings.defaultArrowVisualScale : 0.58f;
        float individual = entry != null && IsValidMultiplier(entry.visualScaleMultiplier)
            ? entry.visualScaleMultiplier : 1f;
        visual.localScale = Vector3.one * (global * individual);
        visual.localPosition = entry != null ? (Vector3)entry.visualPositionOffset : Vector3.zero;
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
}
