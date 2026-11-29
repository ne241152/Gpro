using UnityEngine;
using UnityEngine.UI;

// 強襲フェーズに入った瞬間だけ出す警告の演出（見た目だけ。強さには関わらない）。
// 画面の縁の枠を点滅させながら、画面の上の方に「WARNING」の帯を半透明で出し、最後に消える。
// GameManager と同じオブジェクトに付ける。UI は実行時に自分で作る。
public class AssaultWarning : MonoBehaviour
{
    [Header("画像")]
    [Tooltip("画面の縁の枠（9スライスで画面いっぱいに広げる）")]
    public Sprite frameSprite;
    [Tooltip("「WARNING」と書かれた帯")]
    public Sprite warningBannerSprite;

    [Header("時間（秒）")]
    [Tooltip("「WARNING」の帯を出す時間")]
    [Min(0f)] public float warningDuration = 1.5f;
    [Tooltip("最後に消えていく時間")]
    [Min(0.01f)] public float fadeDuration = 0.3f;
    [Tooltip("枠の点滅の回数")]
    [Min(1)] public int frameBlinkCount = 2;

    [Header("見た目（基準の画面 1920×1080 での値）")]
    public Vector2 bannerSize = new Vector2(960f, 320f);
    [Tooltip("帯の中心の、画面の上端からの距離。プレイの邪魔にならないよう上の方に出す")]
    public float bannerTopOffset = 210f;
    [Tooltip("帯の不透明度（プレイの邪魔にならないよう、少し透かす）")]
    [Range(0f, 1f)] public float bannerAlpha = 0.7f;

    private GameManager gameManager;
    private bool wasAssaultActive;
    private bool played;
    private bool playing;
    private float timer;

    private CanvasGroup group;
    private Image frameImage;
    private Image warningBanner;

    void Awake()
    {
        gameManager = GetComponent<GameManager>();
    }

    void Update()
    {
        if (gameManager == null) return;

        // 強襲に入った瞬間（オフ → オン）に1回だけ出す。ボス戦に入ってからは出さない
        bool isAssault = gameManager.IsAssaultActive && !gameManager.IsBossBattle;
        if (isAssault && !wasAssaultActive && !played) Play();
        wasAssaultActive = isAssault;

        if (playing) Animate();
    }

    void Play()
    {
        played = true;
        if (group == null) BuildUI();
        if (group == null) return;
        playing = true;
        timer = 0f;
        group.gameObject.SetActive(true);
        Animate();
    }

    // ゲームの時間で進める（カード選択などで止まっている間は、演出も止まる）
    void Animate()
    {
        timer += Time.deltaTime;

        // 枠は帯を出している間に frameBlinkCount 回点滅する
        if (frameImage != null)
        {
            float blinkLength = warningDuration / Mathf.Max(1, frameBlinkCount);
            frameImage.enabled = timer < warningDuration && (timer % blinkLength) < blinkLength * 0.6f;
        }

        group.alpha = timer <= warningDuration ? 1f : Mathf.Clamp01(1f - (timer - warningDuration) / fadeDuration);
        if (timer >= warningDuration + fadeDuration)
        {
            playing = false;
            group.gameObject.SetActive(false);
        }
    }

    void BuildUI()
    {
        GameObject canvasObject = new GameObject("AssaultWarningCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        frameImage = CreateImage("Frame", canvasObject.transform, frameSprite);
        if (frameImage != null)
        {
            // 画面いっぱいに広げる。四隅の飾りは形を保ち、辺だけを伸ばす
            RectTransform rect = frameImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            frameImage.type = Image.Type.Sliced;
        }

        warningBanner = CreateImage("WarningBanner", canvasObject.transform, warningBannerSprite);
        if (warningBanner != null)
        {
            RectTransform rect = warningBanner.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.sizeDelta = bannerSize;
            rect.anchoredPosition = new Vector2(0f, -bannerTopOffset);
            warningBanner.preserveAspect = true;
            warningBanner.color = new Color(1f, 1f, 1f, bannerAlpha);
        }

        canvasObject.SetActive(false);
    }

    Image CreateImage(string name, Transform parent, Sprite sprite)
    {
        if (sprite == null) return null;
        GameObject imageObject = new GameObject(name);
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }
}
