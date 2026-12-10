using TMPro;
using UnityEngine;

public class PlayerHP : MonoBehaviour
{
    // 처음 원정을 시작할 때 사용할 최대 HP다.
    [Header("HP 설정")]
    public int maxHP = 30;

    private PlayerDataManager playerData;

    public int CurrentHP => playerData != null ? playerData.CurrentHP : 0;
    public bool IsDead => CurrentHP <= 0;

    // 고정 체력 텍스트와 플레이어 머리 위 피해 텍스트를 연결한다.
    [Header("HP UI")]
    public TMP_Text hpText;
    [SerializeField] private DamagePopup damagePopup;

    private void Awake()
    {
        // 원정에서 유지 중인 HP를 불러와 전투 화면에 표시한다.
        playerData = PlayerDataManager.GetOrCreate(maxHP);
        maxHP = playerData.MaxHP;
        UpdateHPText();
    }

    private void UpdateHPText()
    {
        // 현재 HP와 최대 HP를 고정 텍스트에 표시한다.
        if (hpText != null)
            hpText.text = $"{CurrentHP}/{playerData.MaxHP}";
    }

    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        // 방어 계산을 마친 피해를 기존 원정 데이터에 적용한다.
        int hpBefore = CurrentHP;
        playerData.TakeDamage(damage);
        UpdateHPText();

        // 실제로 줄어든 HP만 플레이어 머리 위에 표시한다.
        int actualDamage = hpBefore - CurrentHP;

        if (actualDamage > 0 && damagePopup != null)
            damagePopup.ShowDamage(actualDamage);

        // 플레이어가 쓰러지면 기존 패배 처리를 실행한다.
        if (IsDead && BattleResultManager.Instance != null)
            BattleResultManager.Instance.ShowDefeat();
    }

    public bool Heal(int amount)
    {
        // 기존 회복 처리를 사용하고 성공했을 때 체력 표시를 갱신한다.
        if (!playerData.Heal(amount))
            return false;

        UpdateHPText();
        return true;
    }
}