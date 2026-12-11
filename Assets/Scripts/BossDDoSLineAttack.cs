using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossDDoSLineAttack : MonoBehaviour
{
    [Header("レーザーのPrefab")]
    public GameObject laserPrefab;

    [Header("攻撃の設定")]
    public float laserLength = 30f;
    public float laserWidth = 2f;
    public float startOffset = 0f;
    public int damage = 20;

    [Header("第二形態の攻撃設定")]
    public float secondPhaseLaserWidth = 3f;

    [Header("当たり判定の設定")]
    [Range(0.1f, 1f)]
    public float hitboxWidthRate = 0.5f;

    public bool showHitbox = true;

    [Header("バリア防御時の設定")]
    [Min(0f)]
    public float barrierKnockbackDistance = 1.5f;

    [Range(0f, 90f)]
    public float barrierKnockbackSideAngle = 30f;

    [Header("演出時間")]
    public float warningTime = 1.2f;
    public float laserDuration = 0.3f;

    [Header("攻撃予告の色")]
    public Color warningColor =
        new Color(1f, 0f, 0f, 0.25f);

    [Header("表示順")]
    public int warningOrder = 8;
    public int laserOrder = 9;

    private BossController bossController;
    private EnemyHealth enemyHealth;
    private PlayerHealth playerHealth;
    private WizardPlayerController playerController;

    private bool isAttacking;
    private Coroutine attackRoutine;

    private Sprite warningSprite;
    private readonly BossLaserVisual laserVisual = new();

    private List<GameObject> effects =
        new List<GameObject>();

    private List<Collider2D> hits =
        new List<Collider2D>();

    public bool IsAttacking => isAttacking;

    void Awake()
    {
        bossController = GetComponent<BossController>();
        enemyHealth = GetComponent<EnemyHealth>();

        // 攻撃予告用の白い画像を生成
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
        if (isAttacking && ShouldCancelAttack())
        {
            CancelAttack();
        }
    }

    // Managerから攻撃開始の指示を受ける
    public bool TryStartAttack()
    {
        if (!isActiveAndEnabled ||
            bossController == null ||
            enemyHealth == null ||
            laserPrefab == null ||
            isAttacking)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f)
            return false;

        // レーザー画像が設定されているか確認
        SpriteRenderer laserRenderer =
            laserPrefab.GetComponent<SpriteRenderer>();

        if (laserRenderer == null ||
            laserRenderer.sprite == null)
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
                    playerObject.GetComponentInParent<PlayerHealth>();

                playerController =
                    playerObject.GetComponentInParent<WizardPlayerController>();
            }
        }

        if (playerHealth == null ||
            playerController == null ||
            playerController.hp <= 0)
            return false;

        isAttacking = true;

        attackRoutine = StartCoroutine(
            DDoSLineAttack()
        );

        return true;
    }

    IEnumerator DDoSLineAttack()
    {
        // 現在の形態に応じたビームの太さ
        float currentLaserWidth = bossController.IsSecondPhase
            ? secondPhaseLaserWidth
            : laserWidth;

        // 攻撃開始時のボスの位置
        Vector3 origin = transform.position;

        // プレイヤーの方向を取得
        Vector2 direction =
            ((Vector2)playerHealth.transform.position -
             (Vector2)origin).normalized;

        if (direction == Vector2.zero)
            direction = Vector2.right;

        // 攻撃方向の角度を計算
        float angle = Mathf.Atan2(
            direction.y,
            direction.x
        ) * Mathf.Rad2Deg;

        // 攻撃範囲の中心を計算
        Vector3 center = origin + (Vector3)direction *
            (startOffset + laserLength / 2f);

        // 攻撃中はプレイヤーの方向を向く
        bossController.LockFacing(direction);

        // ① 攻撃予告を表示
        CreateWarning(center, angle, currentLaserWidth);

        Debug.Log("DDoS直線攻撃の予告開始！");

        yield return new WaitForSeconds(warningTime);

        if (ShouldCancelAttack())
        {
            FinishAttack();
            yield break;
        }

        // ② 攻撃予告を削除
        ClearEffects();

        // ③ 同じ位置にレーザーを表示
        CreateLaser(center, angle, currentLaserWidth);

        if (laserVisual.HasFrames)
            yield return laserVisual.PlayStartup();

        // ④ 全長になったビームのダメージ判定
        float elapsed = 0f;
        bool hasHitPlayer = false;
        bool advancedLaserFrame = false;
        laserVisual.ShowFullBeam();

        while (elapsed < laserDuration)
        {
            if (ShouldCancelAttack())
                break;

            if (Time.timeScale > 0f)
            {
                if (!hasHitPlayer &&
                    CheckPlayerHit(center, angle, currentLaserWidth))
                {
                    hasHitPlayer = true;

                    playerHealth.TakeBossDamage(
                        damage,
                        GetBarrierKnockbackDirection(center, angle),
                        barrierKnockbackDistance
                    );

                    Debug.Log(
                        "DDoS直線攻撃が命中！"
                    );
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

        if (laserVisual.HasFrames && !ShouldCancelAttack())
            yield return laserVisual.PlayAfterglow();

        // ⑤ 攻撃終了
        FinishAttack();
    }

    // 攻撃予告を作成
    void CreateWarning(
        Vector3 center,
        float angle,
        float currentLaserWidth)
    {
        GameObject warning =
            new GameObject("DDoSLineWarning");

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

        sr.sharedMaterial =
            laserRenderer.sharedMaterial;

        sr.sortingLayerID =
            laserRenderer.sortingLayerID;

        warning.transform.localScale = new Vector3(
            laserLength / warningSprite.bounds.size.x,
            (currentLaserWidth * hitboxWidthRate)
                / warningSprite.bounds.size.y,
            1f
        );

        effects.Add(warning);
    }

    // レーザー画像を表示
    void CreateLaser(
        Vector3 center,
        float angle,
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

        sr.sortingOrder = laserOrder;
        laserVisual.Register(sr);

        Vector3 size = sr.sprite.bounds.size;

        // 長さと幅を個別に調整
        Vector3 scale = new Vector3(
            laserLength / size.x,
            currentLaserWidth / size.y,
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

        effects.Add(laser);
    }

    // プレイヤーとの当たり判定
    bool CheckPlayerHit(
        Vector3 center,
        float angle,
        float currentLaserWidth)
    {
        if (playerHealth == null)
            return false;
        
        // 当たり判定の幅を調整
        currentLaserWidth *= hitboxWidthRate;

        // 当たり判定を可視化
        if (showHitbox)
        {
            DrawHitbox(
                center,
                angle,
                laserLength,
                currentLaserWidth
            );
        }

        ContactFilter2D filter =
            new ContactFilter2D();

        filter.useTriggers = true;
        filter.useLayerMask = false;
        filter.useDepth = false;

        hits.Clear();

        Physics2D.OverlapBox(
            center,
            new Vector2(laserLength, currentLaserWidth),
            angle,
            filter,
            hits
        );

        foreach (Collider2D hit in hits)
        {
            PlayerHealth health =
                hit.GetComponentInParent<PlayerHealth>();

            if (health != null &&
                health == playerHealth)
            {
                return true;
            }
        }

        // Colliderで検出できなかった場合の座標判定
        Vector2 playerPosition =
            playerHealth.transform.position;

        Vector2 difference =
            playerPosition - (Vector2)center;

        Vector2 localPosition =
            Quaternion.Euler(0f, 0f, -angle)
            * difference;

        bool insideLength =
            Mathf.Abs(localPosition.x) <= laserLength / 2f;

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

    // バリア防御時の吹き飛ばし方向を計算
    Vector2 GetBarrierKnockbackDirection(
        Vector3 laserCenter,
        float laserAngle)
    {
        // レーザーの進行方向
        Vector2 along =
            Quaternion.Euler(0f, 0f, laserAngle)
            * Vector2.right;

        // レーザーに対して垂直な方向
        Vector2 side = new Vector2(-along.y, along.x);

        // レーザーの中心からプレイヤーへの方向
        Vector2 fromCenter =
            (Vector2)playerHealth.transform.position
            - (Vector2)laserCenter;

        // プレイヤーがレーザーのどちら側にいるか判定
        float sideSign = Vector2.Dot(fromCenter, side);

        // 中心線上にいる場合はランダムに方向を決める
        if (Mathf.Approximately(sideSign, 0f))
            sideSign = Random.value < 0.5f ? -1f : 1f;

        float rad =
            barrierKnockbackSideAngle * Mathf.Deg2Rad;

        return along * Mathf.Cos(rad)
            + side * Mathf.Sign(sideSign) * Mathf.Sin(rad);
    }

    // 攻撃を中断する条件
    bool ShouldCancelAttack()
    {
        return bossController == null ||
               enemyHealth == null ||
               bossController.IsTransitioning ||
               enemyHealth.hp <= 0f ||
               playerHealth == null ||
               playerController == null ||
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
        laserVisual.ClearRenderers();
    }

    // 攻撃終了
    void FinishAttack()
    {
        ClearEffects();

        if (bossController != null)
            bossController.UnlockFacing();

        isAttacking = false;
        attackRoutine = null;
    }

    // 攻撃中断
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