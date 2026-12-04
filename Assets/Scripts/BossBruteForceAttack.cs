using System.Collections;
using UnityEngine;

public class BossBruteForceAttack : MonoBehaviour
{
    // 攻撃の種類
    public enum AttackType
    {
        Fan,
        Random
    }

    [Header("弾のPrefab")]
    public GameObject bulletPrefab;

    [Header("扇状弾幕攻撃")]
    public int bulletCount = 7;
    public float spreadAngle = 120f;

    [Header("第二形態の扇状弾幕攻撃")]
    public int secondPhaseBulletCount = 11;
    public float secondPhaseSpreadAngle = 180f;

    [Header("全方位連射攻撃")]
    public float randomFireInterval = 0.1f;
    public float randomFireDuration = 3f;

    private BossController bossController;
    private EnemyHealth enemyHealth;
    private Transform player;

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

    // Managerから指示を受けて攻撃を開始
    public bool TryStartAttack(AttackType attackType)
    {
        if (!isActiveAndEnabled ||
            bossController == null ||
            enemyHealth == null ||
            bulletPrefab == null)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f ||
            isAttacking)
            return false;

        // プレイヤーを取得
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player == null)
            return false;

        isAttacking = true;

        attackRoutine = StartCoroutine(
            ExecuteAttack(attackType)
        );

        return true;
    }

    // 攻撃の種類に応じて処理を実行
    IEnumerator ExecuteAttack(AttackType attackType)
    {
        switch (attackType)
        {
            case AttackType.Fan:

                FanAttack();

                // 1フレーム待ってから攻撃終了
                yield return null;

                break;

            case AttackType.Random:

                yield return RandomAttack();

                break;
        }

        FinishAttack();
    }

    // 扇状弾幕攻撃
    void FanAttack()
    {
        Vector2 direction =
            ((Vector2)player.position -
             (Vector2)transform.position).normalized;

        if (direction == Vector2.zero)
            direction = Vector2.right;

        // 現在の形態に応じた弾数
        int count = Mathf.Max(1,
            bossController.IsSecondPhase
                ? secondPhaseBulletCount
                : bulletCount
        );

        // 現在の形態に応じた発射角度
        float currentSpreadAngle = bossController.IsSecondPhase
            ? secondPhaseSpreadAngle
            : spreadAngle;

        for (int i = 0; i < count; i++)
        {
            float angle = count == 1
                ? 0f
                : -currentSpreadAngle / 2f +
                currentSpreadAngle / (count - 1) * i;

            Vector2 bulletDirection =
                Quaternion.Euler(0f, 0f, angle)
                * direction;

            SpawnBullet(bulletDirection);
        }

        Debug.Log("ボスの扇状弾幕攻撃！");
    }

    // 全方位連射攻撃
    IEnumerator RandomAttack()
    {
        Debug.Log("ボスの全方位連射攻撃！");

        float elapsed = 0f;

        float interval =
            Mathf.Max(0.01f, randomFireInterval);

        while (elapsed < randomFireDuration)
        {
            if (bossController.IsTransitioning ||
                enemyHealth.hp <= 0f)
                yield break;

            float angle = Random.Range(0f, 360f);

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle)
                * Vector2.right;

            SpawnBullet(direction);

            yield return new WaitForSeconds(interval);

            elapsed += interval;
        }
    }

    // 弾を生成
    void SpawnBullet(Vector2 direction)
    {
        GameObject bullet = Instantiate(
            bulletPrefab,
            transform.position,
            Quaternion.identity
        );

        BossBullet bossBullet =
            bullet.GetComponent<BossBullet>();

        if (bossBullet != null)
        {
            bossBullet.SetDirection(direction);
        }
    }

    // 攻撃終了
    void FinishAttack()
    {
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