using System.Collections;
using UnityEngine;

public class BossTeleport : MonoBehaviour
{
    private const float SecondPhaseTransitionTimeRate = 0.6f;

    [Header("移動用魔法陣")]
    public GameObject teleportEffectPrefab;

    [Header("移動の設定")]
    public float teleportDistance = 5f;
    public float minimumMoveDistance = 2f;

    [Header("演出時間")]
    public float warningTime = 0.5f;
    public float fadeOutTime = 0.5f;
    public float fadeInTime = 0.3f;
    public float frontHoldTime = 0.5f;
    public float effectFadeTime = 0.3f;

    private BossController bossController;
    private EnemyHealth enemyHealth;
    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private BossLaserAttack bossLaserAttack;
    private BossAreaAttack bossAreaAttack;

    private Transform player;
    private GameObject currentEffect;

    private float bossAlpha = 1f;
    private float originalAlpha = 1f;

    private bool isTeleporting;
    private Coroutine teleportRoutine;

    public bool IsTeleporting => isTeleporting;

    void Awake()
    {
        bossController = GetComponent<BossController>();
        enemyHealth = GetComponent<EnemyHealth>();
        spriteRenderer =
            GetComponentInChildren<SpriteRenderer>();

        rb = GetComponent<Rigidbody2D>();
        bossLaserAttack = GetComponent<BossLaserAttack>();
        bossAreaAttack = GetComponent<BossAreaAttack>();

        if (spriteRenderer != null)
        {
            originalAlpha = spriteRenderer.color.a;
            bossAlpha = originalAlpha;
        }
    }

    void Update()
    {
        if (bossController == null ||
            enemyHealth == null)
            return;

        // 第二形態への移行中・死亡時は移動を中止
        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f)
        {
            CancelTeleport();
        }
    }

    // Managerから指示を受けて瞬間移動を開始
    public bool TryStartTeleport()
    {
        if (!isActiveAndEnabled ||
            bossController == null ||
            enemyHealth == null ||
            spriteRenderer == null)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f ||
            isTeleporting)
            return false;

        // 他の攻撃中は移動しない
        if (bossLaserAttack != null &&
            bossLaserAttack.IsAttacking)
            return false;

        if (bossAreaAttack != null &&
            bossAreaAttack.IsAttacking)
            return false;

        // プレイヤーを取得
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null ||
            teleportEffectPrefab == null)
            return false;

        // 移動先を決定
        if (!TryGetDestination(out Vector3 destination))
            return false;

        isTeleporting = true;

        teleportRoutine = StartCoroutine(
            Teleport(destination)
        );

        return true;
    }

    // プレイヤーの周囲から移動先を決める
    bool TryGetDestination(out Vector3 destination)
    {
        destination = transform.position;

        for (int i = 0; i < 12; i++)
        {
            float angle = Random.Range(
                0f, Mathf.PI * 2f
            );

            Vector2 offset = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) * teleportDistance;

            Vector2 target =
                (Vector2)player.position + offset;

            // 現在地に近すぎる場所は選ばない
            if (Vector2.Distance(
                transform.position, target
            ) < minimumMoveDistance)
                continue;

            destination = new Vector3(
                target.x,
                target.y,
                transform.position.z
            );

            return true;
        }

        return false;
    }

    IEnumerator Teleport(Vector3 destination)
    {
        // 着地点の予告時間を確保し、第二形態では予告後の動きだけ速める。
        float transitionTimeRate = bossController.IsSecondPhase ? SecondPhaseTransitionTimeRate : 1f;

        // ① 移動先に魔法陣を表示
        currentEffect = Instantiate(
            teleportEffectPrefab,
            destination,
            Quaternion.identity
        );

        // 魔法陣出現時の向きを維持
        bossController.LockFacing(
            player.position - transform.position
        );

        yield return new WaitForSeconds(warningTime);

        // ② 移動先の方向を向く
        Vector2 direction =
            destination - transform.position;

        bossController.LockFacing(direction);

        // ③ ボスが徐々に消える
        yield return FadeBoss(
            originalAlpha, 0f, fadeOutTime * transitionTimeRate
        );

        // ④ 魔法陣の位置に瞬間移動
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = destination;
        }

        transform.position = destination;

        // 移動後は正面を向く
        bossController.LockFacing(Vector2.zero);

        // ⑤ ボスが徐々に現れる
        yield return FadeBoss(
            0f, originalAlpha, fadeInTime * transitionTimeRate
        );

        yield return new WaitForSeconds(frontHoldTime * transitionTimeRate);

        // ⑥ 移動用魔法陣が徐々に消える
        if (currentEffect != null)
        {
            SpriteRenderer effectRenderer =
                currentEffect.GetComponentInChildren
                <SpriteRenderer>();

            if (effectRenderer != null)
            {
                float elapsed = 0f;
                float fadeDuration = effectFadeTime * transitionTimeRate;
                Color startColor = effectRenderer.color;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.deltaTime;

                    Color color = startColor;

                    color.a = Mathf.Lerp(
                        startColor.a,
                        0f,
                        elapsed / fadeDuration
                    );

                    effectRenderer.color = color;

                    yield return null;
                }
            }

            Destroy(currentEffect);
            currentEffect = null;
        }

        // 通常の向き制御に戻す
        RestoreAppearance();

        isTeleporting = false;
        teleportRoutine = null;
    }

    // ボスの透明度を変化させる
    IEnumerator FadeBoss(
        float from, float to, float duration)
    {
        float elapsed = 0f;

        bossAlpha = from;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            bossAlpha = Mathf.Lerp(
                from,
                to,
                elapsed / duration
            );

            yield return null;
        }

        bossAlpha = to;
    }

    void LateUpdate()
    {
        // EnemyHealthの被弾時の色変更と
        // 透明度の変更が競合しないようにする
        if (isTeleporting && spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = bossAlpha;
            spriteRenderer.color = color;
        }
    }

    void RestoreAppearance()
    {
        if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = originalAlpha;
            spriteRenderer.color = color;
        }

        bossAlpha = originalAlpha;

        if (bossController != null)
            bossController.UnlockFacing();
    }

    public void CancelTeleport()
    {
        if (!isTeleporting)
            return;

        if (teleportRoutine != null)
        {
            StopCoroutine(teleportRoutine);
            teleportRoutine = null;
        }

        if (currentEffect != null)
        {
            Destroy(currentEffect);
            currentEffect = null;
        }

        RestoreAppearance();

        isTeleporting = false;
    }

    void OnDisable()
    {
        CancelTeleport();
    }
}
