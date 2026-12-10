using TMPro;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    // 적 프리팹의 Inspector에서 설정한 최대 HP를 사용한다.
    [Header("HP 설정")]
    public int maxHP;

    private int currentHP;
    public int CurrentHP => currentHP;

    // 고정 체력 텍스트와 떠오르는 피해 텍스트를 각각 연결한다.
    [Header("HP UI")]
    public TMP_Text hpText;
    [SerializeField] private DamagePopup damagePopup;

    private void Awake()
    {
        // 적이 생성되면 최대 HP로 전투를 시작한다.
        currentHP = maxHP;
        UpdateHPText();
    }

    private void UpdateHPText()
    {
        // 현재 HP와 최대 HP를 고정 텍스트에 표시한다.
        if (hpText != null)
            hpText.text = $"{currentHP}/{maxHP}";
    }

    public void TakeDamage(int damage)
    {
        if (currentHP <= 0 || damage <= 0)
            return;

        // 실제로 줄어든 체력을 계산하고 HP 표시를 갱신한다.
        int actualDamage = Mathf.Min(damage, currentHP);
        currentHP -= actualDamage;
        UpdateHPText();

        // 적 머리 위에 피해 숫자를 표시하고 몸을 흔든다.
        if (damagePopup != null)
            damagePopup.ShowDamage(actualDamage);

        if (TryGetComponent(out HitShake hitShake))
            hitShake.Play();

        // 적을 처치하면 기존 승리 처리를 실행한다.
        if (currentHP == 0 && BattleResultManager.Instance != null)
            BattleResultManager.Instance.ShowVictory();
    }
}