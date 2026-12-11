using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleTurnManager : MonoBehaviour
{
    // 카드 UI가 현재 전투의 턴 관리자에 접근할 때 사용한다.
    public static BattleTurnManager Instance { get; private set; }

    // Inspector에서 플레이어와 적 행동 전 대기 시간을 설정한다.
    [Header("전투 설정")]
    public PlayerHP player;
    public float enemyActionDelay = 0.7f;

    // 플레이어가 카드를 사용하면 적 행동이 끝날 때까지 입력을 잠근다.
    public bool CanPlayCard { get; private set; } = true;

    // 현재 전투에서 플레이어와 적이 보유한 방어다.
    private int playerBlock;
    private int enemyBlock;

    // 내 행동과 적 행동이 모두 끝난 횟수다.
    private int completedTurns;
    // 완료된 턴 수에 1을 더해서 현재 진행 중인 턴을 표시한다.
    public int CurrentTurn => completedTurns + 1;

    // 각 카드가 다시 사용 가능해지는 시점을 기록한다.
    private readonly Dictionary<CardData, int> readyAtTurn =
        new Dictionary<CardData, int>();

    // 현재 전투의 턴 관리자를 등록한다.
    private void Awake()
    {
        Instance = this;
    }

    // 남은 쿨타임을 반환한다. 처음 쓰는 카드나 사용 가능한 카드는 0이다.
    public int GetRemainingCooldown(CardData card)
    {
        if (card == null || !readyAtTurn.TryGetValue(card, out int readyTurn))
            return 0;

        return Mathf.Max(0, readyTurn - completedTurns);
    }

    // 플레이어가 확대된 카드를 다시 클릭했을 때 사용을 시도한다.
    public bool TryUsePlayerCard(CardData card)
    {
        if (!CanPlayCard || card == null || player == null || player.IsDead)
            return false;

        if (GetRemainingCooldown(card) > 0)
            return false;

        EnemyHealth enemy = FindFirstObjectByType<EnemyHealth>();

        if (enemy == null || enemy.CurrentHP <= 0)
            return false;

        if (!enemy.TryGetComponent(out EnemyCard skills))
        {
            Debug.LogWarning("적 프리팹에 EnemyCard를 붙여줘.", enemy);
            return false;
        }

        // 카드 사용이 확정된 시점에 입력을 잠그고 쿨타임을 등록한다.
        CanPlayCard = false;

        if (card.cooldownTurns > 0)
            readyAtTurn[card] = completedTurns + card.cooldownTurns;

        // 적의 방어를 적용한 뒤 실제로 감소한 HP만 원정 기록에 더한다.
        int hpBefore = enemy.CurrentHP;
        int damage = ApplyBlock(card.damage, ref enemyBlock);

        if (damage > 0)
            enemy.TakeDamage(damage);

        RunStats.RecordDamage(hpBefore - enemy.CurrentHP);

        // 남은 방어와 이번 카드의 방어 중 큰 값을 적 행동에 사용한다.
        playerBlock = Mathf.Max(playerBlock, card.block);

        StartCoroutine(EnemyTurn(enemy, skills));
        return true;
    }

    // 피해가 있는 공격을 받으면 방어를 한 번 소모한다.
    private static int ApplyBlock(int damage, ref int targetBlock)
    {
        if (damage <= 0)
            return 0;

        int remainingDamage = Mathf.Max(0, damage - targetBlock);
        targetBlock = 0;

        return remainingDamage;
    }

    // 적이 예고한 행동을 실행하고 다음 플레이어 차례로 넘어간다.
    private IEnumerator EnemyTurn(EnemyHealth enemy, EnemyCard skills)
    {
        if (enemy != null && enemy.CurrentHP > 0)
            yield return new WaitForSeconds(enemyActionDelay);

        // 플레이어의 공격으로 적이 쓰러졌으면 행동 예고를 지우고 종료한다.
        if (enemy == null || enemy.CurrentHP <= 0)
        {
            EnemyCardUI preview = FindFirstObjectByType<EnemyCardUI>();

            if (preview != null)
                preview.ShowCard(null);

            yield break;
        }

        if (player == null || player.IsDead)
            yield break;

        // 적 카드의 피해와 방어 효과를 적용한다.
        CardData card = skills != null ? skills.NextCard : null;

        if (card != null)
        {
            int damage = ApplyBlock(card.damage, ref playerBlock);

            if (damage > 0)
                player.TakeDamage(damage);

            enemyBlock = Mathf.Max(enemyBlock, card.block);
        }
        else
        {
            Debug.LogWarning("적에게 등록된 기술이 없어 턴을 넘겨.", enemy);
        }

        // 플레이어가 쓰러졌으면 다음 차례를 시작하지 않는다.
        if (player.IsDead)
            yield break;

        // 다음 적 행동을 미리 표시한다.
        if (skills != null)
            skills.PrepareNextCard();

        // 여기서 한 턴이 완료된다. 방금 쓴 카드를 포함해 남은 쿨타임이 1씩 줄어든다.
        completedTurns++;
        CanPlayCard = true;
    }

    // 플레이어가 행동을 쉬고 적이 예고한 카드를 사용하도록 한다.
    public bool TryPassPlayerTurn()
    {
        if (!CanPlayCard || player == null || player.IsDead)
            return false;

        if (BattleResultManager.Instance != null &&
            BattleResultManager.Instance.IsBattleEnded)
            return false;

        // 현재 전투 중인 적과 예고 카드를 관리하는 컴포넌트를 찾는다.
        EnemyHealth enemy = FindFirstObjectByType<EnemyHealth>();

        if (enemy == null || enemy.CurrentHP <= 0)
            return false;

        if (!enemy.TryGetComponent(out EnemyCard skills))
        {
            Debug.LogWarning("적 프리팹에 EnemyCard를 붙여줘.", enemy);
            return false;
        }

        // 입력을 즉시 잠그고 기존 적 행동을 실행한다.
        // 쿨타임은 EnemyTurn 마지막의 completedTurns++에서 한 번만 줄어든다.
        CanPlayCard = false;
        StartCoroutine(EnemyTurn(enemy, skills));

        return true;
    }

    // 전투 씬이 종료될 때 현재 관리자 참조를 정리한다.
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}