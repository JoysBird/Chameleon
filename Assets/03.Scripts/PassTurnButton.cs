using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class PassTurnButton : MonoBehaviour
{
    // 턴 넘기기 버튼의 클릭 가능 상태를 제어한다.
    private Button passButton;

    // 버튼을 준비하고 전투 상태를 확인하기 전까지 입력을 잠근다.
    private void Awake()
    {
        passButton = GetComponent<Button>();
        passButton.interactable = false;
    }

    // 버튼이 활성화되면 클릭 이벤트를 연결한다.
    private void OnEnable()
    {
        passButton.onClick.AddListener(OnPassClicked);
    }

    // 버튼이 비활성화되면 클릭 이벤트를 해제한다.
    private void OnDisable()
    {
        passButton.onClick.RemoveListener(OnPassClicked);
    }

    // 내 차례에는 버튼을 켜고, 적 행동 중이거나 전투가 끝나면 잠근다.
    private void LateUpdate()
    {
        BattleTurnManager manager = BattleTurnManager.Instance;
        BattleResultManager result = BattleResultManager.Instance;

        passButton.interactable = manager != null
            && manager.CanPlayCard
            && (result == null || !result.IsBattleEnded);
    }

    // 턴 넘기기가 접수되면 확대된 카드를 손패로 돌리고 연속 클릭을 막는다.
    private void OnPassClicked()
    {
        BattleTurnManager manager = BattleTurnManager.Instance;

        if (manager == null || !manager.TryPassPlayerTurn())
            return;

        CardUI.CancelSelection();
        passButton.interactable = false;
    }
}