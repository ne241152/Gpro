using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossLaserAttack : MonoBehaviour
{
    private const float RadialBeamVisualWidthRate = 0.65f;

    [Header("レーザーのPrefab")]
    public GameObject laserPrefab;

    [Header("攻撃の設定")]
    public int laserCount = 6;
    public float laserLength = 8f;
    public float laserWidth = 0.7f;
    public float startOffset = 0.7f;
    public int damage = 15;

     // 当たり判定の幅の倍率
    [Range(0.1f, 1f)]
    public float hitboxWidthRate = 0.5f;

    [Header("第二形態の攻撃設定")]
    public int secondPhaseDamage = 25;
    public float secondPhaseWarningTime = 1f;
    public int secondPhaseLaserCount = 8;
    public float secondPhaseLaserLength = 15f;

    [Header("演出時間")]
    public float warningTime = 1.5f;
    public float laserDuration = 1f;

    [Header("攻撃予告の色")]
    public Color warningColor =
        new Color(1f, 0f, 0f, 0.25f);

    [Header("表示順")]
    public int warningOrder = 8;
    public int laserOrder = 9;

    [Header("デバッグ設定")]
    public bool showHitbox = true;

    [Header("連携バリアで防いだときの吹き飛ばし")]
    public float barrierKnockbackDistance = 1.5f;
    // ボスから離れる方向を、レーザーの線から外れる側へ傾ける角度
    [Range(0f, 90f)] public float barrierKnockbackSideAngle = 30f;

    private BossController bossController;
    private BossTeleport bossTeleport;
    private BossAreaAttack bossAreaAttack;
    private EnemyHealth enemyHealth;

    private PlayerHealth playerHealth;

    private bool isAttacking;
    private Coroutine attackRoutine;

    private Sprite warningSprite;
    private readonly BossLaserVisual laserVisual = new();

    private List<GameObject> effects =
        new List<GameObject>();

    public bool IsAttacking => isAttacking;

    void Awake()
    {
        bossController = GetComponent<BossController>();
        bossTeleport = GetComponent<BossTeleport>();
        bossAreaAttack = GetComponent<BossAreaAttack>();
        enemyHealth = GetComponent<EnemyHealth>();

        // 攻撃予告用の白い画像をUnity内で生成
        Texture2D texture = Texture2D.whiteTexture;

        warningSprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            texture.width
        );

        laserVisual.Load();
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
        }
    }

    // Managerから指示を受けてレーザー攻撃を開始
    public bool TryStartAttack()
    {
        if (!isActiveAndEnabled ||
            bossController == null ||
            enemyHealth == null)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f ||
            isAttacking ||
            laserPrefab == null)
            return false;

        // 瞬間移動中は攻撃しない
        if (bossTeleport != null &&
            bossTeleport.IsTeleporting)
            return false;

        // 範囲攻撃中は攻撃しない
        if (bossAreaAttack != null &&
            bossAreaAttack.IsAttacking)
            return false;

        // プレイヤーを取得
        if (playerHealth == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                playerHealth =
                    playerObject.GetComponentInParent
                    <PlayerHealth>();
            }
        }

        if (playerHealth == null)
            return false;

        isAttacking = true;

        attackRoutine = StartCoroutine(
            LaserAttack()
        );

        return true;
    }

    IEnumerator LaserAttack()
    {
        int count = Mathf.Max(1,
            bossController.IsSecondPhase
                ? secondPhaseLaserCount
                : laserCount
        );

        float currentLaserLength = bossController.IsSecondPhase
            ? secondPhaseLaserLength
            : laserLength;

        float currentLaserWidth = laserWidth;

        // 現在の形態に応じた攻撃設定
        int currentDamage = bossController.IsSecondPhase
        ? secondPhaseDamage
        : damage;

        float currentWarningTime = bossController.IsSecondPhase
            ? secondPhaseWarningTime
            : warningTime;

        // 元の画像の縦横比からレーザーの太さを計算
        SpriteRenderer laserRenderer =
            laserPrefab.GetComponent<SpriteRenderer>();

        if (laserRenderer != null &&
            laserRenderer.sprite != null)
        {
            Vector3 size = laserRenderer.sprite.bounds.size;

            currentLaserWidth = laserLength * size.y / size.x;
        }

        // 攻撃開始時のボスの位置を保存
        Vector3 origin = transform.position;

        // 攻撃するたびに角度を少し変える
        float baseAngle = Random.Range(0f, 360f);

        Vector3[] centers = new Vector3[count];
        float[] angles = new float[count];

        // 攻撃中は正面を向く
        bossController.LockFacing(Vector2.zero);

        // ① 赤い攻撃予告を表示
        for (int i = 0; i < count; i++)
        {
            float angle =
                baseAngle + i * (360f / count);

            float rad = angle * Mathf.Deg2Rad;

            Vector3 direction = new Vector3(
                Mathf.Cos(rad),
                Mathf.Sin(rad),
                0f
            );

            Vector3 center = origin + direction *
                (startOffset + currentLaserLength / 2f);

            centers[i] = center;
            angles[i] = angle;

            CreateWarning(
                center,
                angle,
                currentLaserLength,
                currentLaserWidth
            );
        }

        yield return new WaitForSeconds(currentWarningTime);
        
        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f)
        {
            FinishAttack();
            yield break;
        }

        // ② 赤い攻撃予告を消す
        ClearEffects();

        // ③ 同じ位置にレーザーを表示
        for (int i = 0; i < count; i++)
        {
            CreateLaser(
                centers[i],
                angles[i],
                currentLaserLength,
                currentLaserWidth
            );
        }

        if (laserVisual.HasFrames)
            yield return laserVisual.PlayStartup();

        // ④ 全長になったレーザーのダメージ判定
        float elapsed = 0f;
        bool hasHitPlayer = false;
        bool advancedLaserFrame = false;
        laserVisual.ShowFullBeam();

        while (elapsed < laserDuration)
        {
            if (bossController.IsTransitioning ||
                enemyHealth.hp <= 0f)
                break;

            if (Time.timeScale > 0f)
            {
                // 1回の攻撃につきダメージは最大1回
                if (!hasHitPlayer && playerHealth != null)
                {
                    for (int i = 0; i < count; i++)
                    {
                        if (CheckPlayerHit(
                            centers[i],
                            angles[i],
                            currentLaserLength,
                            currentLaserWidth))
                        {
                            hasHitPlayer = true;

                            WizardPlayerController controller =
                                playerHealth.GetComponent<WizardPlayerController>();

                            int beforeHp = controller != null
                                ? controller.hp
                                : playerHealth.currentHp;

                            // 現在の形態に応じたダメージを与える
                            playerHealth.TakeBossDamage(
                                currentDamage,
                                GetBarrierKnockbackDirection(centers[i], angles[i]),
                                barrierKnockbackDistance);

                            int afterHp = controller != null
                                ? controller.hp
                                : playerHealth.currentHp;

                            Debug.Log(
                                    "ボスのレーザーが命中！" +
                                " 設定ダメージ: " + currentDamage +
                                " / HP: " + beforeHp + " → " + afterHp
                            );

                            break;
                        }
                    }
                }

                elapsed += Time.deltaTime;
            }

            yield return null;

            if (!advancedLaserFrame && elapsed >= laserDuration * BossLaserVisual.FullBeamPulseStart && elapsed < laserDuration)
            {
                laserVisual.ShowFullBeamPulse();
                advancedLaserFrame = true;
            }
        }

        if (laserVisual.HasFrames && !bossController.IsTransitioning && enemyHealth.hp > 0f)
            yield return laserVisual.PlayAfterglow();

        // ⑤ 攻撃終了
        FinishAttack();
    }

    // 赤い攻撃予告を作成
    void CreateWarning(
        Vector3 center,
        float angle,
        float currentLaserLength,
        float currentLaserWidth)
    {
        GameObject warning =
            new GameObject("LaserWarning");

        warning.transform.position = center;

        warning.transform.rotation =
            Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sr =
            warning.AddComponent<SpriteRenderer>();

        sr.sprite = warningSprite;
        sr.color = warningColor;
        sr.sortingOrder = warningOrder;

        SpriteRenderer laserRenderer =
            laserPrefab.GetComponent<SpriteRenderer>();

        if (laserRenderer != null)
        {
            sr.sharedMaterial =
                laserRenderer.sharedMaterial;

            sr.sortingLayerID =
                laserRenderer.sortingLayerID;
        }

        warning.transform.localScale = new Vector3(
            currentLaserLength / warningSprite.bounds.size.x,
            (currentLaserWidth * hitboxWidthRate) / warningSprite.bounds.size.y,
            1f
        );

        effects.Add(warning);
    }

    // レーザーの画像を表示
    void CreateLaser(
        Vector3 center,
        float angle,
        float currentLaserLength,
        float currentLaserWidth)
    {
        Quaternion rotation =
            Quaternion.Euler(0f, 0f, angle);

        GameObject laser = Instantiate(
            laserPrefab,
            center,
            rotation
        );

        SpriteRenderer sr =
            laser.GetComponent<SpriteRenderer>();

        if (sr != null && sr.sprite != null)
        {
            sr.sortingOrder = laserOrder;
            laserVisual.Register(sr);

            Vector3 size = sr.sprite.bounds.size;

            // 放射状のビームは発射口付近で光が重ならないよう、表示幅を絞る。
            // 予告と当たり判定には引き続き currentLaserWidth を使う。
            Vector3 scale = new Vector3(
                currentLaserLength / size.x,
                currentLaserWidth * RadialBeamVisualWidthRate / size.y,
                1f
            );

            laser.transform.localScale = scale;

            // 画像の中心と攻撃範囲を合わせる
            Vector3 offset = Vector3.Scale(
                sr.sprite.bounds.center,
                scale
            );

            laser.transform.position =
                center - rotation * offset;
        }

        effects.Add(laser);
    }

    // プレイヤーがレーザーの範囲内にいるか確認
    bool CheckPlayerHit(
        Vector3 center,
        float angle,
        float currentLaserLength,
        float currentLaserWidth)
    {
        if (playerHealth == null)
            return false;

        // 当たり判定の幅を縮小する
        currentLaserWidth *= hitboxWidthRate;
        
        // 当たり判定の可視化
        if (showHitbox)
        {
            DrawHitbox(
                center,
                angle,
                currentLaserLength,
                currentLaserWidth
            );
        }

        // Triggerも含めてColliderを検出する
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = true;
        filter.useLayerMask = false;
        filter.useDepth = false;

        List<Collider2D> hits = new List<Collider2D>();

        Physics2D.OverlapBox(
            center,
            new Vector2(currentLaserLength, currentLaserWidth),
            angle,
            filter,
            hits
        );

        foreach (Collider2D hit in hits)
        {
            PlayerHealth health =
                hit.GetComponentInParent<PlayerHealth>();

            if (health != null && health == playerHealth)
            {
                return true;
            }
        }

        // Colliderで検出できなかった場合は
        // プレイヤーの座標からも判定する
        Vector2 playerPosition =
            playerHealth.transform.position;

        Vector2 difference =
            playerPosition - (Vector2)center;

        Vector2 localPosition =
            Quaternion.Euler(0f, 0f, -angle)
            * difference;

        bool insideLength =
            Mathf.Abs(localPosition.x) <= currentLaserLength / 2f;

        bool insideWidth =
            Mathf.Abs(localPosition.y) <= currentLaserWidth / 2f;

        return insideLength && insideWidth;
    }

    // 当たり判定を緑色の枠で表示
    void DrawHitbox(
        Vector3 center,
        float angle,
        float length,
        float width)
    {
        Quaternion rotation =
            Quaternion.Euler(0f, 0f, angle);

        Vector3 topLeft = center + rotation *
            new Vector3(-length / 2f, width / 2f, 0f);

        Vector3 topRight = center + rotation *
            new Vector3(length / 2f, width / 2f, 0f);

        Vector3 bottomLeft = center + rotation *
            new Vector3(-length / 2f, -width / 2f, 0f);

        Vector3 bottomRight = center + rotation *
            new Vector3(length / 2f, -width / 2f, 0f);

        Debug.DrawLine(topLeft, topRight, Color.green);
        Debug.DrawLine(topRight, bottomRight, Color.green);
        Debug.DrawLine(bottomRight, bottomLeft, Color.green);
        Debug.DrawLine(bottomLeft, topLeft, Color.green);
    }

    // 連携バリアで防いだときの吹き飛ばし方向
    // ボスから離れる方向（レーザーに沿った方向）を、プレイヤーがいる側へ傾ける
    Vector2 GetBarrierKnockbackDirection(Vector3 laserCenter, float laserAngle)
    {
        Vector2 along = Quaternion.Euler(0f, 0f, laserAngle) * Vector2.right;
        Vector2 side = new Vector2(-along.y, along.x);

        Vector2 fromCenter =
            (Vector2)playerHealth.transform.position -
            (Vector2)laserCenter;

        // プレイヤーが中心線のどちら側にいるか（線上ならランダム）
        float sideSign = Vector2.Dot(fromCenter, side);
        if (Mathf.Approximately(sideSign, 0f))
            sideSign = Random.value < 0.5f ? -1f : 1f;

        float rad = barrierKnockbackSideAngle * Mathf.Deg2Rad;
        return along * Mathf.Cos(rad) + side * Mathf.Sign(sideSign) * Mathf.Sin(rad);
    }

    // 攻撃エフェクトをすべて削除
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
        laserVisual.ClearRenderers();
    }

    void FinishAttack()
    {
        ClearEffects();

        if (bossController != null)
            bossController.UnlockFacing();

        isAttacking = false;
        attackRoutine = null;
    }

    public void CancelAttack()
    {
        if (!isAttacking)
            return;

        if (attackRoutine != null)
            StopCoroutine(attackRoutine);

        FinishAttack();
    }

    void OnDisable()
    {
        CancelAttack();
    }

    void OnDestroy()
    {
        ClearEffects();

        if (warningSprite != null)
            Destroy(warningSprite);

        laserVisual.Dispose();
    }
}

