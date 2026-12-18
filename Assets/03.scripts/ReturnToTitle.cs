using UnityEngine;
using UnityEngine.SceneManagement;

public class ReturnToTitle : MonoBehaviour
{
    // 돌아갈 타이틀 메뉴 Scene 이름
    [Header("타이틀 메뉴")]
    public string titleSceneName = "01MainMenuScene";

    // 버튼 클릭 시 타이틀 메뉴로 이동
    public void GoToTitle()
    {
        Time.timeScale = 1f;
         CircleTransition.LoadScene(titleSceneName);
    }
}