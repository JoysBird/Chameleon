using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class TopBarUI : MonoBehaviour
{
    // 상단 바의 HP 텍스트와 현재 플레이어 데이터를 보관한다.
    private TextMeshProUGUI hpText;
    private PlayerDataManager playerData;

    // 프리팹 안에서 이 스크립트가 붙은 텍스트를 가져온다.
    private void Awake()
    {
        hpText = GetComponent<TextMeshProUGUI>();
    }

    // 상단 바가 열리면 현재 값을 즉시 표시하고 이후의 HP 변경을 받는다.
    private void OnEnable()
    {
        playerData = PlayerDataManager.GetOrCreate();
        playerData.HPChanged += UpdateHPText;

        UpdateHPText(playerData.CurrentHP, playerData.MaxHP);
    }

    // 현재 HP와 최대 HP를 기존 숫자 형식으로 표시한다.
    private void UpdateHPText(int currentHP, int maxHP)
    {
        hpText.text = $"{currentHP}/{maxHP}";
    }

    // 씬을 나가거나 상단 바가 꺼지면 이 화면의 연결을 해제한다.
    private void OnDisable()
    {
        if (playerData != null)
            playerData.HPChanged -= UpdateHPText;
    }
}