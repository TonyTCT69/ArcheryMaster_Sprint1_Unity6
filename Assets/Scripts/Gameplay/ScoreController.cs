using UnityEngine;

[DefaultExecutionOrder(-4300)]
public sealed class ScoreController : MonoBehaviour
{
    public static ScoreController Instance
    {
        get;
        private set;
    }

    public int Score =>
        ProgressionManager.Instance != null
        ? ProgressionManager.Instance.Score
        : 0;

    public int Combo =>
        ProgressionManager.Instance != null
        ? ProgressionManager.Instance.Combo
        : 0;

    public float Multiplier =>
        ProgressionManager.Instance != null
        ? ProgressionManager.Instance.GetComboMultiplier()
        : 1f;

    public int Level =>
        ProgressionManager.Instance != null
        ? ProgressionManager.Instance.Level
        : 1;

    public int Lives =>
        ProgressionManager.Instance != null
        ? ProgressionManager.Instance.Lives
        : 0;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateRuntimeInstance()
    {
        if (Instance != null)
            return;

        GameObject root =
            new GameObject(
                "ScoreController"
            );

        root.AddComponent<
            ScoreController
        >();

        DontDestroyOnLoad(root);
    }

    private void Awake()
    {
        if (Instance != null &&
            Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public int RegisterFruitHit(
        bool perfect)
    {
        if (ProgressionManager.Instance == null)
            return 0;

        return
            ProgressionManager.Instance.RegisterFruitHit(
                perfect
            );
    }

    public void RegisterMiss()
    {
        if (ProgressionManager.Instance == null)
            return;

        ProgressionManager.Instance.RegisterMiss();

        if (ProgressionManager.Instance.Lives <= 0)
        {
            if (GameSessionController.Instance != null)
                GameSessionController.Instance.EndSession();
        }
    }

    public void CompleteLevel()
    {
        if (LevelController.Instance != null)
            LevelController.Instance.CompleteCurrentLevel();
    }

    public string GetComboText()
    {
        return
            Combo <= 1
            ? ""
            : "COMBO " +
              Combo +
              "  x" +
              Multiplier.ToString("0.0");
    }

    public string GetRunSummary()
    {
        if (ProgressionManager.Instance == null)
            return "";

        return
            "SCORE " +
            ProgressionManager.Instance.Score +
            "  •  NIVEAU " +
            ProgressionManager.Instance.Level +
            "  •  PIÈCES +" +
            ProgressionManager.Instance.FinalRunCoins;
    }
}
