using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    // 메인 메뉴에서 이동할 씬 이름을 Inspector에 표시한다.
    [Header("이동할 씬")]
    [SerializeField] private string mapSceneName = "03MapScene";
    [SerializeField] private string optionSceneName = "02OptionScene";

    // 이어하기에 사용할 버튼과 복원 가능한 보상 목록이다.
    [SerializeField] private Button continueButton;
    [SerializeField] private EnemyCardUI.CardPreview[] cardCatalog;
    [SerializeField] private GameObject[] itemCatalog;

    private void Awake()
    {
        if (continueButton == null) return;
        continueButton.interactable = MapView.ReadCheckpoint(cardCatalog, itemCatalog, false);
        continueButton.onClick.AddListener(ContinueRun);
    }

    // 저장된 지도를 복구한 뒤에만 이동한다.
    private void ContinueRun()
    {
        if (CircleTransition.Busy || !MapView.ReadCheckpoint(cardCatalog, itemCatalog, true)) return;
        CircleTransition.LoadScene(mapSceneName);
    }

    // Start 버튼을 누르면 노드 맵으로 이동한다.
    // 새 게임에서는 지도 진행도와 이전 플레이의 전투 기록을 함께 초기화한다.
    public void StartGame()
    {
        if (CircleTransition.Busy) return;
        RewardCardManager.ResetSavedCards();
        InventoryManager.Restore(new GameObject[4]);
        if (PlayerDataManager.Instance != null)
            PlayerDataManager.Instance.ResetForNewRun();

        MapView.ResetMap();
        RunStats.Reset();
         CircleTransition.LoadScene(mapSceneName);
    }

    // Option 버튼을 누르면 옵션 씬으로 이동한다.
    public void OpenOptions()
    {
         CircleTransition.LoadScene(optionSceneName);
    }

    public void BackToMainMenu()
    {
         CircleTransition.LoadScene("01MainMenuScene");
    }

    // Quit 버튼을 누르면 에디터에서는 Play 모드를 끝내고, 빌드에서는 게임을 종료한다.
    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

}