// 通常レーザーとDDoS直線攻撃で発射・維持・消滅の見せ方を揃える。
internal sealed class BossLaserVisual
{
    public const float FullBeamPulseStart = 0.75f;

    private readonly List<SpriteRenderer> renderers = new();
    private Sprite[] frames;

    public bool HasFrames => frames != null;

    public void Load()
    {
        Texture2D sheet = Resources.Load<Texture2D>("BossLaserSheet");
        if (sheet == null || sheet.width != 2172 || sheet.height != 724)
            return;

        int[] muzzlePositions = { 52, 38, 43, 45, 49, 51 };
        frames = new Sprite[muzzlePositions.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            // 発射口を揃え、上下の透明な余白を除いて表示する。
            frames[i] = Sprite.Create(
                sheet,
                new Rect(i * 362, 300, 362, 112),
                new Vector2((181f + muzzlePositions[i] - 43f) / 362f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect
            );
        }
    }

    public void Register(SpriteRenderer renderer)
    {
        if (!HasFrames)
            return;

        renderer.sprite = frames[2];
        renderers.Add(renderer);
    }

    public IEnumerator PlayStartup()
    {
        ShowFrame(0);
        yield return new WaitForSeconds(0.015f);
        ShowFrame(1);
        yield return new WaitForSeconds(0.025f);
    }

    public void ShowFullBeam() => ShowFrame(2);

    public void ShowFullBeamPulse() => ShowFrame(3);

    public IEnumerator PlayAfterglow()
    {
        ShowFrame(4);
        yield return new WaitForSeconds(0.025f);
        ShowFrame(5);
        yield return new WaitForSeconds(0.035f);
    }

    private void ShowFrame(int frame)
    {
        if (!HasFrames)
            return;

        foreach (SpriteRenderer renderer in renderers)
        {
            if (renderer != null)
                renderer.sprite = frames[frame];
        }
    }

    public void ClearRenderers() => renderers.Clear();

    public void Dispose()
    {
        if (!HasFrames)
            return;

        foreach (Sprite frame in frames)
            Object.Destroy(frame);
    }
}
