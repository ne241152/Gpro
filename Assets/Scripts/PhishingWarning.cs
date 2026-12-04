
using UnityEngine;
using UnityEngine.UI;

public class PhishingWarning : MonoBehaviour
{
    [Header("通知画像")]
    public Sprite warningSprite;
    public Sprite blockedSprite;

    [Header("表示時間")]
    public float displayDuration = 1.5f;
    public float fadeDuration = 0.3f;

    [Header("見た目")]
    public Vector2 bannerSize = new Vector2(960f, 240f);
    public float bannerTopOffset = 210f;

    [Range(0f, 1f)]
    public float bannerAlpha = 0.9f;

    private CanvasGroup group;
    private Image bannerImage;

    private bool playing;
    private float timer;

    public void Play(bool blocked)
    {
        if (group == null) BuildUI();

        bannerImage.sprite = blocked ? blockedSprite : warningSprite;

        if (bannerImage.sprite == null) return;

        timer = 0f;
        playing = true;

        group.alpha = 1f;
        group.gameObject.SetActive(true);
    }

    void Update()
    {
        if (!playing) return;

        timer += Time.unscaledDeltaTime;

        // 一定時間表示した後にフェードアウト
        if (timer <= displayDuration)
        {
            group.alpha = 1f;
        }
        else
        {
            group.alpha = Mathf.Clamp01(
                1f - (timer - displayDuration) /
                Mathf.Max(0.01f, fadeDuration)
            );
        }

        // 通知を非表示にする
        if (timer >= displayDuration + fadeDuration)
        {
            playing = false;
            group.gameObject.SetActive(false);
        }
    }

    void BuildUI()
    {
        GameObject canvasObject =
            new GameObject("PhishingWarningCanvas");

        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 51;

        CanvasScaler scaler =
            canvasObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode =
            CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution =
            new Vector2(1920f, 1080f);

        scaler.matchWidthOrHeight = 0.5f;

        group = canvasObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        GameObject bannerObject =
            new GameObject("PhishingBanner");

        bannerObject.transform.SetParent(
            canvasObject.transform, false
        );

        bannerImage = bannerObject.AddComponent<Image>();
        bannerImage.raycastTarget = false;
        bannerImage.preserveAspect = true;
        bannerImage.color =
            new Color(1f, 1f, 1f, bannerAlpha);

        RectTransform rect = bannerImage.rectTransform;

        rect.anchorMin = rect.anchorMax =
            new Vector2(0.5f, 1f);

        rect.sizeDelta = bannerSize;
        rect.anchoredPosition =
            new Vector2(0f, -bannerTopOffset);

        canvasObject.SetActive(false);
    }
}
