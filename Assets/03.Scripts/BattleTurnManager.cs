using System.Collections;
using UnityEngine;

public class BattleTurnManager : MonoBehaviour
{
    public static BattleTurnManager Instance { get; private set; }

    // Inspector에 연결된 플레이어와 적의 행동 대기 시간을 사용한다.
    public PlayerHP player;
    public float enemyActionDelay = 0.7f;

    public bool CanPlayCard { get; private set; } = true;

    // 방어는 이번 전투에서만 유지한다.
    private int playerBlock;
    private int enemyBlock;

    private void Awake()
    {
        Instance = this;
    }

    // 플레이어가 선택한 카드를 사용한다.
    public bool TryUsePlayerCard(CardData card)
    {
        if (!CanPlayCard || card == null || player == null || player.IsDead)
            return false;

        EnemyHealth enemy = FindFirstObjectByType<EnemyHealth>();

        if (enemy == null || enemy.CurrentHP <= 0)
            return false;

        if (!enemy.TryGetComponent(out EnemyCard skills))
        {
            Debug.LogWarning("적 프리팹에 EnemyCard를 붙여줘.", enemy);
            return false;
        }

        // 적의 반격이 끝날 때까지 손패 입력을 잠근다.
        CanPlayCard = false;

        // 방어를 적용한 뒤 실제로 줄어든 적 HP만 원정 기록에 더한다.
        int hpBefore = enemy.CurrentHP;
        int damage = ApplyBlock(card.damage, ref enemyBlock);

        if (damage > 0)
            enemy.TakeDamage(damage);

        RunStats.RecordDamage(hpBefore - enemy.CurrentHP);

        // 남은 방어와 새 방어 중 큰 값을 다음 반격에 사용한다.
        playerBlock = Mathf.Max(playerBlock, card.block);

        StartCoroutine(EnemyTurn(enemy, skills));
        return true;
    }

    // 피해가 있는 공격을 받으면 방어를 한 번 사용한다.
    private static int ApplyBlock(int damage, ref int targetBlock)
    {
        if (damage <= 0)
            return 0;

        int remainingDamage = Mathf.Max(0, damage - targetBlock);
        targetBlock = 0;
        return remainingDamage;
    }

    // 적이 살아 있으면 미리 예고한 카드로 행동한다.
    private IEnumerator EnemyTurn(EnemyHealth enemy, EnemyCard skills)
    {
        if (enemy != null && enemy.CurrentHP > 0)
            yield return new WaitForSeconds(enemyActionDelay);

        // 쓰러진 적의 행동 예고를 지우고 반격을 종료한다.
        if (enemy == null || enemy.CurrentHP <= 0)
        {
            EnemyCardUI preview = FindFirstObjectByType<EnemyCardUI>();

            if (preview != null)
                preview.ShowCard(null);

            yield break;
        }

        if (player == null || player.IsDead)
            yield break;

        CardData card = skills != null ? skills.NextCard : null;

        if (card != null)
        {
            // 플레이어의 방어를 피해에 적용하고, 적도 카드의 방어를 얻는다.
            int damage = ApplyBlock(card.damage, ref playerBlock);

            if (damage > 0)
                player.TakeDamage(damage);

            enemyBlock = Mathf.Max(enemyBlock, card.block);
        }
        else
        {
            Debug.LogWarning("적에게 등록된 기술이 없어 턴을 넘겨.", enemy);
        }

        if (player.IsDead)
            yield break;

        // 다음 카드를 예고하고 플레이어가 다시 행동할 수 있게 한다.
        if (skills != null)
            skills.PrepareNextCard();

        CanPlayCard = true;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}