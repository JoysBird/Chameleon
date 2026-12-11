using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class BattleTurnText : MonoBehaviour
{
    // 상단 중앙에 현재 턴을 표시할 텍스트다.
    private TextMeshProUGUI turnText;
    private int displayedTurn;

    // 같은 오브젝트의 TMP 텍스트를 가져온다.
    private void Awake()
    {
        turnText = GetComponent<TextMeshProUGUI>();
    }

    // 현재 턴이 바뀌었을 때만 화면의 숫자를 갱신한다.
    private void LateUpdate()
    {
        BattleTurnManager manager = BattleTurnManager.Instance;

        if (manager == null || displayedTurn == manager.CurrentTurn)
            return;

        displayedTurn = manager.CurrentTurn;
        turnText.text = $"Turn{displayedTurn}";
    }
}