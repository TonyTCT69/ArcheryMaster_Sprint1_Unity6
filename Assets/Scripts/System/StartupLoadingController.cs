using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-20000)]
public sealed class StartupLoadingController : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "Menu";
    [SerializeField, Min(0f)] private float minimumDisplayDuration = 0.65f;
    [SerializeField, Min(0.01f)] private float smoothingSpeed = 2.5f;
    private Image progressFill;
    private RectTransform safeArea;
    private Canvas loadingCanvas;

    private Rect lastSafeArea = new Rect(-1f, -1f, -1f, -1f);

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
        BuildVisuals();
        UpdateSafeArea();

        if (progressFill != null)
            progressFill.fillAmount = 0f;
    }

    private void BuildVisuals()
    {
        GameObject canvasObject = new GameObject("LoadingCanvas", typeof(RectTransform));
        canvasObject.transform.SetParent(transform, false);
        loadingCanvas = canvasObject.AddComponent<Canvas>();
        loadingCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        loadingCanvas.sortingOrder = 32760;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage("BlackBackground", canvasObject.transform, Color.black);
        Stretch(background.rectTransform);

        GameObject safeAreaObject = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaObject.transform.SetParent(canvasObject.transform, false);
        safeArea = (RectTransform)safeAreaObject.transform;
        Stretch(safeArea);

        GameObject logoObject = new GameObject("MainLogo", typeof(RectTransform));
        logoObject.transform.SetParent(safeArea, false);
        RawImage logo = logoObject.AddComponent<RawImage>();
        logo.texture = Resources.Load<Texture2D>("Textures/Menu/MainTitlePanel");
        logo.raycastTarget = false;
        RectTransform logoRect = logo.rectTransform;
        logoRect.anchorMin = new Vector2(0.3125f, 0.425f);
        logoRect.anchorMax = new Vector2(0.6875f, 0.775f);
        logoRect.offsetMin = Vector2.zero;
        logoRect.offsetMax = Vector2.zero;
        AspectRatioFitter aspect = logoObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = 1812f / 868f;

        GameObject loadingBar = new GameObject("LoadingBar", typeof(RectTransform));
        loadingBar.transform.SetParent(safeArea, false);
        RectTransform barRect = (RectTransform)loadingBar.transform;
        barRect.anchorMin = new Vector2(0.20f, 0.31f);
        barRect.anchorMax = new Vector2(0.80f, 0.365f);
        barRect.offsetMin = Vector2.zero;
        barRect.offsetMax = Vector2.zero;

        Image frame = CreateImage("Frame", loadingBar.transform, new Color(0.43f, 0.25f, 0.08f, 1f));
        Stretch(frame.rectTransform);
        Outline highlight = frame.gameObject.AddComponent<Outline>();
        highlight.effectColor = new Color(0.96f, 0.71f, 0.20f, 1f);
        highlight.effectDistance = new Vector2(3f, -3f);

        Image innerBackground = CreateImage(
            "Background", loadingBar.transform, new Color(0.055f, 0.035f, 0.018f, 1f));
        Stretch(innerBackground.rectTransform, 7f);

        progressFill = CreateImage(
            "Fill", loadingBar.transform, new Color(0.88f, 0.56f, 0.13f, 1f));
        Stretch(progressFill.rectTransform, 11f);
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = 0;
        progressFill.fillAmount = 0f;
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private void Start()
    {
        if (progressFill == null)
        {
            Debug.LogError("StartupLoading: la barre de progression n'est pas configurée.", this);
            return;
        }

        if (string.IsNullOrWhiteSpace(mainMenuScene) ||
            !Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogError(
                $"StartupLoading: la scène cible '{mainMenuScene}' n'est pas configurée dans le build.",
                this);
            return;
        }

        StartCoroutine(LoadMainMenu());
    }

    private void Update()
    {
        UpdateSafeArea();
    }

    private IEnumerator LoadMainMenu()
    {
        float startedAt = Time.unscaledTime;
        float displayedProgress = 0f;
        AsyncOperation operation = SceneManager.LoadSceneAsync(mainMenuScene, LoadSceneMode.Single);

        if (operation == null)
        {
            Debug.LogError($"StartupLoading: impossible de charger la scène '{mainMenuScene}'.", this);
            yield break;
        }

        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f ||
               Time.unscaledTime - startedAt < minimumDisplayDuration)
        {
            float realProgress = Mathf.Clamp01(operation.progress / 0.9f);
            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                realProgress,
                smoothingSpeed * Time.unscaledDeltaTime);
            progressFill.fillAmount = displayedProgress;
            yield return null;
        }

        while (displayedProgress < 1f)
        {
            displayedProgress = Mathf.MoveTowards(
                displayedProgress,
                1f,
                smoothingSpeed * Time.unscaledDeltaTime);
            progressFill.fillAmount = displayedProgress;
            yield return null;
        }

        operation.allowSceneActivation = true;

        while (!operation.isDone)
            yield return null;

        if (loadingCanvas != null)
            loadingCanvas.enabled = false;

        Destroy(gameObject);
    }

    private void UpdateSafeArea()
    {
        if (safeArea == null || Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect current = Screen.safeArea;
        if (current == lastSafeArea)
            return;

        lastSafeArea = current;
        safeArea.anchorMin = new Vector2(
            current.xMin / Screen.width,
            current.yMin / Screen.height);
        safeArea.anchorMax = new Vector2(
            current.xMax / Screen.width,
            current.yMax / Screen.height);
        safeArea.offsetMin = Vector2.zero;
        safeArea.offsetMax = Vector2.zero;
    }
}
