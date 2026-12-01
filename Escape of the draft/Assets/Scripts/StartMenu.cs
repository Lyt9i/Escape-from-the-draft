using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartMenu : MonoBehaviour
{
    private const string VolumeKey = "MasterVolume";
    private const string TutorialOfferedKey = "draft-shift-tutorial-offered";

    [SerializeField] private GameObject header;
    [SerializeField] private GameObject menuButtons;
    [SerializeField] private GameObject helpPage;
    [SerializeField] private TMP_Text helpTitle;
    [SerializeField] private TMP_Text helpBackLabel;
    [SerializeField] private GameObject settingsPage;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeLabel;
    [SerializeField] private AudioSource menuSound;
    [SerializeField] private AudioClip previewSound;
    private string originalHelpTitle;
    private string originalBackLabel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreVolume()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.7f));
    }

    private void Start()
    {
        originalHelpTitle = helpTitle.text;
        originalBackLabel = helpBackLabel.text;
        if (PlayerPrefs.HasKey(TutorialOfferedKey))
            return;

        // Existing runs already passed through the old opening sequence.
        bool firstVisit = !ShiftPuzzleGame.HasSavedRun;
        PlayerPrefs.SetInt(TutorialOfferedKey, 1);
        PlayerPrefs.Save();
        if (firstVisit)
        {
            helpTitle.text = "Пройти обучение?";
            helpBackLabel.text = "Пропустить";
            SetPage(helpPage, false);
        }
    }

    public void ContinueGame()
    {
        SceneManager.LoadScene("GameScene");
    }

    public void ConfirmNewGame()
    {
        ShiftPuzzleGame.ClearSavedRun();
        SceneManager.LoadScene("GameScene");
    }

    public void ShowHelp()
    {
        helpTitle.text = originalHelpTitle;
        helpBackLabel.text = originalBackLabel;
        SetPage(helpPage);
    }

    public void StartTutorial()
    {
        ShiftPuzzleGame.LaunchTutorial();
    }

    public void ShowSettings()
    {
        volumeSlider.SetValueWithoutNotify(Mathf.RoundToInt(AudioListener.volume * 100f));
        UpdateVolumeLabel(volumeSlider.value);
        SetPage(settingsPage);
    }

    public void SetVolume(float percent)
    {
        AudioListener.volume = percent / 100f;
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        UpdateVolumeLabel(percent);
    }

    public void PreviewVolume()
    {
        menuSound.PlayOneShot(previewSound);
    }

    public void ClosePage()
    {
        if (settingsPage.activeSelf)
            PlayerPrefs.Save();
        SetPage(null);
    }

    private void UpdateVolumeLabel(float percent)
    {
        volumeLabel.text = $"{Mathf.RoundToInt(percent)} %";
    }

    private void SetPage(GameObject page, bool playSound = true)
    {
        header.SetActive(page == null);
        menuButtons.SetActive(page == null);
        helpPage.SetActive(page == helpPage);
        settingsPage.SetActive(page == settingsPage);
        if (playSound)
            menuSound.Play();
    }
}
