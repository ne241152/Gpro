using System.Collections;
using UnityEngine;

public class BossDDoSGAttack : MonoBehaviour
{
    [Header("巨大G攻撃のPrefab")]
    public GameObject ddosGPrefab;

    [Header("攻撃範囲")]
    public float attackWidth = 20f;

    private BossController bossController;
    private EnemyHealth enemyHealth;
    private WizardPlayerController playerController;

    private GameObject currentEffect;

    private bool isAttacking;
    private Coroutine attackRoutine;

    public bool IsAttacking => isAttacking;

    void Awake()
    {
        bossController = GetComponent<BossController>();
        enemyHealth = GetComponent<EnemyHealth>();
    }

    void Update()
    {
        // 形態変化中・死亡時は攻撃を中断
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
            ddosGPrefab == null ||
            isAttacking)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f)
            return false;

        // プレイヤーを取得
        if (playerController == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
            {
                playerController =
                    playerObject.GetComponentInParent
                    <WizardPlayerController>();
            }
        }

        if (playerController == null ||
            playerController.hp <= 0)
            return false;

        // Prefabの設定を確認
        DDoSG attack =
            ddosGPrefab.GetComponent<DDoSG>();

        SpriteRenderer sr =
            ddosGPrefab.GetComponent<SpriteRenderer>();

        PolygonCollider2D collider =
            ddosGPrefab.GetComponent<PolygonCollider2D>();

        if (attack == null ||
            sr == null ||
            sr.sprite == null ||
            collider == null ||
            attackWidth <= 0f)
            return false;

        isAttacking = true;

        attackRoutine = StartCoroutine(
            DDoSGAttack()
        );

        return true;
    }

    IEnumerator DDoSGAttack()
    {
        // 攻撃開始時のプレイヤーの位置を保存
        Vector3 center =
            playerController.transform.position;

        // 攻撃中は正面を向く
        bossController.LockFacing(Vector2.zero);

        // 巨大Gを生成
        currentEffect = Instantiate(
            ddosGPrefab,
            center,
            Quaternion.identity
        );

        // 巨大Gにボスの位置を渡す
        DDoSG attack = currentEffect.GetComponent<DDoSG>();

        attack.SetBossPosition(transform.position);

        SpriteRenderer sr =
            currentEffect.GetComponent<SpriteRenderer>();

        // 元の画像の縦横比を維持して拡大
        float scaleFactor =
            attackWidth / sr.sprite.bounds.size.x;

        Vector3 scale = new Vector3(
            scaleFactor,
            scaleFactor,
            1f
        );

        currentEffect.transform.localScale = scale;

        // 画像の中心をプレイヤーの位置に合わせる
        Vector3 offset = Vector3.Scale(
            sr.sprite.bounds.center,
            scale
        );

        currentEffect.transform.position =
            center - offset;

        Debug.Log("ボスのDDoS巨大G攻撃！");

        // 攻撃オブジェクトが消滅するまで待機
        while (currentEffect != null)
        {
            if (ShouldCancelAttack())
                break;

            yield return null;
        }

        FinishAttack();
    }

    // 攻撃を中断する条件
    bool ShouldCancelAttack()
    {
        return bossController == null ||
               enemyHealth == null ||
               bossController.IsTransitioning ||
               enemyHealth.hp <= 0f ||
               playerController == null ||
               playerController.hp <= 0;
    }

    // 攻撃終了
    void FinishAttack()
    {
        if (currentEffect != null)
        {
            currentEffect.SetActive(false);
            Destroy(currentEffect);
            currentEffect = null;
        }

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
}