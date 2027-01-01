using TMPro;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    // 적 프리팹의 Inspector에서 최대 HP를 설정한다.
    [Header("HP 설정")]
    public int maxHP;

    // 현재 HP는 이 스크립트에서 변경하고 외부에서는 읽을 수 있다.
    private int currentHP;
    public int CurrentHP => currentHP;

    // 적 머리 위의 고정 HP 텍스트와 피해 숫자 팝업을 연결한다.
    [Header("HP UI")]
    public TMP_Text hpText;
    [SerializeField] private DamagePopup damagePopup;

    // 적이 생성되면 최대 HP로 전투를 시작한다.
    private void Awake()
    {
        currentHP = maxHP;
        UpdateHPText();
    }

    // 현재 HP와 최대 HP를 20/30 형식으로 표시한다.
    private void UpdateHPText()
    {
        if (hpText != null)
            hpText.text = $"{currentHP}/{maxHP}";
    }

    // 적이 피해를 받으면 실제 감소한 HP만큼 피해 숫자를 표시한다.
    public void TakeDamage(int damage) => TakeDamage(damage, false);

    public void TakeDamage(int damage, bool critical)
    {
        if (currentHP <= 0 || damage <= 0)
            return;

        int actualDamage = Mathf.Min(damage, currentHP);
        currentHP -= actualDamage;
        UpdateHPText();

        // 적 머리 위에 피해 숫자를 띄우고 피격 흔들림을 재생한다.
        if (damagePopup != null)
            damagePopup.ShowDamage(actualDamage, critical);

        if (TryGetComponent(out HitShake hitShake))
            hitShake.Play();

        // 적 HP가 0이 되면 승리 처리를 실행한다.
        if (currentHP == 0 && BattleResultManager.Instance != null)
            BattleResultManager.Instance.ShowVictory();
    }

    // 적이 흡혈 카드를 사용하면 최대 HP 범위 안에서 회복한다.
    public void Heal(int amount)
    {
        if (currentHP <= 0 || amount <= 0)
            return;

        int recovered = Mathf.Min(amount, maxHP - currentHP);

        if (recovered > 0)
        {
            currentHP += recovered;
            UpdateHPText();
        }
    }
}