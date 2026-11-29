using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 二段階認証（復活）で生き返ったときの演出（HPの戻り方や無敵時間は変えない。周りの敵の押し出しだけはプレイに影響する）。
// 1. ゲームを止め、認証コードの入力欄に6桁の数字が1つずつ埋まる
// 2. 認証成功の盾を出す
// 3. ゲームを再開し、周りの敵を外側へ押し出して（ダメージなし）、キャラクターの足元に光の柱を4コマで降ろす
// 4. 無敵の間、キャラクターを点滅させる
// GameManager と同じオブジェクトに付ける。画面の表示と柱は実行時に自分で作る。
public class ReviveEffect : MonoBehaviour
{
    [Header("画像")]
    public Sprite codePanelSprite;
    public Sprite successIconSprite;
    [Tooltip("光の柱のコマ（細い → らせん → 太い → 粒が散る）")]
    public Sprite[] pillarFrames;

    [Header("文字")]
    [Tooltip("ドット絵の数字の画像（0〜9 の順）")]
    public Sprite[] digitSprites;
    [Tooltip("数字の高さを、入力欄の高さの何倍にするか")]
    [Min(0.01f)] public float digitHeightRatio = 0.24f;

    [Header("時間（秒）")]
    [Tooltip("数字を1つ入れる間隔（ゲームを止めている間）")]
    [Min(0.01f)] public float digitInterval = 0.2f;
    [Tooltip("認証成功の盾を出しておく時間（ゲームを止めている間）")]
    [Min(0f)] public float successDuration = 0.3f;
    [Tooltip("光の柱の1コマの時間")]
    [Min(0.01f)] public float pillarFrameDuration = 0.1f;
    [Tooltip("無敵の間の点滅の間隔")]
    [Min(0.02f)] public float blinkInterval = 0.1f;

    [Header("周りの敵の押し出し（ダメージなし。立て直す時間を作る）")]
    [Tooltip("キャラクターを中心に、この半径にいる敵を押し出す")]
    [Min(0f)] public float pushRadius = 4f;
    [Tooltip("押し出す距離")]
    [Min(0f)] public float pushDistance = 3f;
    [Tooltip("押し出すのにかける時間（秒）")]
    [Min(0.01f)] public float pushDuration = 0.25f;

    [Header("大きさ")]
    [Tooltip("入力欄の大きさ（基準の画面 1920×1080 での値）")]
    public Vector2 panelSize = new Vector2(780f, 260f);
    [Tooltip("盾の大きさ（基準の画面 1920×1080 での値）")]
    public float iconSize = 210f;
    [Tooltip("光の柱の幅を、キャラクターの幅の何倍にするか")]
    [Min(0.1f)] public float pillarWidthRatio = 2.5f;

    // 入力欄の画像の中で、6つの四角の中心がある位置（左下が 0、右上が 1）
    static readonly float[] DigitCentersX = { 0.225f, 0.335f, 0.445f, 0.555f, 0.6655f, 0.776f };
    const float DigitCenterY = 0.415f;

    private WizardPlayerController player;
    private SpriteRenderer playerVisual;
    private GameObject canvasObject;
    private Image codePanel;
    private Image successIcon;
    private Image[] digits;
    // ゲーム側の乱数（UnityEngine.Random）の状態に左右されないよう、演出専用の乱数を使う
    private readonly System.Random digitRandom = new System.Random();
    private UIManager uiManager;
    private bool pausedByEffect;
    private float timeScaleBeforePause = 1f;

    void Start()
    {
        player = FindPlayerController();
        if (player == null) return;
        Transform visual = player.transform.Find("WizardSprite");
        if (visual != null) playerVisual = visual.GetComponent<SpriteRenderer>();
        player.Revived += OnRevived;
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
        if (player != null) player.Revived -= OnRevived;
        // 演出の途中で消えたときも、ゲームが止まったままにならないようにする
        if (pausedByEffect) Time.timeScale = timeScaleBeforePause;
    }

    void OnRevived()
    {
        StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        // 1〜2. ゲームを止めて、認証コード → 認証成功
        if (codePanelSprite != null)
        {
            if (canvasObject == null) BuildUI();
            timeScaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            pausedByEffect = true;

            canvasObject.SetActive(true);
            if (successIcon != null) successIcon.enabled = false;
            foreach (Image digit in digits) digit.enabled = false;
            for (int i = 0; i < digits.Length; i++)
            {
                yield return new WaitForSecondsRealtime(digitInterval);
                if (digitSprites == null || digitSprites.Length < 10) continue;
                digits[i].sprite = digitSprites[digitRandom.Next(0, 10)];
                digits[i].enabled = digits[i].sprite != null;
            }
            if (successIcon != null)
            {
                successIcon.enabled = true;
                yield return new WaitForSecondsRealtime(successDuration);
            }

            canvasObject.SetActive(false);
            pausedByEffect = false;
            // 演出の間に結果画面が出た（ゲームが終わった）ときは、止めたままにする
            if (IsResultShown()) yield break;
            Time.timeScale = timeScaleBeforePause;
        }

        // 3〜4. 周りの敵を押し出し、光の柱と点滅は、ゲームの時間で進める
        PushEnemies();
        StartCoroutine(PillarRoutine());
        StartCoroutine(BlinkRoutine());
    }

