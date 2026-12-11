using System.Collections;
using UnityEngine;

// 魔法使いの通常攻撃：一番近い敵に、弾を連続で撃つ（初期設定は2連）。
// 弾のプレハブと攻撃力はコントローラー（WizardPlayerController）の設定を使う。
public class BulletBasicAttack : BasicAttack
{
    [Header("連続で撃つ設定")]
    [Tooltip("1回の攻撃で撃つ弾の数")]
    [Min(1)] public int bulletCount = 2;
    [Tooltip("連続で撃つ弾と弾の間の時間（秒）")]
    [Min(0f)] public float burstInterval = 0.1f;
    public float bulletSpeed = 10f;

    public override void Fire(Vector3 origin, float opacity, float damageMultiplier = 1f)
    {
        if (player == null || player.bulletPrefab == null) return;

        // 1発目はすぐに撃つ。見つからなければ攻撃しない
        if (!Shoot(origin, opacity, damageMultiplier)) return;
        if (bulletCount > 1) StartCoroutine(BurstRoutine(origin, opacity, damageMultiplier));
    }

    // 2発目以降：撃った本人（本体または分身）の位置からのずれを保ったまま、間を空けて撃つ
    IEnumerator BurstRoutine(Vector3 origin, float opacity, float damageMultiplier)
    {
        Vector3 offset = origin - transform.position;
        for (int i = 1; i < bulletCount; i++)
        {
            yield return new WaitForSeconds(burstInterval);
            if (this == null || player == null) yield break;
            Shoot(transform.position + offset, opacity, damageMultiplier);
        }
    }

    // その時点で一番近い敵へ1発撃つ。撃てたら true
    bool Shoot(Vector3 origin, float opacity, float damageMultiplier)
    {
        GameObject nearest = null;
        float minDist = Mathf.Infinity;
        foreach (var e in GameObject.FindGameObjectsWithTag("Enemy")) {
            float dist = Vector2.Distance(origin, e.transform.position);
            if (dist < minDist) { minDist = dist; nearest = e; }
        }
        if (nearest == null) return false;

        GameObject b = Instantiate(player.bulletPrefab, origin, Quaternion.identity);
        SpectralAppearance.Apply(b, opacity);
        b.GetComponent<Bullet>().damage = player.EffectiveAttackPower * damageMultiplier;
        b.GetComponent<Bullet>().isWizardAttack = true;
        Vector2 dir = (nearest.transform.position - origin).normalized;
        b.GetComponent<Rigidbody2D>().linearVelocity = dir * bulletSpeed;
        return true;
    }
}
