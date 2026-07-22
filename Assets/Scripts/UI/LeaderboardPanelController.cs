using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Leaderboards.Models;
using UnityEngine;
using UnityEngine.UI;

public sealed class LeaderboardPanelController : MonoBehaviour
{
    public bool IsOpen => root != null && root.activeSelf;
    private GameObject root;
    private Text status;
    private Text rows;
    private Button refresh;
    private Button more;
    private CancellationTokenSource cancellation;
    private bool busy;
    private int loaded;

    public void Initialize(MainMenuView view) { Build(); root.SetActive(false); }

    public void Open()
    {
        if (IsOpen) return;
        root.SetActive(true);
        SaveData save = CurrentSave();
        if (save == null || !save.leaderboardConsentAccepted) ShowConsent();
        else RefreshTop();
    }

    public void Close()
    {
        cancellation?.Cancel();
        if (root != null) root.SetActive(false);
    }

    private void Update() { if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close(); }

    private void ShowConsent()
    {
        rows.text = "Le classement utilise une identité de joueur anonyme et publie votre nom de profil, votre avatar, votre rang et votre meilleur score.";
        status.text = "INFORMATION DE CONFIDENTIALITÉ";
        refresh.GetComponentInChildren<Text>().text = "CONTINUER";
        refresh.onClick.RemoveAllListeners(); refresh.onClick.AddListener(AcceptConsent);
        more.gameObject.SetActive(true); more.GetComponentInChildren<Text>().text = "ANNULER";
        more.onClick.RemoveAllListeners(); more.onClick.AddListener(Close);
    }

    private void AcceptConsent()
    {
        SaveData save = CurrentSave(); if (save == null) return;
        if (GameManager.Instance != null) GameManager.Instance.MutateSave(d => d.leaderboardConsentAccepted = true);
        else { save.leaderboardConsentAccepted = true; SaveSystem.Save(save); }
        ConfigureButtons(); RefreshTop();
    }

    private void ConfigureButtons()
    {
        refresh.onClick.RemoveAllListeners(); refresh.onClick.AddListener(RefreshTop);
        refresh.GetComponentInChildren<Text>().text = "ACTUALISER";
        more.onClick.RemoveAllListeners(); more.onClick.AddListener(LoadMore);
        more.GetComponentInChildren<Text>().text = "VOIR PLUS";
    }

    private async void RefreshTop() { loaded = 0; await LoadTopAsync(20, true); }
    private async void LoadMore() { await LoadTopAsync(Mathf.Min(20, 50 - loaded), false); }
    private async void ShowAround() { await LoadAroundAsync(); }

    private async Task LoadTopAsync(int count, bool replace)
    {
        if (busy || count <= 0) return;
        BeginRequest("Chargement du classement...");
        try
        {
            await OnlineLeaderboardManager.Instance.EnsureReadyAsync();
            if (OnlineLeaderboardManager.Instance.State != OnlineServiceState.Ready)
            { ShowOffline(); return; }
            await OnlineLeaderboardManager.Instance.SynchronizePendingAsync();
            LeaderboardScoresPage page = await OnlineLeaderboardManager.Instance.GetTopAsync(loaded, count);
            if (!IsOpen || cancellation.IsCancellationRequested) return;
            StringBuilder text = new StringBuilder(replace ? "POSITION   NOM   RANG   MEILLEUR SCORE\n\n" : rows.text);
            foreach (LeaderboardEntry entry in page.Results) text.AppendLine(Format(entry));
            loaded += page.Results.Count;
            try
            {
                LeaderboardEntry personal = await OnlineLeaderboardManager.Instance.GetPlayerScoreAsync();
                if (personal != null) text.AppendLine("\nVOTRE POSITION\n" + Format(personal));
            }
            catch { /* Un joueur sans score reste un cas normal. */ }
            rows.text = page.Results.Count == 0 && loaded == 0
                ? "Aucun score enregistré pour le moment.\nSoyez le premier à entrer dans le classement !" : text.ToString();
            status.text = "TOP MONDIAL"; more.gameObject.SetActive(loaded < 50 && page.Results.Count > 0);
        }
        catch (Exception ex) { ShowError(ex); }
        finally { EndRequest(); }
    }

    private async Task LoadAroundAsync()
    {
        if (busy) return; BeginRequest("Chargement de votre position...");
        try
        {
            await OnlineLeaderboardManager.Instance.EnsureReadyAsync();
            if (OnlineLeaderboardManager.Instance.State != OnlineServiceState.Ready) { ShowOffline(); return; }
            LeaderboardScores result = await OnlineLeaderboardManager.Instance.GetAroundPlayerAsync();
            if (!IsOpen || cancellation.IsCancellationRequested) return;
            StringBuilder text = new StringBuilder("POSITION   NOM   RANG   MEILLEUR SCORE\n\n");
            foreach (LeaderboardEntry entry in result.Results) text.AppendLine(Format(entry));
            rows.text = result.Results.Count == 0 ? "Terminez une partie pour apparaître dans le classement." : text.ToString();
            status.text = "AUTOUR DE MOI"; more.gameObject.SetActive(false);
        }
        catch (Exception ex) { ShowError(ex); }
        finally { EndRequest(); }
    }