    bool IsResultShown()
    {
        if (uiManager == null) uiManager = FindAnyObjectByType<UIManager>();
        return uiManager != null && uiManager.resultPanel != null && uiManager.resultPanel.activeInHierarchy;
    }

    // キャラクターの周りの敵を、キャラクターから離れる向きへ押し出す（敵の動きにある押し出しの仕組みを使う）
    void PushEnemies()
    {
        if (player == null || pushRadius <= 0f || pushDistance <= 0f) return;
        Vector2 center = player.transform.position;
        HashSet<EnemyMove> pushed = new HashSet<EnemyMove>();
        foreach (Collider2D other in Physics2D.OverlapCircleAll(center, pushRadius))
        {
            if (!other.CompareTag("Enemy")) continue;
            EnemyMove movement = other.GetComponentInParent<EnemyMove>();
            if (movement == null || !pushed.Add(movement)) continue;
            // ボスは押し出さない（攻撃が当たったときの押し戻しと同じく、ボスは対象外）
            if (movement.GetComponent<BossController>() != null) continue;
            Vector2 direction = (Vector2)movement.transform.position - center;
            // ちょうど重なっている敵は、向きが決まらないので適当な向きへ押す
            if (direction.sqrMagnitude < 0.0001f) direction = Random.insideUnitCircle;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;
            movement.ApplyKnockback(direction, pushDistance, pushDuration);
        }
    }

    IEnumerator PillarRoutine()
    {
        if (player == null || pillarFrames == null || pillarFrames.Length == 0 || pillarFrames[0] == null) yield break;

        GameObject pillar = new GameObject("RevivePillar");
        SpriteRenderer renderer = pillar.AddComponent<SpriteRenderer>();
        if (playerVisual != null)
        {
            renderer.sortingLayerID = playerVisual.sortingLayerID;
            renderer.sortingOrder = playerVisual.sortingOrder + 1;
        }
        renderer.sprite = pillarFrames[0];

        float playerWidth = playerVisual != null ? playerVisual.bounds.size.x : 1f;
        float spriteWidth = pillarFrames[0].bounds.size.x;
        float scale = spriteWidth > 0f ? playerWidth * pillarWidthRatio / spriteWidth : 1f;
        pillar.transform.localScale = new Vector3(scale, scale, 1f);
        // 足元の位置は最初に一度だけ求める（点滅で絵が消えている間も、ずれないように）
        Vector3 feetOffset = playerVisual != null
            ? new Vector3(playerVisual.bounds.center.x, playerVisual.bounds.min.y, 0f) - player.transform.position
            : Vector3.zero;
        feetOffset.z = 0f;

        for (int i = 0; i < pillarFrames.Length; i++)
        {
            if (player == null) break;
            renderer.sprite = pillarFrames[i];
            float elapsed = 0f;
            while (elapsed < pillarFrameDuration)
            {
                if (player == null) break;
                // キャラクターの足元についていく
                pillar.transform.position = player.transform.position + feetOffset;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        Destroy(pillar);
    }

    IEnumerator BlinkRoutine()
    {
        if (player == null || playerVisual == null) yield break;
        // ゲームの時間で数える。ゲームが止まっている間（レベルアップ画面・結果画面など）は、
        // キャラを表示したまま待ち、再開したら残りの無敵の間だけ点滅を続ける
        float elapsed = 0f;
        while (player != null && player.IsInvincible && playerVisual != null)
        {
            if (Time.timeScale <= 0f)
            {
                playerVisual.enabled = true;
                yield return null;
                continue;
            }
            elapsed += Time.deltaTime;
            if (elapsed >= blinkInterval)
            {
                elapsed -= blinkInterval;
                playerVisual.enabled = !playerVisual.enabled;
            }
            yield return null;
        }
        if (playerVisual != null) playerVisual.enabled = true;
    }

    void BuildUI()
    {
        canvasObject = new GameObject("ReviveEffectCanvas");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        codePanel = CreateImage("CodePanel", canvasObject.transform, codePanelSprite, panelSize, Vector2.zero);
        digits = new Image[DigitCentersX.Length];
        float digitHeight = panelSize.y * digitHeightRatio;
        for (int i = 0; i < DigitCentersX.Length; i++)
        {
            GameObject digitObject = new GameObject("Digit" + (i + 1));
            digitObject.transform.SetParent(codePanel.transform, false);
            Image digit = digitObject.AddComponent<Image>();
            digit.preserveAspect = true;
            digit.raycastTarget = false;
            digit.enabled = false;
            RectTransform rect = digit.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(DigitCentersX[i], DigitCenterY);
            rect.sizeDelta = new Vector2(digitHeight, digitHeight);
            digits[i] = digit;
        }

        // 盾は入力欄の上に出す
        if (successIconSprite != null)
        {
            successIcon = CreateImage("SuccessIcon", canvasObject.transform, successIconSprite,
                new Vector2(iconSize, iconSize), new Vector2(0f, panelSize.y * 0.5f + iconSize * 0.35f));
        }

        canvasObject.SetActive(false);
    }

    Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position)
    {
        GameObject imageObject = new GameObject(name);
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return image;
    }
}
