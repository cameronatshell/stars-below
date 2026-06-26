using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handles scene transitions with a fade-to-black overlay, "Loading..." text,
/// and an area name display that fades in on arrival.
///
/// Persists across scenes via DontDestroyOnLoad. Place on a GameObject in
/// your first scene — it will create its own Canvas automatically.
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Timing")]
    [SerializeField] private float fadeOutDuration = 0.6f;
    [SerializeField] private float loadingMinDuration = 1f;
    [SerializeField] private float fadeInDuration = 0.6f;
    [SerializeField] private float areaNameDisplayDuration = 2.5f;
    [SerializeField] private float areaNameFadeDuration = 0.8f;

    private Canvas canvas;
    private CanvasGroup fadeGroup;
    private Text loadingText;
    private Text areaNameText;
    private bool isTransitioning;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        BuildUI();
    }

    public void TransitionTo(string sceneName, string areaName = null, string spawnId = null)
    {
        if (isTransitioning) return;
        StartCoroutine(TransitionCoroutine(sceneName, areaName, spawnId));
    }

    private IEnumerator TransitionCoroutine(string sceneName, string areaName, string spawnId)
    {
        isTransitioning = true;

        loadingText.enabled = false;
        areaNameText.enabled = false;
        fadeGroup.alpha = 0f;
        fadeGroup.gameObject.SetActive(true);

        yield return Fade(0f, 1f, fadeOutDuration);

        loadingText.enabled = true;
        float loadStart = Time.unscaledTime;

        var op = SceneManager.LoadSceneAsync(sceneName);
        if (op != null)
        {
            while (!op.isDone)
                yield return null;
        }

        float elapsed = Time.unscaledTime - loadStart;
        if (elapsed < loadingMinDuration)
            yield return new WaitForSecondsRealtime(loadingMinDuration - elapsed);

        loadingText.enabled = false;

        yield return null;
        yield return null;

        DestroyDuplicateCameras();
        DestroyDuplicatePlayers();

        var rm = WorldRotationManager.Instance;
        if (rm != null)
            rm.ResetFacing();

        SpawnPoint spawn = null;
        foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
        {
            if (string.IsNullOrEmpty(spawnId) || sp.SpawnId == spawnId)
            {
                spawn = sp;
                break;
            }
        }
        if (spawn == null)
            spawn = FindAnyObjectByType<SpawnPoint>();

        var player = GameObject.FindGameObjectWithTag("Player");

        if (spawn != null && player != null)
        {
            var rb = player.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.position = spawn.transform.position;
                player.transform.position = spawn.transform.position;
            }
            else
            {
                player.transform.position = spawn.transform.position;
            }

            yield return new WaitForFixedUpdate();

            if (rb != null)
            {
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.position = spawn.transform.position;
            }

            foreach (var r in player.GetComponentsInChildren<Renderer>())
                r.enabled = true;
        }
        else
        {
            if (spawn == null) Debug.LogWarning("[SceneTransition] No SpawnPoint found in loaded scene.");
            if (player == null) Debug.LogWarning("[SceneTransition] No Player found. Is it tagged 'Player'?");
        }

        yield return null;

        yield return Fade(1f, 0f, fadeInDuration);
        fadeGroup.gameObject.SetActive(false);

        if (!string.IsNullOrEmpty(areaName))
        {
            areaNameText.text = areaName;
            Color c = areaNameText.color;
            c.a = 0f;
            areaNameText.color = c;
            areaNameText.enabled = true;
            yield return FadeText(areaNameText, 0f, 1f, areaNameFadeDuration);
            yield return new WaitForSecondsRealtime(areaNameDisplayDuration);
            yield return FadeText(areaNameText, 1f, 0f, areaNameFadeDuration);
            areaNameText.enabled = false;
        }
        isTransitioning = false;
    }

    private void DestroyDuplicatePlayers()
    {
        var players = GameObject.FindGameObjectsWithTag("Player");
        GameObject persistent = null;
        foreach (var p in players)
        {
            if (p.scene.name == "DontDestroyOnLoad")
            {
                persistent = p;
                break;
            }
        }

        if (persistent == null) return;

        foreach (var p in players)
        {
            if (p != persistent)
                Destroy(p);
        }
    }

    private void DestroyDuplicateCameras()
    {
        var cameras = FindObjectsByType<Camera>(FindObjectsSortMode.None);
        Camera persistent = null;
        foreach (var cam in cameras)
        {
            if (cam.gameObject.scene.name == "DontDestroyOnLoad")
            {
                persistent = cam;
                break;
            }
        }

        if (persistent == null) return;

        foreach (var cam in cameras)
        {
            if (cam != persistent)
                Destroy(cam.gameObject);
        }
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        fadeGroup.alpha = to;
    }

    private IEnumerator FadeText(Text text, float fromAlpha, float toAlpha, float duration)
    {
        Color c = text.color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            c.a = Mathf.Lerp(fromAlpha, toAlpha, t / duration);
            text.color = c;
            yield return null;
        }
        c.a = toAlpha;
        text.color = c;
    }

    private void BuildUI()
    {
        var canvasGo = new GameObject("TransitionCanvas");
        canvasGo.transform.SetParent(transform);
        canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();

        var fadeGo = new GameObject("Fade");
        fadeGo.transform.SetParent(canvasGo.transform, false);
        fadeGroup = fadeGo.AddComponent<CanvasGroup>();

        var fadeRect = fadeGo.AddComponent<RectTransform>();
        fadeRect.anchorMin = Vector2.zero;
        fadeRect.anchorMax = Vector2.one;
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;

        var bg = fadeGo.AddComponent<Image>();
        bg.color = Color.black;
        bg.raycastTarget = true;

        // "Loading..." text
        var loadGo = new GameObject("LoadingText");
        loadGo.transform.SetParent(fadeGo.transform, false);
        var loadRect = loadGo.AddComponent<RectTransform>();
        loadRect.anchorMin = new Vector2(0.3f, 0.4f);
        loadRect.anchorMax = new Vector2(0.7f, 0.6f);
        loadRect.offsetMin = Vector2.zero;
        loadRect.offsetMax = Vector2.zero;

        loadingText = loadGo.AddComponent<Text>();
        loadingText.text = "Loading...";
        loadingText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        loadingText.fontSize = 32;
        loadingText.color = Color.white;
        loadingText.alignment = TextAnchor.MiddleCenter;
        loadingText.enabled = false;

        // Area name text
        var nameGo = new GameObject("AreaNameText");
        nameGo.transform.SetParent(canvasGo.transform, false);
        var nameRect = nameGo.AddComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0.2f, 0.4f);
        nameRect.anchorMax = new Vector2(0.8f, 0.6f);
        nameRect.offsetMin = Vector2.zero;
        nameRect.offsetMax = Vector2.zero;

        areaNameText = nameGo.AddComponent<Text>();
        areaNameText.text = "";
        areaNameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        areaNameText.fontSize = 48;
        areaNameText.fontStyle = FontStyle.Bold;
        areaNameText.color = Color.white;
        areaNameText.alignment = TextAnchor.MiddleCenter;
        areaNameText.enabled = false;

        fadeGo.SetActive(false);
    }
}
