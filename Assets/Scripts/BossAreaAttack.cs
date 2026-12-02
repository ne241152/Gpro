using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossAreaAttack : MonoBehaviour
{
    [Header("攻撃用Prefab")]
    public GameObject attackMagicCirclePrefab;
    public GameObject sludgePrefab;

    [Header("HP吸収の設定")]
    public GameObject hpGemPrefab;
    public float hpGemTravelTime = 0.4f;
    public float hpAbsorbRate = 1f;
    public int hpGemOrder = 12;

    [Header("共通の攻撃設定")]
    public float attackInterval = 7f;
    public float firstAttackDelay = 4f;
    public float areaRadius = 1f;
    public float placementDistance = 3.2f;
    public float bindDuration = 1f;
    public float damageInterval = 0.5f;

    [Header("連携バリアで防いだときの吹き飛ばし")]
    public float barrierKnockbackDistance = 1.5f;

    [Header("第一形態")]
    public int firstPhaseCircleCount = 5;
    public int firstPhaseDamage = 5;
    public float firstPhaseWarningTime = 1.5f;
    public float firstPhaseDuration = 3f;

    [Header("第二形態")]
    public int secondPhaseCircleCount = 9;
    public int secondPhaseDamage = 10;
    public float secondPhaseWarningTime = 1f;
    public float secondPhaseDuration = 4f;

    [Header("表示順")]
    public int magicCircleOrder = 7;
    public int sludgeOrder = 8;

    private BossController bossController;
    private BossTeleport bossTeleport;
    private BossLaserAttack bossLaserAttack;
    private EnemyHealth enemyHealth;

    private PlayerHealth playerHealth;
    private WizardPlayerController playerController;

    private float timer;
    private float nextAttackDelay;

    private bool isAttacking;
    private bool isBindingPlayer;

    private Coroutine attackRoutine;

    private List<Vector3> attackPositions =
        new List<Vector3>();

    private List<GameObject> effects =
        new List<GameObject>();

    // 移動中のHPの宝石を管理
    private List<GameObject> hpGems =
        new List<GameObject>();   

    public bool IsAttacking => isAttacking;

    void Awake()
    {
        bossController = GetComponent<BossController>();
        bossTeleport = GetComponent<BossTeleport>();
        bossLaserAttack = GetComponent<BossLaserAttack>();
        enemyHealth = GetComponent<EnemyHealth>();

        nextAttackDelay = firstAttackDelay;
    }

    void Update()
    {
        if (bossController == null ||
            enemyHealth == null)
            return;

        // 形態変化中・死亡時は攻撃を中止
        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f)
        {
            CancelAttack();
            return;
        }

        // プレイヤーが死亡した場合も攻撃を中止
        if (playerController != null &&
            playerController.hp <= 0)
        {
            CancelAttack();
        }
    }    

    // Managerから指示を受けて範囲攻撃を開始
    public bool TryStartAttack()
    {
        if (!isActiveAndEnabled ||
            bossController == null ||
            enemyHealth == null)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f ||
            isAttacking)
            return false;

        // 瞬間移動中は攻撃しない
        if (bossTeleport != null &&
            bossTeleport.IsTeleporting)
            return false;

        // レーザー攻撃中は攻撃しない
        if (bossLaserAttack != null &&
            bossLaserAttack.IsAttacking)
            return false;

        if (attackMagicCirclePrefab == null ||
            sludgePrefab == null)
            return false;

        // プレイヤーを取得
        if (playerHealth == null ||
        playerController == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                playerHealth =
                    playerObject.GetComponentInParent
                    <PlayerHealth>();

                if (playerHealth != null)
                {
                    playerController =
                        playerHealth.GetComponent
                        <WizardPlayerController>();
                }
            }
        }

        if (playerHealth == null ||
            playerController == null ||
            playerController.hp <= 0)
            return false;

        isAttacking = true;

        attackRoutine = StartCoroutine(
            AreaAttack()
        );

        return true;
    }

    IEnumerator AreaAttack()
    {
        // 現在の形態に応じた設定
        bool secondPhase = bossController.IsSecondPhase;

        int circleCount = Mathf.Max(
            1,
            secondPhase
                ? secondPhaseCircleCount
                : firstPhaseCircleCount
        );

        int currentDamage = secondPhase
            ? secondPhaseDamage
            : firstPhaseDamage;

        float warningTime = secondPhase
            ? secondPhaseWarningTime
            : firstPhaseWarningTime;

        float attackDuration = secondPhase
            ? secondPhaseDuration
            : firstPhaseDuration;

        // 攻撃中は正面を向く
        bossController.LockFacing(Vector2.zero);

        attackPositions.Clear();

        // 攻撃開始時のプレイヤーの位置を保存
        Vector3 playerPosition =
            playerController.transform.position;

        playerPosition.z = transform.position.z;

        // ① プレイヤーの足元に魔法陣を出す
        attackPositions.Add(playerPosition);

        // ② プレイヤーの周囲に魔法陣を出す
        int surroundingCount = circleCount - 1;

        float baseAngle = Random.Range(0f, 360f);

        for (int i = 0; i < surroundingCount; i++)
        {
            float angle =
                baseAngle + i * (360f / surroundingCount);

            float rad = angle * Mathf.Deg2Rad;

            Vector3 direction = new Vector3(
                Mathf.Cos(rad),
                Mathf.Sin(rad),
                0f
            );

            Vector3 position =
                playerPosition + direction * placementDistance;

            attackPositions.Add(position);
        }

        // 攻撃予告の魔法陣を表示
        foreach (Vector3 position in attackPositions)
        {
            CreateEffect(
                attackMagicCirclePrefab,
                position,
                magicCircleOrder
            );
        }

        // この間はダメージなし・移動可能
        yield return new WaitForSeconds(warningTime);

        if (ShouldCancelAttack())
        {
            FinishAttack();
            yield break;
        }

        // ③ 魔法陣の上にドロドロを表示
        foreach (Vector3 position in attackPositions)
        {
            CreateEffect(
                sludgePrefab,
                position,
                sludgeOrder
            );
        }

        float elapsed = 0f;

        // 拘束は1回の攻撃につき1回だけ
        bool hasBoundPlayer = false;

        float bindEndTime = 0f;
        float nextDamageTime = Time.time;

        // ④ 拘束と継続ダメージ
        while (elapsed < attackDuration)
        {
            if (ShouldCancelAttack())
                break;

            if (Time.timeScale > 0f)
            {
                // 拘束時間が終了したら解除
                if (isBindingPlayer &&
                    Time.time >= bindEndTime)
                {
                    ReleasePlayer();
                }

                bool playerInside =
                    CheckPlayerInsideArea();

                if (playerInside)
                {
                    // 初めて攻撃範囲に入った時だけ拘束
                    // 入った時に連携バリアがあれば、この攻撃の間は拘束しない
                    if (!hasBoundPlayer &&
                        playerHealth.IsBarrierProtecting)
                    {
                        hasBoundPlayer = true;
                    }

                    if (!hasBoundPlayer)
                    {
                        hasBoundPlayer = true;
                        isBindingPlayer = true;

                        bindEndTime =
                            Time.time + bindDuration;

                        playerController
                            .SetBossMovementLocked(true);

                        Debug.Log("ボスの攻撃で拘束された！");
                    }

                    // 範囲内にいる間、一定間隔でダメージ
                    if (Time.time >= nextDamageTime)
                    {
                        nextDamageTime =
                            Time.time +
                            Mathf.Max(0.01f, damageInterval);

                        int beforeHp = playerController.hp;

                        playerHealth.TakeBossDamage(
                            currentDamage,
                            GetBarrierKnockbackDirection(),
                            barrierKnockbackDistance);

                        int afterHp = playerController.hp;

                        // 実際に減ったHPを計算
                        int absorbedHp = Mathf.Max(
                            0,
                            beforeHp - afterHp
                        );

                        // HPが減った場合だけ宝石を生成
                        if (absorbedHp > 0 && !ShouldCancelAttack())
                        {
                            SpawnHpGem(absorbedHp);
                        }

                        Debug.Log(
                            "ボスの範囲攻撃！" +
                            " 設定ダメージ: " + currentDamage +
                            " / HP: " + beforeHp +
                            " → " + afterHp
                        );

                        if (ShouldCancelAttack())
                            break;
                    }
                }

                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        // ⑤ 魔法陣とドロドロを消す
        ReleasePlayer();
        ClearEffects();

        // 最後のHPの宝石が到達するまで待つ
        while (hpGems.Count > 0 &&
            !ShouldCancelAttack())
        {
            yield return null;
        }

        // ⑥ 攻撃終了
        FinishAttack();
    }

    // 魔法陣・ドロドロを生成
    void CreateEffect(
        GameObject prefab,
        Vector3 position,
        int sortingOrder)
    {
        GameObject effect = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        SpriteRenderer sr =
            effect.GetComponent<SpriteRenderer>();

        if (sr != null && sr.sprite != null)
        {
            sr.sortingOrder = sortingOrder;

            Vector3 size = sr.sprite.bounds.size;

            // 縦横比を維持して攻撃範囲に合わせる
            float maxSize = Mathf.Max(size.x, size.y);

            if (maxSize > 0f)
            {
                float scaleFactor =
                    (areaRadius * 2f) / maxSize;

                Vector3 scale = new Vector3(
                    scaleFactor,
                    scaleFactor,
                    1f
                );

                effect.transform.localScale = scale;

                // 画像の中心と攻撃範囲を合わせる
                Vector3 offset = Vector3.Scale(
                    sr.sprite.bounds.center,
                    scale
                );

                effect.transform.position =
                    position - offset;
            }
        }

        effects.Add(effect);
    }

    // プレイヤーが魔法陣の範囲内にいるか確認
    bool CheckPlayerInsideArea()
    {
        if (playerController == null)
            return false;

        Vector2 playerPosition =
            playerController.transform.position;

        foreach (Vector3 position in attackPositions)
        {
            float distance = Vector2.Distance(
                playerPosition,
                (Vector2)position
            );

            if (distance <= areaRadius)
                return true;
        }

        return false;
    }

    // 連携バリアで防いだときの吹き飛ばし方向
    // プレイヤーが入っている魔法陣のうち、一番近いものの中心から離れる方向
    Vector2 GetBarrierKnockbackDirection()
    {
        Vector2 playerPosition =
            playerController.transform.position;

        Vector2 nearestCenter = playerPosition;
        float nearestDistance = float.MaxValue;

        foreach (Vector3 position in attackPositions)
        {
            float distance = Vector2.Distance(
                playerPosition,
                (Vector2)position
            );

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestCenter = position;
            }
        }

        Vector2 direction = playerPosition - nearestCenter;

        // ちょうど中心にいる場合はランダムな方向
        if (direction.sqrMagnitude < 0.0001f)
            direction = Random.insideUnitCircle.normalized;

        return direction.normalized;
    }


// HPの宝石を生成
void SpawnHpGem(int absorbedHp)
{
    if (hpGemPrefab == null ||
        playerController == null)
        return;

    Vector3 startPosition =
        playerController.transform.position;

    startPosition.z = transform.position.z;

    GameObject gem = Instantiate(
        hpGemPrefab,
        startPosition,
        Quaternion.identity
    );

    SpriteRenderer sr =
        gem.GetComponent<SpriteRenderer>();

    if (sr != null)
    {
        sr.sortingOrder = hpGemOrder;
    }

    hpGems.Add(gem);

    StartCoroutine(
        MoveHpGem(gem, absorbedHp)
    );
}

// 宝石をプレイヤーからボスへ移動
IEnumerator MoveHpGem(
    GameObject gem,
    int absorbedHp)
{
    Vector3 startPosition =
        gem.transform.position;

    float elapsed = 0f;

    float travelTime =
        Mathf.Max(0.01f, hpGemTravelTime);

    while (elapsed < travelTime)
    {
        if (gem == null ||
            ShouldCancelAttack())
        {
            RemoveHpGem(gem);
            yield break;
        }

        elapsed += Time.deltaTime;

        float t = Mathf.Clamp01(
            elapsed / travelTime
        );

        // ボスの現在位置を取得
        Vector3 targetPosition =
            transform.position;

        // ボスに向かって移動
        gem.transform.position = Vector3.Lerp(
            startPosition,
            targetPosition,
            t
        );

        // 少し弧を描いて飛ぶ演出
        gem.transform.position += Vector3.up *
            Mathf.Sin(t * Mathf.PI) * 0.4f;

        yield return null;
    }

    // 宝石がボスに到達したらHPを回復
    if (!ShouldCancelAttack())
    {
        HealBoss(absorbedHp);
    }

    RemoveHpGem(gem);
}

// ボスのHPを回復
void HealBoss(int absorbedHp)
{
    if (ShouldCancelAttack())
        return;

    // 現在の形態の最大HP
    float maxHp = bossController.IsSecondPhase
        ? bossController.secondPhaseMaxHp
        : bossController.firstPhaseMaxHp;

    float healAmount =
        absorbedHp * Mathf.Clamp01(hpAbsorbRate);

    float beforeHp = enemyHealth.hp;

    // 最大HPを超えないように回復
    float afterHp = Mathf.Min(
        maxHp,
        beforeHp + healAmount
    );

    if (afterHp <= beforeHp)
        return;

    enemyHealth.SetHP(afterHp);

    Debug.Log(
        "ボスがHPを吸収！" +
        " 回復量: " + (afterHp - beforeHp) +
        " / ボスHP: " + beforeHp +
        " → " + afterHp
    );
}

    // 到着した宝石を削除
    void RemoveHpGem(GameObject gem)
    {
    hpGems.Remove(gem);

        if (gem != null)
        {
            gem.SetActive(false);
            Destroy(gem);
        }
    }

    // 移動中の宝石をすべて削除
    void ClearHpGems()
    {
        foreach (GameObject gem in hpGems)
        {
            if (gem != null)
            {
                gem.SetActive(false);
                Destroy(gem);
            }
        }

        hpGems.Clear();
    }


    // 拘束を解除
    void ReleasePlayer()
    {
        if (!isBindingPlayer)
            return;

        if (playerController != null)
        {
            playerController.SetBossMovementLocked(false);
        }

        isBindingPlayer = false;

        Debug.Log("ボスの攻撃による拘束が解除された！");
    }

    bool ShouldCancelAttack()
    {
        return bossController == null ||
               enemyHealth == null ||
               bossController.IsTransitioning ||
               enemyHealth.hp <= 0f ||
               playerController == null ||
               playerHealth == null ||
               playerController.hp <= 0;
    }

    // 攻撃エフェクトを削除
    void ClearEffects()
    {
        foreach (GameObject effect in effects)
        {
            if (effect != null)
            {
                effect.SetActive(false);
                Destroy(effect);
            }
        }

        effects.Clear();
        attackPositions.Clear();
    }

    void FinishAttack()
    {
        ReleasePlayer();
        ClearEffects();
        ClearHpGems();

        if (bossController != null)
            bossController.UnlockFacing();

        isAttacking = false;
        attackRoutine = null;
        timer = 0f;
    }

    public void CancelAttack()
    {
        if (!isAttacking)
            return;

        // 範囲攻撃と宝石の移動をすべて停止
        StopAllCoroutines();

        FinishAttack();
    }

    void OnDisable()
    {
        CancelAttack();
    }

    void OnDestroy()
    {
        ReleasePlayer();
        ClearEffects();
        ClearHpGems();
    }
}
