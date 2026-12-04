using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BossController : MonoBehaviour
{
    [Header("First Phase")]
    public float firstPhaseMaxHp = 150f;

    [Header("SecondSetting")]
    public float secondPhaseMaxHp = 250f;
    public float hpRecoveryDuration = 2f;

    [Header("AppearanceSetting")]
    public Color secondPhaseColor = Color.magenta;
    public Vector3 secondPhaseScale =
        new Vector3(0.35f, 0.35f, 0.35f);

    [Header("第一形態の画像")]
    public Sprite firstPhaseFront;
    public Sprite firstPhaseLeft;
    public Sprite firstPhaseRight;

    [Header("第二形態の画像")]
    public Sprite secondPhaseFront;
    public Sprite secondPhaseLeft;
    public Sprite secondPhaseRight;

    [Header("HPBarColor")]
    public Color firstPhaseHpColor = Color.red;
    private Image hpFillImage;

    private EnemyHealth enemyHealth;
    private SpriteRenderer spriteRenderer;
    private bool secondPhase;
    private bool transitioning;

    private Vector3 firstPhaseScale;
    private Color firstPhaseColor;
    private Slider hpSlider;

    private Transform player;
    private bool facingLocked;
    private Vector2 lockedDirection;

    public bool IsSecondPhase => secondPhase;
    public bool IsTransitioning => transitioning;

    void Awake()
    {
        enemyHealth = GetComponent<EnemyHealth>();

        // 第一形態の最大HPを実際のHPに反映する
        if (enemyHealth != null)
        {
            enemyHealth.SetHP(firstPhaseMaxHp);
        }

        spriteRenderer =
            GetComponentInChildren<SpriteRenderer>();

        firstPhaseScale = transform.localScale;

        if (spriteRenderer != null)
            firstPhaseColor = spriteRenderer.color;

        GameObject sliderObject = GameObject.Find(
            "Canvas/GameHUDPanel/BossHPSlider"
        );

        if (sliderObject != null)
        {
            hpSlider = sliderObject.GetComponent<Slider>();

            Transform fillTransform =
                sliderObject.transform.Find("Fill Area/Fill");

            if (fillTransform != null)
            {
                hpFillImage =
                    fillTransform.GetComponent<Image>();
            }

            if (hpFillImage != null)
                hpFillImage.color = firstPhaseHpColor;
        }
        else
        {
            Debug.LogWarning(
                "BossHPSliderが見つかりません"
            );
        }
    }

    void Start()
    {
        GameObject playerObject =
            GameObject.FindGameObjectWithTag("Player");

        if (playerObject != null)
            player = playerObject.transform;

        UpdateBossSprite();
    }

    void Update()
    {
        // プレイヤーの方向に画像を切り替える
        UpdateBossSprite();

        // HPバーの更新
        if (hpSlider == null || enemyHealth == null)
            return;

        float maxHp = secondPhase
            ? secondPhaseMaxHp
            : firstPhaseMaxHp;

        hpSlider.value = enemyHealth.hp / maxHp * 100f;
    }

    void UpdateBossSprite()
    {
        if (spriteRenderer == null)
            return;

        Sprite front = secondPhase
            ? secondPhaseFront
            : firstPhaseFront;

        Sprite left = secondPhase
            ? secondPhaseLeft
            : firstPhaseLeft;

        Sprite right = secondPhase
            ? secondPhaseRight
            : firstPhaseRight;

        Sprite nextSprite = front;

        Vector2 direction = Vector2.zero;

        // 瞬間移動中は移動先の方向を優先
        if (facingLocked)
        {
            direction = lockedDirection;
        }
        // 通常時はプレイヤーの方向を向く
        else if (player != null)
        {
            direction = player.position - transform.position;
        }

        // 左右方向の差が大きい場合
        if (Mathf.Abs(direction.x) >
            Mathf.Abs(direction.y))
        {
            nextSprite = direction.x < 0
                ? left
                : right;
        }

        if (nextSprite != null)
            spriteRenderer.sprite = nextSprite;
    }

    // 指定された方向に向きを固定する
    public void LockFacing(Vector2 direction)
    {
        facingLocked = true;
        lockedDirection = direction;

        UpdateBossSprite();
    }

    // 向きの固定を解除する
    public void UnlockFacing()
    {
        facingLocked = false;

        UpdateBossSprite();
    }

    public bool BeginSecondPhase()
    {
        if (secondPhase || transitioning)
            return false;

        transitioning = true;
        enemyHealth.SetInvulnerable(true);

        StartCoroutine(EnterSecondPhase());

        return true;
    }

    IEnumerator EnterSecondPhase()
    {
        // 第一形態のHPが0になった状態で少し待つ
        yield return new WaitForSeconds(0.5f);

        // 第二形態の見た目に変更
        secondPhase = true;

        if (hpFillImage != null)
            hpFillImage.color = secondPhaseColor;

        UpdateBossSprite();

        transform.localScale = secondPhaseScale;

        // HPを0から回復
        enemyHealth.SetHP(0f);

        float elapsed = 0f;

        float duration = Mathf.Max(
            0.01f, hpRecoveryDuration
        );

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / duration
            );

            float nextHp = Mathf.Lerp(
                0f,
                secondPhaseMaxHp,
                t
            );

            enemyHealth.SetHP(nextHp);

            yield return null;
        }

        // HP回復完了
        enemyHealth.SetHP(secondPhaseMaxHp);
        enemyHealth.SetInvulnerable(false);

        transitioning = false;

        Debug.Log("ボスが第二形態になりました！");
    }
}