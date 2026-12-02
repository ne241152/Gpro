using UnityEngine;

public class SampleSceneManager : MonoBehaviour
{
    [Header("UIパネルの切り替え")]
    public GameObject titlePanel;
    public GameObject gameHUDPanel;

    [Header("キャラクター画像（プレハブ）の配列")]
    public GameObject[] playerPrefabs;

    [Header("魔法使い（ID 0）の設定")]
    [Tooltip("経験値が寄ってくる範囲の倍率。初心者向けなので、経験値を拾いやすくしている")]
    [Min(0f)] public float wizardExpAttractionRadiusMultiplier = 1.5f;

    [Header("最初からヒエラルキーにいる完璧なPlayer")]
    public GameObject defaultPlayer;

    [Header("勇者（ID 1）の画像")]
    public Sprite heroFront;
    // 右歩行のコマ（1,2,3,2 の順で登録してループさせる）。左歩行は反転で表示
    public Sprite[] heroWalkRight;

    [Header("宇宙人（ID 2）の画像")]
    public Sprite alienFront;
    public Sprite[] alienWalkRight;
    public Sprite[] alienWalkLeft;

    void Awake()
    {
        int isGameStart = PlayerPrefs.GetInt("IsGameStart", 0);

        if (isGameStart == 1)
        {
            // シーン上のプレイヤーを探す
            if (defaultPlayer == null)
            {
                defaultPlayer = GameObject.FindGameObjectWithTag("Player");
            }

            if (defaultPlayer != null)
            {
                int selectedID =
                    PlayerPrefs.GetInt("SelectedCharacterID", 0);

                WizardPlayerController controller =
                    defaultPlayer.GetComponent<WizardPlayerController>();

                WizardAutoAttack meteorAttack =
                    defaultPlayer.GetComponent<WizardAutoAttack>();

                // =========================
                // キャラクター固有設定
                // =========================

                if (controller != null)
                {
                    // ID 2 = 宇宙人だけ逆操作
                    controller.invertMovement = (selectedID == 2);
                    // ID 0 = 魔法使いだけ経験値を拾いやすい
                    controller.expAttractionRadiusMultiplier =
                        selectedID == 0 ? wizardExpAttractionRadiusMultiplier : 1f;
                }

                if (meteorAttack != null)
                {
                    // ID 0 = 魔法使いだけ隕石攻撃あり
                    meteorAttack.enabled = (selectedID == 0);
                }

                HeroFlameColumn flameColumn =
                    defaultPlayer.GetComponent<HeroFlameColumn>();

                if (flameColumn != null)
                {
                    // ID 1 = 勇者だけ炎の列（上下の敵への攻撃）あり
                    flameColumn.enabled = (selectedID == 1);
                }

                AlienFanBurst fanBurst =
                    defaultPlayer.GetComponent<AlienFanBurst>();

                if (fanBurst != null)
                {
                    // ID 2 = 宇宙人だけ扇形の範囲攻撃あり
                    fanBurst.enabled = (selectedID == 2);
                }

                // 通常攻撃：キャラクターごとに使う攻撃だけをオンにする
                BulletBasicAttack bulletAttack =
                    defaultPlayer.GetComponent<BulletBasicAttack>();

                if (bulletAttack != null)
                {
                    // ID 0 = 魔法使いは弾
                    bulletAttack.enabled = (selectedID == 0);
                }

                HeroWhipAttack whipAttack =
                    defaultPlayer.GetComponent<HeroWhipAttack>();

                if (whipAttack != null)
                {
                    // ID 1 = 勇者は炎の鞭
                    whipAttack.enabled = (selectedID == 1);
                }

                AlienBeamAttack beamAttack =
                    defaultPlayer.GetComponent<AlienBeamAttack>();

                if (beamAttack != null)
                {
                    // ID 2 = 宇宙人は敵がいる方向へのビーム
                    beamAttack.enabled = (selectedID == 2);
                }

                // =========================
                // 見た目の変更
                // =========================

                SpriteRenderer targetSR =
                    defaultPlayer.GetComponent<SpriteRenderer>();

                if (targetSR == null)
                {
                    Transform wizardSprite =
                        defaultPlayer.transform.Find("WizardSprite");

                    if (wizardSprite != null)
                    {
                        targetSR =
                            wizardSprite.GetComponent<SpriteRenderer>();
                    }
                }

                if (selectedID < playerPrefabs.Length &&
                    playerPrefabs[selectedID] != null)
                {
                    SpriteRenderer prefabSR =
                        playerPrefabs[selectedID]
                        .GetComponent<SpriteRenderer>();

                    if (prefabSR == null)
                    {
                        prefabSR =
                            playerPrefabs[selectedID]
                            .GetComponentInChildren<SpriteRenderer>();
                    }

                    if (targetSR != null && prefabSR != null)
                    {
                        Sprite selectedSprite = prefabSR.sprite;

                        // 現在の表示画像を変更
                        targetSR.sprite = selectedSprite;

                        if (controller != null)
                        {
                            // Controller側の正面画像も変更しないと
                            // 次のフレームで魔法使い画像に戻ってしまう
                            controller.front = selectedSprite;

                            // 勇者・宇宙人はまだ歩行画像が無いため
                            // 正面の白画像だけを使用
                            if (selectedID != 0)
                            {
                                controller.walkLeft =
                                    System.Array.Empty<Sprite>();

                                controller.walkRight =
                                    System.Array.Empty<Sprite>();
                            }
                        }
                    }
                }

                // 勇者は専用の正面画像・歩行画像を使う
                if (selectedID == 1 && heroFront != null &&
                    targetSR != null && controller != null)
                {
                    targetSR.sprite = heroFront;
                    controller.front = heroFront;
                    controller.walkRight = heroWalkRight ??
                        System.Array.Empty<Sprite>();
                    // 左歩行画像を空にすると、右歩行画像の反転で表示される
                    controller.walkLeft = System.Array.Empty<Sprite>();
                }

                // 宇宙人は専用の正面画像・左右の歩行画像を使う
                if (selectedID == 2 && alienFront != null &&
                    targetSR != null && controller != null)
                {
                    targetSR.sprite = alienFront;
                    controller.front = alienFront;
                    controller.walkRight = alienWalkRight ??
                        System.Array.Empty<Sprite>();
                    controller.walkLeft = alienWalkLeft ??
                        System.Array.Empty<Sprite>();
                }
            }
        }
    }

    void Start()
    {
        Time.timeScale = 1f;

        int isGameStart = PlayerPrefs.GetInt("IsGameStart", 0);

        if (isGameStart == 1)
        {
            if (titlePanel != null)
                titlePanel.SetActive(false);

            if (gameHUDPanel != null)
                gameHUDPanel.SetActive(true);

            if (defaultPlayer != null)
                defaultPlayer.SetActive(true);

            GameplayAudio.StartBattleMusic();

            PlayerPrefs.SetInt("IsGameStart", 0);
            PlayerPrefs.Save();
        }
        else
        {
            if (titlePanel != null)
                titlePanel.SetActive(true);

            if (gameHUDPanel != null)
                gameHUDPanel.SetActive(false);

            if (defaultPlayer != null)
                defaultPlayer.SetActive(false);
        }
    }
}