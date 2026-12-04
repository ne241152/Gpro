using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    // 既存Sceneとの互換性のため旧フィールドを保持します。batPrefabは未使用です。
    public GameObject zombiePrefab; 
    public GameObject batPrefab;
    [Header("生成する敵（空なら従来のZombie Prefabを使用）")]
    public GameObject[] enemyPrefabs;

    //ラストのボス用
    [Header("Boss Settings")]
    public GameObject bossPrefab;
    public GameObject bossHpSlider;

    [Min(0f)]
    public float bossStartRemainingTime = 0f;//ボスが出現する残り時間

    public bool IsBossBattle { get; private set; } = false;//ボス戦かを判別する
    private bool bossSpawned = false;
    private AudioClip bossMusic;

    [Header("一度に2体生成する敵")]
    public GameObject doubleSpawnPrefab;

    [System.Serializable]
    public class EnemySpawnPhase
    {
        [Min(0f)] public float startTime;
        public GameObject[] prefabs;
        public int[] populationWeights;
        [Tooltip("0なら共通の上限を使用")]
        [Min(0)] public int maxActiveEnemies;
    }

    [Header("開始からの経過秒ごとの敵（未設定なら上の配列を使用）")]
    public EnemySpawnPhase[] spawnPhases;

    [Header("レベル3取得後の強襲フェーズ")]
    [Min(0f)] public float assaultDelay = 20f;
    [Tooltip("タイマーの残りがこの秒数になったら、3回目のカードや無双モードに関係なく強襲に入る（動かない締め切り）")]
    [Min(0f)] public float forcedAssaultRemainingTime = 60f;
    public EnemySpawnPhase assaultPhase;
    // 強襲に入る条件：タイマーの残りが forcedAssaultRemainingTime 以下になった（無双モード中でも入る）、
    // または3回目のカード選択から assaultDelay 秒たって無双モードが終わった
    public bool IsAssaultActive => HasAssaultPhase && (IsForcedAssaultTime
        || (!IsOneHitKillActive && playerController != null && playerController.Level3AcquiredTime >= 0f
            && Time.time - playerController.Level3AcquiredTime >= assaultDelay));
    bool HasAssaultPhase => assaultPhase != null && assaultPhase.prefabs != null && assaultPhase.prefabs.Length > 0;
    bool IsForcedAssaultTime => !IsBossBattle && gameTime <= forcedAssaultRemainingTime;
    // レベル3取得から強襲開始までの間だけ、既存の敵も含めて一撃で倒せる。
    // Lv4まで行けたご褒美なので、強制的に強襲に入る時刻を過ぎたら（ボス戦を含む）無双モードにはならない。
    public bool IsOneHitKillActive => playerController != null && playerController.Level3AcquiredTime >= 0f
        && Time.time - playerController.Level3AcquiredTime < assaultDelay
        && gameTime > forcedAssaultRemainingTime;
    [Tooltip("強襲中の敵の移動速度の倍率。強くなりきれなかったプレイヤーを倒すための仕組み")]
    [Min(1f)] public float assaultSpeedMultiplier = 1.35f;
    public float EnemyMoveSpeedMultiplier => IsAssaultActive ? assaultSpeedMultiplier : 1f;

    [Header("段階ごとの敵の体力倍率（今は数で難しくしているので、すべて1倍）")]
    [Tooltip("spawnPhases の順（段階1、2、3…）。足りない分は最後の値を使う。ボスには効かない")]
    public float[] phaseHpMultipliers = { 1f, 1f, 1f };
    [Tooltip("強襲中に出る敵の体力倍率")]
    [Min(0.1f)] public float assaultHpMultiplier = 1f;

    public TextMeshProUGUI timerText;
    public UIManager uiManager; 

    public float timeLimit = 120f; // 制限時間（秒）
    [Header("進む方向に敵を出す（一方向に走り続けて逃げ切れないようにする）")]
    [Tooltip("プレイヤーが動いているとき、進む方向の前方に敵を出す確率")]
    [Range(0f, 1f)] public float aheadSpawnChance = 0.7f;
    [Tooltip("前方に出すときの、進む方向からの角度のばらつき（片側）")]
    [Min(0f)] public float aheadSpawnAngle = 60f;
    [Tooltip("この速さ以上で動いているときだけ、前方に出す")]
    [Min(0f)] public float aheadSpawnMinSpeed = 1f;

    [Header("同時に出現できる敵数")]
    [Min(0)] public int maxActiveEnemies = 180;

    private readonly List<GameObject> activeEnemies = new List<GameObject>();
    private Transform player;
    private WizardPlayerController playerController;
    private float spawnTimer = 0f;
    [Header("敵の補充の間隔（秒）")]
    [Min(0.01f)] public float normalSpawnInterval = 0.2f;
    [Min(0.01f)] public float assaultSpawnInterval = 0.1f;
    [Header("無双モード中の敵の出方（敵の割合はその時の段階のまま）")]
    [Tooltip("無双モード中の補充の間隔（秒）。一撃で倒せて画面がすぐ空くので、短くしている")]
    [Min(0.01f)] public float oneHitKillSpawnInterval = 0.07f;
    [Tooltip("無双モード中に同時に出現できる敵数。0以下なら段階の上限を使う")]
    [Min(0)] public int oneHitKillMaxActiveEnemies = 260;
    // プレイヤーの移動の向きと速さ（位置の変化から求め、急な変化はならす）
    private Vector2 playerVelocity;
    private Vector2 lastPlayerPosition;
    private bool hasLastPlayerPosition;
    // Start で制限時間を入れるまでは、強襲の判定に引っかからないよう大きな値にしておく
    private float gameTime = float.MaxValue;

    void Start() {
        gameTime = timeLimit;
        FindPlayer();

        // ボスの出現に間に合うよう、ゲーム開始時にボス戦 BGM を読み込む。
        if (bossPrefab != null)
            bossMusic = Resources.Load<AudioClip>("GameplayMusic/Boss");

        if (bossHpSlider != null)
            bossHpSlider.SetActive(false);
        activeEnemies.AddRange(GameObject.FindGameObjectsWithTag("Enemy"));
        foreach (GameObject enemy in activeEnemies)
            if (enemy.TryGetComponent<EnemyMove>(out var movement)) movement.spawnManager = this;
    }

    void Update()
    {
        if (player == null) {
            FindPlayer();
            return; 
        }

        TrackPlayerMovement();

        //ラスボス戦が始まったら通常のタイマー・スポーン処理を停止
        if (IsBossBattle)
        {
            UpdateBossPreparation();
            return;
        }

        // 足し算から引き算（カウントダウン）に変更
        gameTime -= Time.deltaTime;
        spawnTimer += Time.deltaTime;

        if (timerText != null) {
            // Mathf.CeilToInt で切り上げ表示（0.1秒でも残っていれば 1s と表示）
            int remainingSeconds = Mathf.Max(0, Mathf.CeilToInt(gameTime));
            timerText.text = $"{remainingSeconds / 60:00}:{remainingSeconds % 60:00}";
        }

        //ラスボス登場時間になったらタイマーを切り替える
        if (gameTime <= bossStartRemainingTime)
        {
            gameTime = Mathf.Max(0f, bossStartRemainingTime);

            StartBossBattle();
            return;
        }

        // 強襲フェーズは通常の2倍、無双モードはさらに速く補充する。
        EnemySpawnPhase activePhase = GetActivePhase();
        float spawnInterval = IsOneHitKillActive ? oneHitKillSpawnInterval
            : assaultPhase != null && activePhase == assaultPhase ? assaultSpawnInterval : normalSpawnInterval;
        if (gameTime > 0f && spawnTimer >= spawnInterval) {
            SpawnEnemy();
            spawnTimer = 0f;
        }

        // 0秒以下になったらゲームクリア！
        /*if (gameTime <= 0f) {
            gameTime = 0f; 
            if (timerText != null) timerText.text = "Game Clear!"; 
            
            if (uiManager != null) {
                uiManager.ShowResult(true); 
            } else {
                Time.timeScale = 0;
            }
            enabled = false;
        }*/
    }

    void TrackPlayerMovement()
    {
        Vector2 position = player.position;
        if (hasLastPlayerPosition && Time.deltaTime > 0f)
        {
            Vector2 current = (position - lastPlayerPosition) / Time.deltaTime;
            playerVelocity = Vector2.Lerp(playerVelocity, current, Mathf.Clamp01(Time.deltaTime * 5f));
        }
        lastPlayerPosition = position;
        hasLastPlayerPosition = true;
    }

    // 敵を出す方向。動いているときは、確率で進む方向の前方に出す
    Vector2 SpawnDirection()
    {
        if (playerVelocity.magnitude >= aheadSpawnMinSpeed && Random.value < aheadSpawnChance)
        {
            float baseAngle = Mathf.Atan2(playerVelocity.y, playerVelocity.x) * Mathf.Rad2Deg;
            float angle = (baseAngle + Random.Range(-aheadSpawnAngle, aheadSpawnAngle)) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
        return Random.insideUnitCircle.normalized;
    }

    void FindPlayer()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) {
            player = p.transform;
            playerController = p.GetComponent<WizardPlayerController>();
        }
    }

    public void ReplaceDistantEnemy(GameObject enemy)
    {
        // 遠距離での削除だけを補充する。通常の死亡からは呼ばない。
        if (!activeEnemies.Remove(enemy)) return;
        if (IsBossBattle || !isActiveAndEnabled ||
        gameTime <= 0f || Time.timeScale <= 0f || player == null)
        return;
        SpawnEnemy(1);
    }

    void SpawnEnemy(int maxSpawnCount = int.MaxValue)
    {
        // Reuse the tracked list instead of searching the whole scene on every spawn.
        activeEnemies.RemoveAll(enemy => enemy == null);
        EnemySpawnPhase phase = GetActivePhase();
        int populationLimit = IsOneHitKillActive && oneHitKillMaxActiveEnemies > 0 ? oneHitKillMaxActiveEnemies
            : phase != null && phase.maxActiveEnemies > 0 ? phase.maxActiveEnemies : maxActiveEnemies;
        int remainingSlots = Mathf.Max(0, populationLimit - activeEnemies.Count);
        if (remainingSlots == 0) return;

        GameObject prefab = SelectEnemyPrefab(phase, populationLimit, out int typeSlots);
        if (prefab == null) return;

        int spawnCount = Mathf.Min(prefab == doubleSpawnPrefab ? 8 : 2, remainingSlots, typeSlots);
        spawnCount = Mathf.Min(spawnCount, maxSpawnCount);
        for (int i = 0; i < spawnCount; i++)
        {
            Vector2 spawnPos = (Vector2)player.position + SpawnDirection() * 26f;
            GameObject enemy = Instantiate(prefab, spawnPos, Quaternion.identity);
            activeEnemies.Add(enemy);
            if (enemy.TryGetComponent<EnemyHealth>(out var health))
                health.hp *= EnemyHpMultiplier(phase);
            // 見た目と移動で同じPlayerを参照します。
            if (enemy.TryGetComponent<EnemyMove>(out var movement))
            {
                movement.player = player;
                movement.spawnManager = this;
            }
        }
    }
    float GetSpawnElapsedTime()
    {
        float elapsedTime = timeLimit - gameTime;
        // レベル3取得後は通常フェーズ3まで進める。制限時間は変更しない。
        if (playerController != null && playerController.Level3AcquiredTime >= 0f
            && spawnPhases != null && spawnPhases.Length >= 3 && spawnPhases[2] != null)
            elapsedTime = Mathf.Max(elapsedTime, spawnPhases[2].startTime);
        return elapsedTime;
    }

    void UpdateBossPreparation()
    {
        // レベルアップ画面などで一時停止している間は待機
        if (Time.timeScale == 0f) return;

        // すでにボスが出現している場合は何もしない
        if (bossSpawned) return;

        // フィールドに残っている経験値を取得
        Experience[] remainingExps =
            FindObjectsByType<Experience>(FindObjectsSortMode.None);

        // 経験値が残っている間は待機。
        // 準備開始のあとに出た経験値（倒れる途中の敵が落としたものなど）も集まるよう、毎回引き寄せ直す
        if (remainingExps.Length > 0)
        {
            foreach (Experience exp in remainingExps) exp.StartForceAttract();
            return;
        }

        // すべて回収できたらボスを生成
        SpawnBoss();
    }

    void StartBossBattle()
    {
        if (IsBossBattle) return;

        IsBossBattle = true;

        Debug.Log("ボス戦準備開始！");

        // 通常敵をすべて削除
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");

        foreach (GameObject enemy in enemies)
        {
            Destroy(enemy);
        }
        activeEnemies.Clear();

        // フィールド上のすべての経験値を引き寄せる
        Experience[] exps =
            FindObjectsByType<Experience>(FindObjectsSortMode.None);

        foreach (Experience exp in exps)
        {
            exp.StartForceAttract();
        }

        if (timerText != null)
        {
            timerText.text = "COLLECTING EXP";
        }

        Debug.Log("経験値の回収を開始しました。");
    }

    void SpawnBoss()
    {
        if (bossSpawned) return;

        bossSpawned = true;

        Debug.Log("ボス出現！");

        if (bossHpSlider != null)
            bossHpSlider.SetActive(true);

        if (bossPrefab != null)
        {
            Vector3 bossPosition =
                player.position + new Vector3(0f, 5f, 0f);

            Instantiate(bossPrefab, bossPosition, Quaternion.identity);

            // 経験値の回収が終わり、ボスが実際に登場したタイミングで BGM を切り替える。
            GameplayAudio.PlayMusic(bossMusic);
        }
        else
        {
            Debug.LogWarning("Boss Prefabが設定されていません");
        }

        if (timerText != null)
        {
            timerText.text = "BOSS BATTLE";
        }
    }

    GameObject[] GetSpawnPrefabs(float elapsedTime)
    {
        // 時間帯の指定がない既存Sceneは従来どおり生成します。
        if (spawnPhases == null || spawnPhases.Length == 0)
            return enemyPrefabs;

        EnemySpawnPhase activePhase = null;
        foreach (EnemySpawnPhase phase in spawnPhases)
        {
            if (phase == null || phase.startTime > elapsedTime) continue;
            if (activePhase == null || phase.startTime >= activePhase.startTime)
                activePhase = phase;
        }
        return activePhase != null ? activePhase.prefabs : null;
    }

    // 今の段階で出す敵の体力倍率
    float EnemyHpMultiplier(EnemySpawnPhase phase)
    {
        if (phase == null) return 1f;
        if (phase == assaultPhase) return assaultHpMultiplier;
        if (spawnPhases == null || phaseHpMultipliers == null || phaseHpMultipliers.Length == 0) return 1f;
        int index = System.Array.IndexOf(spawnPhases, phase);
        if (index < 0) return 1f;
        return Mathf.Max(0.1f, phaseHpMultipliers[Mathf.Min(index, phaseHpMultipliers.Length - 1)]);
    }

    EnemySpawnPhase GetActivePhase()
    {
        // 追加カードの選択では開始時刻を更新しない。メニュー中はゲーム時間も止まる。
        if (IsAssaultActive)
            return assaultPhase;

        EnemySpawnPhase activePhase = null;
        if (spawnPhases != null)
        {
            foreach (EnemySpawnPhase phase in spawnPhases)
                if (phase != null && phase.startTime <= GetSpawnElapsedTime()
                    && (activePhase == null || phase.startTime >= activePhase.startTime))
                    activePhase = phase;
        }
        return activePhase;
    }

    GameObject SelectEnemyPrefab(EnemySpawnPhase activePhase, int populationLimit, out int typeSlots)
    {
        typeSlots = populationLimit;
        if (activePhase != null && activePhase.prefabs != null
            && activePhase.populationWeights != null
            && activePhase.populationWeights.Length == activePhase.prefabs.Length)
        {
            int totalWeight = 0;
            foreach (int weight in activePhase.populationWeights) totalWeight += Mathf.Max(0, weight);
            if (totalWeight <= 0) return null;

            // 累積割合で丸め、種類ごとの上限の合計を全体上限に合わせる。
            int cumulativeWeight = 0;
            int previousCap = 0;
            int totalVacancies = 0;
            GameObject selectedPrefab = null;
            for (int i = 0; i < activePhase.prefabs.Length; i++)
            {
                cumulativeWeight += Mathf.Max(0, activePhase.populationWeights[i]);
                int cumulativeCap = Mathf.RoundToInt((float)populationLimit * cumulativeWeight / totalWeight);
                int cap = cumulativeCap - previousCap;
                previousCap = cumulativeCap;
                GameObject candidate = activePhase.prefabs[i];
                if (candidate == null) continue;

                int alive = 0;
                foreach (GameObject enemy in activeEnemies)
                    if (enemy.name == candidate.name || enemy.name == candidate.name + "(Clone)") alive++;
                int vacancies = Mathf.Max(0, cap - alive);
                if (vacancies == 0) continue;
                totalVacancies += vacancies;
                if (Random.Range(0, totalVacancies) < vacancies)
                {
                    selectedPrefab = candidate;
                    typeSlots = vacancies;
                }
            }
            return selectedPrefab;
        }

        // カウントダウン表示ではなく、開始から何秒経ったかで切り替えます。
        GameObject[] candidates = GetSpawnPrefabs(GetSpawnElapsedTime());
        int count = 0;
        if (candidates != null)
        {
            foreach (GameObject prefab in candidates)
                if (prefab != null) count++;
        }

        // 時間帯を設定した場合は、候補が空でも別の種類を生成しません。
        if (count == 0)
            return spawnPhases == null || spawnPhases.Length == 0 ? zombiePrefab : null;

        int index = Random.Range(0, count);
        foreach (GameObject prefab in candidates)
        {
            if (prefab == null) continue;
            if (index-- == 0) return prefab;
        }
        return null;
    }
}
