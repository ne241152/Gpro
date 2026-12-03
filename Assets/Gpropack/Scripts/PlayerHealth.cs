using UnityEngine;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    public int maxHp = 100;
    public int currentHp;

    public Transform hpFill;

    [Header("ダメージ演出")]
    public float flashDuration = 0.12f;

    private Vector3 originalScale;
    private Vector3 originalPosition;

    private SpriteRenderer spriteRenderer;
    private Color originalColor;

    void Start()
    {
        currentHp = maxHp;

        if (hpFill != null)
        {
            originalScale = hpFill.localScale;
            originalPosition = hpFill.localPosition;

            UpdateHPBar();
        }

        // WizardSpriteのSpriteRendererを取得
        Transform wizardSprite = transform.Find("WizardSprite");

        spriteRenderer = null;

        if (wizardSprite != null)
        {
            spriteRenderer = wizardSprite.GetComponentInChildren<SpriteRenderer>(true);
        }

        if (spriteRenderer != null)
        {
            originalColor = spriteRenderer.color;
            Debug.Log("PlayerHealthの取得先: " + spriteRenderer.gameObject.name);
        }
        else
        {
            Debug.LogError("PlayerHealthのSpriteRendererが取得できません");
        }
    }

// 連携バリアがプレイヤーを守っているか
public bool IsBarrierProtecting
{
    get
    {
        LinkBarrierController barrier =
            GetComponentInChildren<LinkBarrierController>();
        return barrier != null && barrier.IsProtecting;
    }
}

// ボスの攻撃によるダメージ
// 連携バリアがあれば、バリアの耐久値を1削ってダメージを防ぎ、プレイヤーを吹き飛ばす
public void TakeBossDamage(
    int damage,
    Vector2 knockbackDirection,
    float knockbackDistance,
    float knockbackDuration = 0.15f)
{
    LinkBarrierController barrier =
        GetComponentInChildren<LinkBarrierController>();

    if (barrier != null && barrier.IsProtecting)
    {
        barrier.AbsorbBossHit();

        WizardPlayerController controller =
            GetComponent<WizardPlayerController>();
        if (controller != null)
        {
            controller.ApplyKnockback(
                knockbackDirection,
                knockbackDistance,
                knockbackDuration);
        }
        return;
    }

    TakeDamage(damage);
}

// ボスの弾幕攻撃によるダメージ
public void TakeBossBulletDamage(
    int damage,
    Vector2 knockbackDirection,
    float knockbackDistance,
    float knockbackDuration = 0.15f)
{
    LinkBarrierController barrier =
        GetComponentInChildren<LinkBarrierController>();

    if (barrier != null && barrier.IsProtecting)
    {
        // 耐久値を減らした場合のみ吹き飛ばす
        if (barrier.AbsorbBossBulletHit())
        {
            WizardPlayerController controller =
                GetComponent<WizardPlayerController>();

            if (controller != null)
            {
                controller.ApplyKnockback(
                    knockbackDirection,
                    knockbackDistance,
                    knockbackDuration);
            }
        }

        // クールタイム中もHPへのダメージは防ぐ
        return;
    }

    // バリアがなければ通常のダメージ処理
    TakeDamage(damage);
}

public void TakeDamage(int damage, bool ignoreBarrier = false)
{
    var controller = GetComponent<WizardPlayerController>();

    if (controller == null)
    {
        Debug.LogError("WizardPlayerControllerが見つかりません");
        return;
    }

    // バリアが有効ならプレイヤーへのダメージを防ぐ
    LinkBarrierController barrier =
        GetComponentInChildren<LinkBarrierController>();

    if (!ignoreBarrier && barrier != null && barrier.IsProtecting)
    {
        Debug.Log("連携バリアがダメージを防ぎました");
        return;
    }

    int beforeHp = controller.hp;

    // HPの減少・バー更新・死亡判定を一本化
    controller.TakeDamage(damage);

    // 既存フィールドも同期
    currentHp = controller.hp;
    maxHp = controller.maxHp;
    UpdateHPBar();
    

    // 被弾演出は維持
    if (controller.hp < beforeHp && spriteRenderer != null)
    {
        StopCoroutine(nameof(DamageFlash));
        StartCoroutine(DamageFlash());
    }
}

    IEnumerator DamageFlash()
    {
        // 一瞬赤くする
        spriteRenderer.color = Color.red;

        yield return new WaitForSeconds(flashDuration);

        // 元の色に戻す
        spriteRenderer.color = originalColor;
    }

    void UpdateHPBar()
    {
        if (hpFill == null) return;

        float hpRate = (float)currentHp / maxHp;

        // HPに合わせて横幅を縮める
        hpFill.localScale = new Vector3(
            originalScale.x * hpRate,
            originalScale.y,
            originalScale.z
        );

        // 左端を固定したまま右側から減らす
        float lostWidth =
            originalScale.x - (originalScale.x * hpRate);

        hpFill.localPosition = new Vector3(
            originalPosition.x - lostWidth / 2f,
            originalPosition.y,
            originalPosition.z
        );
    }
}
