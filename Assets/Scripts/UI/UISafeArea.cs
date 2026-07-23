using UnityEngine;

/// <summary>Fits its RectTransform to the Android/iOS safe area in canvas space.</summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
public sealed class UISafeArea : MonoBehaviour
{
    private Rect lastSafeArea;
    private Vector2Int lastScreen;

    private void OnEnable() => Apply();
    private void Update()
    {
        Vector2Int size = new Vector2Int(Screen.width, Screen.height);
        if (Screen.safeArea != lastSafeArea || size != lastScreen) Apply();
    }

    public void Apply()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        Rect area = Screen.safeArea;
        RectTransform rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        lastSafeArea = area;
        lastScreen = new Vector2Int(Screen.width, Screen.height);
    }
}
