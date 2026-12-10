using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The prefab owns the character-specific effects and presentation timings.
public class BossVictorySequence : MonoBehaviour
{
    public BossDeathEffect wizardExplosion;
    public BossDeathEffect heroExplosion;
    public BossDeathEffect alienExplosion;
    public Sprite survivedSprite;
    public Vector2 survivedSize = new Vector2(1000, 250);
    public Vector2 survivedPosition = new Vector2(0, 180);
    [Min(0f)] public float survivedDuration = 2f;
    [Min(0.01f)] public float fadeOutDuration = 1f;
    [Min(0.01f)] public float endingFadeInDuration = 1f;
    public string Stage { get; private set; }

    public void Begin(UIManager ui, Vector3 bossPosition)
    {
        StartCoroutine(Play(ui, bossPosition));
    }

    IEnumerator Play(UIManager ui, Vector3 bossPosition)
    {
        GameplayAudio.StopBattleMusic();
        Time.timeScale = 0f;
        // Stop coroutines as well: disabling a component alone does not stop attacks.
        foreach (MonoBehaviour behaviour in FindObjectsByType<MonoBehaviour>())
        {
            if (behaviour == this || behaviour == ui || behaviour is CameraFollow ||
                behaviour.GetType().Assembly != typeof(BossVictorySequence).Assembly) continue;
            behaviour.StopAllCoroutines();
            behaviour.enabled = false;
        }
        foreach (MobileControlsVisibility controls in FindObjectsByType<MobileControlsVisibility>())
            if (controls.touchArea != null) controls.touchArea.SetActive(false);
        var player = ui.player != null ? ui.player.gameObject : GameObject.FindGameObjectWithTag("Player");
        var playerSprite = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
        foreach (SpriteRenderer sprite in FindObjectsByType<SpriteRenderer>())
            if (sprite != playerSprite) sprite.enabled = false;
        foreach (Collider2D body in FindObjectsByType<Collider2D>()) body.enabled = false;
        // Hide any active revival/warning overlay without hiding the result canvas.
        foreach (Canvas existingCanvas in FindObjectsByType<Canvas>())
            if (!ui.resultPanel.transform.IsChildOf(existingCanvas.transform) &&
                !existingCanvas.transform.IsChildOf(ui.resultPanel.transform))
                existingCanvas.enabled = false;
        ui.titlePanel.SetActive(false);
        ui.gameHUDPanel.SetActive(false);
        ui.levelUpPanel.SetActive(false);
        if (ui.hintPanel != null) ui.hintPanel.SetActive(false);

        var canvasObject = new GameObject("Victory Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        var shade = new GameObject("Fade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shade.transform.SetParent(canvas.transform, false);
        Stretch(shade.rectTransform);
        shade.color = new Color(0, 0, 0, 0);
        var label = new GameObject("SURVIVED!", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        label.transform.SetParent(canvas.transform, false);

        label.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        label.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        label.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        label.rectTransform.sizeDelta = survivedSize;
        label.rectTransform.anchoredPosition = survivedPosition;

        label.sprite = survivedSprite;
        label.preserveAspect = true;
        label.color = Color.white;
        label.enabled = survivedSprite != null;
        label.raycastTarget = false;
        label.gameObject.SetActive(false);

        Stage = "Explosion";
        int character = PlayerPrefs.GetInt("SelectedCharacterID", 0);
        var prefab = character == 1 ? heroExplosion : character == 2 ? alienExplosion : wizardExplosion;
        if (prefab != null)
        {
            var effect = Instantiate(prefab, bossPosition, Quaternion.identity);
            while (effect != null) yield return null;
        }
        Stage = "Survived";
        label.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(survivedDuration);
        Stage = "FadeOut";
        shade.transform.SetAsLastSibling();
        yield return Fade(shade, 0f, 1f, fadeOutDuration);
        label.gameObject.SetActive(false);
        // Keep the ending card's letterbox area black, with no battlefield behind it.
        foreach (Renderer renderer in FindObjectsByType<Renderer>()) renderer.enabled = false;
        foreach (Camera camera in FindObjectsByType<Camera>())
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }
        ui.ShowResult(true);
        Stage = "EndingFadeIn";
        yield return Fade(shade, 1f, 0f, endingFadeInDuration);
        Stage = "Complete";
        canvasObject.SetActive(false);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static IEnumerator Fade(Image image, float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            image.color = new Color(0, 0, 0, Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        image.color = new Color(0, 0, 0, to);
    }
}
