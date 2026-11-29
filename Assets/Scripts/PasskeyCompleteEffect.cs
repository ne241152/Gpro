using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// パスキーを3枚そろえて特別なパワーアップが発動したときの演出（見た目だけ。強さには関わらない）。
// 画面が一瞬白く光り、画面の上の方に指紋のアイコンと「PASSKEY COMPLETE」の文字が出て、
// キャラクターが数回緑に光ってから消える。ゲームは止めない。
// GameManager と同じオブジェクトに付ける。画面の表示は実行時に自分で作る。
public class PasskeyCompleteEffect : MonoBehaviour
{
    [Header("画像")]
    public Sprite iconSprite;
    public Sprite textSprite;

    [Header("時間（秒）")]
    [Tooltip("画面が白く光る時間")]
    [Min(0.01f)] public float flashDuration = 0.2f;
    [Tooltip("アイコンと文字が、大きい状態から縮んで止まるまでの時間")]
    [Min(0.01f)] public float popDuration = 0.2f;
    [Tooltip("文字がアイコンより遅れて出る時間")]
    [Min(0f)] public float textDelay = 0.1f;
    [Tooltip("アイコンと文字を出しておく時間（出始めから）")]
    [Min(0f)] public float holdDuration = 1.6f;
    [Tooltip("最後に消えていく時間")]
    [Min(0.01f)] public float fadeDuration = 0.3f;

    [Header("見た目")]
    [Range(0f, 1f)] public float flashAlpha = 0.6f;
    [Tooltip("出始めの大きさの倍率")]
    [Min(1f)] public float popScale = 1.4f;
    [Tooltip("キャラクターを光らせる色")]
    public Color playerGlowColor = new Color(0.55f, 1f, 0.6f, 1f);
    [Min(1)] public int playerGlowCount = 3;

    [Header("大きさと位置（基準の画面 1920×1080 での値）")]
    public float iconSize = 220f;
    public Vector2 textSize = new Vector2(720f, 240f);
    [Tooltip("アイコンの中心の、画面の上端からの距離")]
    public float iconTopOffset = 250f;

    private WizardPlayerController player;
    private SpriteRenderer playerVisual;
    private GameObject canvasObject;
    private CanvasGroup group;
    private Image flash;
    private RectTransform icon;
    private RectTransform text;

    void Start()
    {
        player = FindPlayerController();
        if (player == null) return;
        Transform visual = player.transform.Find("WizardSprite");
        if (visual != null) playerVisual = visual.GetComponent<SpriteRenderer>();
        player.PasskeySetCompleted += OnPasskeySetCompleted;
    }

    // 起動時はタイトル画面のためプレイヤーが非表示になっていることがある。非表示のものも含めて探す
    static WizardPlayerController FindPlayerController()
    {
        foreach (WizardPlayerController candidate in FindObjectsByType<WizardPlayerController>(FindObjectsInactive.Include))
        {
            if (candidate.CompareTag("Player")) return candidate;
        }
        return null;
    }

    void OnDestroy()
    {
        if (player != null) player.PasskeySetCompleted -= OnPasskeySetCompleted;
    }

    void OnPasskeySetCompleted()
    {
        if (canvasObject == null) BuildUI();
        StopAllCoroutines();
        StartCoroutine(PlayRoutine());
        StartCoroutine(GlowRoutine());
    }

    // カードを選んでいる間（ゲームが止まっている間）に呼ばれるので、ゲームの時間で進めて、再開してから見せる
    IEnumerator PlayRoutine()
    {
        canvasObject.SetActive(true);
        group.alpha = 1f;
        float total = flashDuration + holdDuration + fadeDuration;
        float t = 0f;
        while (t < total)
        {
            t += Time.deltaTime;

            if (flash != null)
            {
                float flashRate = Mathf.Clamp01(1f - t / flashDuration);
                flash.color = new Color(1f, 1f, 1f, flashAlpha * flashRate);
            }

            float appear = t - flashDuration;
            SetPop(icon, appear);
            SetPop(text, appear - textDelay);

            float fadeStart = flashDuration + holdDuration;
            group.alpha = t < fadeStart ? 1f : Mathf.Clamp01(1f - (t - fadeStart) / fadeDuration);
            yield return null;
        }
        canvasObject.SetActive(false);
    }

    // 出始めは少し大きく、popDuration かけて元の大きさに縮む。出る前は見せない
    void SetPop(RectTransform target, float elapsed)
    {
        if (target == null) return;
        bool visible = elapsed >= 0f;
        target.gameObject.SetActive(visible);
        if (!visible) return;
        float rate = Mathf.Clamp01(elapsed / popDuration);
        float scale = Mathf.Lerp(popScale, 1f, 1f - (1f - rate) * (1f - rate));
        target.localScale = new Vector3(scale, scale, 1f);
    }

    IEnumerator GlowRoutine()
    {
        if (playerVisual == null) yield break;
        // 今の色は被弾の赤の途中かもしれないので、元の色は白とする（キャラの絵は白で表示している）
        Color original = Color.white;
        // 白い光が収まってから光らせる
        float wait = 0f;
        while (wait < flashDuration) { wait += Time.deltaTime; yield return null; }

        float cycle = holdDuration / Mathf.Max(1, playerGlowCount);
        float t = 0f;
        while (t < holdDuration)
        {
            t += Time.deltaTime;
            float phase = (t % cycle) / cycle;
            float strength = Mathf.Sin(phase * Mathf.PI);
            if (playerVisual == null) yield break;
            playerVisual.color = Color.Lerp(original, playerGlowColor, strength);
            yield return null;
        }
        if (playerVisual != null) playerVisual.color = original;
    }

    void BuildUI()
    {
        canvasObject = new GameObject("PasskeyCompleteCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // 画面全体の白い光（画像なしの白い四角）
        GameObject flashObject = new GameObject("Flash");
        flashObject.transform.SetParent(canvasObject.transform, false);
        flash = flashObject.AddComponent<Image>();
        flash.raycastTarget = false;
        RectTransform flashRect = flash.rectTransform;
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;

        icon = CreateTopImage("Icon", iconSprite, new Vector2(iconSize, iconSize), -iconTopOffset);
        // 文字の画像は上下に余白があるので、文字の部分がアイコンのすぐ下に来るように置く（キャラクターに重ならないように）
        text = CreateTopImage("Text", textSprite, textSize, -(iconTopOffset + iconSize * 0.5f + textSize.y * 0.12f));

        canvasObject.SetActive(false);
    }

    RectTransform CreateTopImage(string name, Sprite sprite, Vector2 size, float y)
    {
        if (sprite == null) return null;
        GameObject imageObject = new GameObject(name);
        imageObject.transform.SetParent(canvasObject.transform, false);
        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0f, y);
        return rect;
    }
}
