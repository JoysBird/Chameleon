using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(TextMeshProUGUI))]
public class VictoryResult : MonoBehaviour
{
    // 승리 씬이 열리면 이번 원정의 최종 기록을 표시한다.
    private void Start()
    {
        TextMeshProUGUI resultText = GetComponent<TextMeshProUGUI>();

        resultText.alignment = TextAlignmentOptions.Center;
        resultText.text =
            "<size=150%><b>원정 완료!</b></size>\n" +
            "최종 보스를 처치했습니다\n\n" +
            $"카드 교체     {RunStats.CardSwapCount:N0}회\n" +
            $"총 피해량     {RunStats.TotalDamage:N0}\n" +
            $"한 번에 입힌 최대 피해     {RunStats.MaxDamage:N0}";
    }

    // 결과 화면에서 버튼을 누르면 메인 메뉴 씬으로 이동한다.
    public void BackToMainMenu()
    {
         CircleTransition.LoadScene("01MainMenuScene");
    }
}