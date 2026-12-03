using UnityEngine;

public class PhishingItem : MonoBehaviour
{
    [Header("偽アイテムの設定")]
    public int damage = 15;
    public float lifeTime = 10f;

    private bool hasTriggered = false;
    private PhishingWarning phishingWarning;

    void Start()
    {
        // 一定時間で消滅
        Destroy(gameObject, lifeTime);
        phishingWarning = FindAnyObjectByType<PhishingWarning>();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasTriggered) return;

        WizardPlayerController player =
            collision.GetComponentInParent<WizardPlayerController>();

        if (player == null) return;

        hasTriggered = true;
        // パスキーの取得状況に応じた通知を表示
        if (phishingWarning != null)
        {
            phishingWarning.Play(player.hasPasskey);
        }

        // パスキーを取得している場合
        if (player.hasPasskey)
        {
            Debug.Log(
                "フィッシング攻撃をパスキーで無効化しました！"
            );
        }
        else
        {
            PlayerHealth playerHealth =
                player.GetComponent<PlayerHealth>();

            if (playerHealth != null)
            {
                playerHealth.TakeDamage(damage, ignoreBarrier: true);
            }

            Debug.Log("偽アイテムによるフィッシング攻撃！");
        }

        Destroy(gameObject);
    }
}