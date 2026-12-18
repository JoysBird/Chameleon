using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(TextMeshProUGUI))]
public class DefeatResult : MonoBehaviour
{
    // 패배 씬이 열리면 이번 원정에서 패배할 때까지 쌓인 기록을 표시한다.
    private void Start()
    {
        TextMeshProUGUI resultText = GetComponent<TextMeshProUGUI>();

        resultText.alignment = TextAlignmentOptions.Center;
        resultText.text =
            "<size=150%><b>원정 실패</b></size>\n" +
            "전투에서 쓰러졌습니다\n\n" +
            $"카드 교체     {RunStats.CardSwapCount:N0}회\n" +
            $"총 피해량     {RunStats.TotalDamage:N0}\n" +
            $"한 번에 입힌 최대 피해     {RunStats.MaxDamage:N0}";
    }

    // 패배 화면 아래의 버튼을 누르면 메인 메뉴로 돌아간다.
    public void BackToMainMenu()
    {
         CircleTransition.LoadScene("01MainMenuScene");
    }
}