    private static string Format(LeaderboardEntry entry)
    {
        LeaderboardMetadata metadata = null;
        try { if (entry.Metadata != null) metadata = JsonUtility.FromJson<LeaderboardMetadata>(entry.Metadata.ToString()); } catch { }
        string name = metadata == null ? "Joueur" : LeaderboardRules.NormalizeDisplayName(metadata.displayName);
        string rank = metadata == null ? "—" : Mathf.Max(1, metadata.rank).ToString();
        string you = OnlineLeaderboardManager.Instance.PlayerId == entry.PlayerId ? "  VOUS" : "";
        // L'avatar est résolu localement par son identifiant; un identifiant inconnu retombe sur l'avatar 0.
        if (metadata != null && ProfileAvatarSelection.GetAvatar(metadata.avatarId) == null) metadata.avatarId = 0;
        return (entry.Rank + 1) + "   [Avatar " + (metadata?.avatarId ?? 0) + "]   " + name + "   Rang " + rank + "   " + entry.Score.ToString("N0") + you;
    }

    private void BeginRequest(string message)
    {
        busy = true; cancellation?.Cancel(); cancellation = new CancellationTokenSource();
        refresh.interactable = false; status.text = message;
    }
    private void EndRequest() { busy = false; if (refresh != null) refresh.interactable = true; }
    private void ShowOffline()
    {
        status.text = "HORS CONNEXION";
        rows.text = "Classement indisponible hors connexion.\nVotre meilleur score sera synchronisé automatiquement.";
        refresh.GetComponentInChildren<Text>().text = "RÉESSAYER";
    }
    private void ShowError(Exception ex)
    {
        rows.text = "Le classement est temporairement indisponible.";
        status.text = "INDISPONIBLE";
        Debug.LogWarning("Leaderboard '" + OnlineLeaderboardManager.GlobalBestScoreLeaderboardId + "' request failed: " + ex);
    }

    private void Build()
    {
        root = new GameObject("GlobalLeaderboardPanel"); root.transform.SetParent(transform, false);
        Canvas canvas = root.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 210;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
        root.AddComponent<GraphicRaycaster>(); Image dim = Image(root.transform, "Dim", new Color(0, 0, 0, .84f)); Stretch(dim.rectTransform);
        Image panel = Image(root.transform, "SafeAreaPanel", new Color(.12f, .06f, .035f, 1));
        panel.sprite = FruitGardenUITheme.GetPanelSprite(); panel.type = UnityEngine.UI.Image.Type.Sliced;
        RectTransform pr = panel.rectTransform; pr.anchorMin = new Vector2(.12f, .08f); pr.anchorMax = new Vector2(.88f, .92f); pr.offsetMin = pr.offsetMax = Vector2.zero;
        Text title = Text(panel.transform, "Title", "CLASSEMENT MONDIAL", 46, TextAnchor.MiddleCenter); Rect(title.rectTransform, .04f, .86f, .96f, .98f);
        status = Text(panel.transform, "Status", "TOP MONDIAL", 26, TextAnchor.MiddleCenter); Rect(status.rectTransform, .05f, .77f, .95f, .86f);
        rows = Text(panel.transform, "Rows", "", 25, TextAnchor.UpperLeft); rows.horizontalOverflow = HorizontalWrapMode.Wrap; Rect(rows.rectTransform, .07f, .20f, .93f, .77f);
        Button top = Button(panel.transform, "Top", "TOP MONDIAL"); Rect(top.GetComponent<RectTransform>(), .06f, .10f, .27f, .19f); top.onClick.AddListener(RefreshTop);
        Button around = Button(panel.transform, "Around", "AUTOUR DE MOI"); Rect(around.GetComponent<RectTransform>(), .29f, .10f, .52f, .19f); around.onClick.AddListener(ShowAround);
        more = Button(panel.transform, "More", "VOIR PLUS"); Rect(more.GetComponent<RectTransform>(), .54f, .10f, .70f, .19f);
        refresh = Button(panel.transform, "Refresh", "ACTUALISER"); Rect(refresh.GetComponent<RectTransform>(), .72f, .10f, .86f, .19f);
        Button close = Button(panel.transform, "Close", "FERMER"); Rect(close.GetComponent<RectTransform>(), .87f, .10f, .96f, .19f); close.onClick.AddListener(Close);
        ConfigureButtons();
    }

    private static SaveData CurrentSave() => GameManager.Instance != null ? GameManager.Instance.GetSharedSave() : SaveSystem.Load();
    private static Image Image(Transform p, string n, Color c) { GameObject g = new GameObject(n); g.transform.SetParent(p, false); Image i = g.AddComponent<Image>(); i.color = c; return i; }
    private static Text Text(Transform p, string n, string value, int size, TextAnchor align) { GameObject g = new GameObject(n); g.transform.SetParent(p, false); Text t = g.AddComponent<Text>(); t.font = CinzelTypography.Bold; t.text = value; t.fontSize = size; t.alignment = align; t.color = Color.white; return t; }
    private static Button Button(Transform p, string n, string label) { Image i = Image(p, n, Color.white); Button b = i.gameObject.AddComponent<Button>(); Text t = Text(i.transform, "Text", label, 22, TextAnchor.MiddleCenter); Stretch(t.rectTransform); MainMenuButtonVisualStyle.Apply(b, i, t); return b; }
    private static void Rect(RectTransform r, float x1, float y1, float x2, float y2) { r.anchorMin = new Vector2(x1, y1); r.anchorMax = new Vector2(x2, y2); r.offsetMin = r.offsetMax = Vector2.zero; }
    private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
}
