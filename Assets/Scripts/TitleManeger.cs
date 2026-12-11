using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleManeger : MonoBehaviour
{
    private const float StartClickLeadTime = 0.2f;

    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private GameObject webSiteButton;

    // SampleScene の TitleManager を選択して、Inspector でクリック音を割り当てる。
    [SerializeField] private AudioClip startClickClip;
    private bool loadingStory;

    public void OpenHowToPlay()
    {
        PlayTitleClick();
        howToPlayPanel.SetActive(true);
        webSiteButton.SetActive(false);
    }

    public void CloseHowToPlay()
    {
        PlayTitleClick();
        howToPlayPanel.SetActive(false);
        webSiteButton.SetActive(true);
    }

    public void GoToSelectScene()
    {
        if (loadingStory) return;

        loadingStory = true;
        StartCoroutine(PlayStartClickAndLoadStory());
    }

    private AudioClip PlayTitleClick()
    {
        // Inspector の割り当てが空の場合は、同梱のクリック音を使う。
        if (startClickClip == null)
            startClickClip = Resources.Load<AudioClip>("GameplaySounds/StartClick");

        GameplayAudio.PlaySceneTransitionSound(startClickClip);
        return startClickClip;
    }

    private IEnumerator PlayStartClickAndLoadStory()
    {
        AudioClip clip = PlayTitleClick();
        if (clip != null)
        {
            // タイトルで時間が停止していても、クリック音の冒頭を鳴らしてから画面を読み込む。
            yield return new WaitForSecondsRealtime(Mathf.Min(StartClickLeadTime, clip.length));
        }

        SceneManager.LoadSceneAsync("StoryScene");
    }
}

