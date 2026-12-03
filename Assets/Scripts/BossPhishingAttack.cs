using System.Collections;
using UnityEngine;

public class BossPhishingAttack : MonoBehaviour
{
    [Header("偽アイテムのPrefab")]
    public GameObject[] fakeItemPrefabs;

    [Header("生成設定")]
    public int itemCount = 7;
    public float minSpawnDistance = 2f;
    public float maxSpawnDistance = 10f;

    [Header("第二形態の生成設定")]
    public int secondPhaseItemCount = 10;
    public float secondPhaseMinSpawnDistance = 2f;
    public float secondPhaseMaxSpawnDistance = 13f;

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

        // 形態変化中・死亡時は攻撃を中断
        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f)
        {
            CancelAttack();
        }
    }

    public bool TryStartAttack()
    {
        if (!isActiveAndEnabled ||
            bossController == null ||
            enemyHealth == null ||
            isAttacking)
            return false;

        if (bossController.IsTransitioning ||
            enemyHealth.hp <= 0f ||
            Time.timeScale == 0f)
            return false;

        if (fakeItemPrefabs == null ||
            fakeItemPrefabs.Length == 0)
            return false;

        foreach (GameObject prefab in fakeItemPrefabs)
        {
            if (prefab == null)
                return false;
        }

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
            PhishingAttack()
        );

        return true;
    }

    IEnumerator PhishingAttack()
    {
        Vector2 center = player.position;

        // 現在の形態に応じた生成数
        int currentItemCount = bossController.IsSecondPhase
            ? secondPhaseItemCount
            : itemCount;

        // 現在の形態に応じた最小生成距離
        float currentMinSpawnDistance = bossController.IsSecondPhase
            ? secondPhaseMinSpawnDistance
            : minSpawnDistance;

        // 現在の形態に応じた最大生成距離
        float currentMaxSpawnDistance = bossController.IsSecondPhase
            ? secondPhaseMaxSpawnDistance
            : maxSpawnDistance;

        for (int i = 0; i < currentItemCount; i++)
        {
            // ランダムな角度を取得
            float angle = Random.Range(0f, 360f);

            Vector2 direction =
                Quaternion.Euler(0f, 0f, angle)
                * Vector2.right;

            // プレイヤーからの距離を決定
            float distance = Random.Range(
                currentMinSpawnDistance,
                currentMaxSpawnDistance
            );

            Vector2 spawnPosition =
                center + direction * distance;

            // 偽アイテムをランダムに選択
            int index = Random.Range(
                0, fakeItemPrefabs.Length
            );

            Instantiate(
                fakeItemPrefabs[index],
                spawnPosition,
                Quaternion.identity
            );
        }

        Debug.Log("ボスのフィッシング攻撃！");

        yield return null;

        FinishAttack();
    }

    void FinishAttack()
    {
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
}