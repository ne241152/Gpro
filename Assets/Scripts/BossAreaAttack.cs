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

    private bool isAttacking;
    private bool isBindingPlayer;

    private List<Vector3> attackPositions =
        new List<Vector3>();

    private readonly List<SpriteRenderer> warningSigils = new();
    private readonly List<SpriteRenderer> groundTraps = new();
    private Sprite[] groundFrames;
    private Sprite[] footBindFrames;
    private int currentGroundFrame;
    private SpriteRenderer footBind;
    private float footBindReleaseEndTime;
    private const int FootBindMinimumOrder = 12;
    private const float FootBindReleaseDuration = 0.22f;
    private static readonly Vector3 FootBindOffset = new Vector3(0f, -0.25f, 0f);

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
        groundFrames = LoadEffectFrames("BossAreaSludge", 2, 2);
        footBindFrames = LoadEffectFrames("BossAreaBind", 2, 1);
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

        if (attackMagicCirclePrefab == null || sludgePrefab == null)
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

        StartCoroutine(AreaAttack());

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

        foreach (Vector3 position in attackPositions)
        {
            var sigil = CreateEffect(attackMagicCirclePrefab, position, magicCircleOrder);
            if (sigil != null)
                warningSigils.Add(sigil);
        }

        // 予告の大きさは固定し、発動直前に明るさを上げる。
        float warningElapsed = 0f;
        while (warningElapsed < warningTime)
        {
            if (ShouldCancelAttack())
            {
                FinishAttack();
                yield break;
            }

            float progress = warningElapsed / warningTime;
            float charge = Mathf.InverseLerp(0.78f, 1f, progress);
            foreach (var sigil in warningSigils)
                sigil.color = Color.Lerp(new Color(0.72f, 0.45f, 0.58f, 0.72f), Color.white, charge);

            yield return null;
            warningElapsed += Time.deltaTime;
        }

        if (ShouldCancelAttack())
        {
            FinishAttack();
            yield break;
        }

        ClearEffectObjects();
        currentGroundFrame = 0;
        foreach (Vector3 position in attackPositions)
        {
            var trap = CreateEffect(sludgePrefab, position, sludgeOrder, groundFrames?[0]);
            if (groundFrames != null && trap != null)
                groundTraps.Add(trap);
        }

        float elapsed = 0f;

        // 拘束の判定は魔法陣ごとに一度だけ行う。
        var bindAttempted = new bool[attackPositions.Count];

        float bindEndTime = 0f;
        float nextDamageTime = Time.time;

        // ④ 拘束と継続ダメージ
        while (elapsed < attackDuration)
        {
            if (ShouldCancelAttack())
                break;

            if (Time.timeScale > 0f)
            {
                UpdateGroundTrap(elapsed);
                UpdateFootBind();

                // 拘束時間が終了したら解除
                if (isBindingPlayer &&
                    Time.time >= bindEndTime)
                {
                    ReleasePlayer(showReleaseEffect: true);
                }

                int areaIndex = FindPlayerAreaIndex();

                if (areaIndex >= 0)
                {
                    if (!isBindingPlayer && !bindAttempted[areaIndex])
                    {
                        bindAttempted[areaIndex] = true;

                        // 連携バリアが有効なら、この魔法陣の拘束を防ぐ。
                        if (!playerHealth.IsBarrierProtecting)
                        {
                            isBindingPlayer = true;
                            bindEndTime = Time.time + bindDuration;

                            playerController.SetBossMovementLocked(true);
                            ShowFootBind();

                            Debug.Log("ボスの攻撃で拘束された！");
                        }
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
                            GetBarrierKnockbackDirection(areaIndex),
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

    static Sprite[] LoadEffectFrames(string resourceName, int columns, int rows)
    {
        Texture2D sheet = Resources.Load<Texture2D>(resourceName);
        if (sheet == null)
            return null;

        int cellSize = sheet.width / columns;
        if (cellSize * columns != sheet.width || cellSize * rows != sheet.height)
            return null;

        var frames = new Sprite[columns * rows];
        for (int i = 0; i < frames.Length; i++)
        {
            // 左上から右へ読み、下段へ進む。Unityの座標は下から数える。
            var cell = new Rect(i % columns * cellSize, (rows - 1 - i / columns) * cellSize, cellSize, cellSize);
            frames[i] = Sprite.Create(sheet, cell, new Vector2(0.5f, 0.5f),
                cellSize, 0, SpriteMeshType.FullRect);
        }

        return frames;
    }

    void UpdateGroundTrap(float elapsed)
    {
        if (groundTraps.Count == 0)
            return;

        int frame = elapsed switch
        {
            < 0.08f => 0,
            < 0.55f => 1,
            < 0.72f => 2,
            _ => 3
        };
        if (frame == currentGroundFrame)
            return;

        currentGroundFrame = frame;
        foreach (var renderer in groundTraps)
            renderer.sprite = groundFrames[frame];
    }

    void ShowFootBind()
    {
        if (footBindFrames == null)
            return;

        ClearFootBind();
        GameObject effect = new GameObject("Boss Foot Bind");
        effect.transform.position = playerController.transform.position + FootBindOffset;
        effect.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
        footBind = effect.AddComponent<SpriteRenderer>();
        footBind.sprite = footBindFrames[0];
        footBind.sortingOrder = FootBindMinimumOrder;

        var playerRenderer = playerController.GetComponentInChildren<SpriteRenderer>();
        if (playerRenderer != null)
        {
            footBind.sortingLayerID = playerRenderer.sortingLayerID;
            footBind.sortingOrder = Mathf.Max(footBind.sortingOrder, playerRenderer.sortingOrder + 1);
        }
    }

    void UpdateFootBind()
    {
        if (footBind == null)
            return;

        if (isBindingPlayer)
        {
            footBind.transform.position = playerController.transform.position + FootBindOffset;
            return;
        }

        float opacity = Mathf.Clamp01((footBindReleaseEndTime - Time.time) / FootBindReleaseDuration);
        if (opacity <= 0f)
            ClearFootBind();
        else
            footBind.color = new Color(1f, 1f, 1f, opacity);
    }

    void ClearFootBind()
    {
        if (footBind == null)
            return;

        footBind.gameObject.SetActive(false);
        Destroy(footBind.gameObject);
        footBind = null;
    }

    // 魔法陣・ドロドロを生成
    SpriteRenderer CreateEffect(
        GameObject prefab,
        Vector3 position,
        int sortingOrder,
        Sprite spriteOverride = null)
    {
        GameObject effect = Instantiate(
            prefab,
            position,
            Quaternion.identity
        );

        SpriteRenderer sr =
            effect.GetComponent<SpriteRenderer>();

        if (sr != null && spriteOverride != null)
            sr.sprite = spriteOverride;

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
        return sr;
    }

    // プレイヤーが入っている魔法陣のうち、中心が一番近いものを返す。
    int FindPlayerAreaIndex()
    {
        Vector2 playerPosition = playerController.transform.position;
        float nearestDistance = float.PositiveInfinity;
        int nearestIndex = -1;

        for (int i = 0; i < attackPositions.Count; i++)
        {
            float distance = (playerPosition - (Vector2)attackPositions[i]).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestIndex = i;
            }
        }

        return nearestDistance <= areaRadius * areaRadius ? nearestIndex : -1;
    }

    // 連携バリアで防いだときの吹き飛ばし方向
    // プレイヤーが入っている魔法陣のうち、一番近いものの中心から離れる方向
    Vector2 GetBarrierKnockbackDirection(int areaIndex)
    {
        Vector2 direction = (Vector2)playerController.transform.position - (Vector2)attackPositions[areaIndex];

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
    void ReleasePlayer(bool showReleaseEffect = false)
    {
        if (!isBindingPlayer)
            return;

        if (playerController != null)
        {
            playerController.SetBossMovementLocked(false);
        }

        isBindingPlayer = false;
        if (showReleaseEffect && footBind != null)
        {
            footBind.sprite = footBindFrames[1];
            footBindReleaseEndTime = Time.time + FootBindReleaseDuration;
        }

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
    void ClearEffectObjects()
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
        warningSigils.Clear();
        groundTraps.Clear();
        ClearFootBind();
    }

    void ClearEffects()
    {
        ClearEffectObjects();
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

        DestroyEffectFrames(groundFrames);
        DestroyEffectFrames(footBindFrames);
    }

    static void DestroyEffectFrames(Sprite[] frames)
    {
        if (frames == null)
            return;

        foreach (Sprite frame in frames)
            Destroy(frame);
    }
}
