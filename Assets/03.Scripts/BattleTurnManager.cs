using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattleTurnManager : MonoBehaviour
{
    // 카드 UI와 턴 넘기기 버튼이 현재 전투 관리자에 접근할 때 사용한다.
    public static BattleTurnManager Instance { get; private set; }

    [Header("전투 설정")]
    public PlayerHP player;
    public float enemyActionDelay = 0.7f;

    // 연출 강도는 기존 전투 관리자에서 조절한다.
    [Header("타격 연출")]
    [Min(1)] public int heavyDamage = 10;
    [Range(0f, 1.5f)] public float lungeDistance = 0.72f;
    [Range(0f, 0.2f)] public float cameraKick = 0.07f;
    [Range(0f, 1f)] public float impactVolume = 0.48f;
    [SerializeField] private BattleImpact.Pose[] battlePoses;
    [SerializeField] private Sprite battleBackdrop;
    private BattleImpact impact;

    [Header("캐릭터 상태 표시")]
    [SerializeField] private RectTransform statusCanvas;
    [SerializeField] private Sprite armorBadge, powerBadge, stunBadge;
    [Tooltip("플레이어 왼쪽 상태 표시의 세로 위치")]
    [SerializeField, Range(-0.5f, 0.5f)] private float statusOffset = -0.10f;
    private BattleStatusRow playerRow, enemyRow;
    private Camera statusCamera;
    private EnemyHealth statusEnemy;
    private EnemyCardUI statusPreview;

    private void Start()
    {
        if (!statusCanvas || !armorBadge || !powerBadge || !stunBadge) return;
        playerRow = new BattleStatusRow(statusCanvas, "Player status", armorBadge, powerBadge, stunBadge);
        enemyRow = new BattleStatusRow(statusCanvas, "Enemy status", armorBadge, powerBadge, stunBadge);
    }

    private void LateUpdate()
    {
        if (playerRow == null) return;
        if (!player || player.IsDead || impact.IsAttacking ||
            (BattleResultManager.Instance && BattleResultManager.Instance.IsBattleEnded))
        {
            HideStatus();
            return;
        }
        if (!statusCamera) statusCamera = Camera.main;
        if (!statusEnemy || !statusEnemy.isActiveAndEnabled) statusEnemy = FindFirstObjectByType<EnemyHealth>();
        if (!statusEnemy || statusEnemy.CurrentHP <= 0) { HideStatus(); return; }
        if (!statusPreview) statusPreview = FindFirstObjectByType<EnemyCardUI>();
        playerRow.DrawPlayer(player.transform, statusCamera, statusOffset,
            playerState.block, playerState.attackBonus, playerState.stunTurns);
        enemyRow.DrawEnemy(statusPreview, statusCamera,
            enemyState.block, enemyState.attackBonus, enemyState.stunTurns);
    }

    private void HideStatus()
    {
        playerRow?.Hide();
        enemyRow?.Hide();
    }

    private void OnDisable() => HideStatus();

    // 내 행동을 입력할 수 있는 차례인지 나타낸다.
    // 기절 중에도 턴 넘기기 버튼은 사용할 수 있어야 한다.
    public bool CanPlayCard { get; private set; } = true;

    // 상단 턴 표시와 기절 안내에서 사용할 수 있는 값이다.
    public int CurrentTurn => completedTurns + 1;
    public int PlayerStunTurns => playerState.stunTurns;

    // 방어, 기절, 다음 공격 보너스는 전투 중인 사용자별로 따로 보관한다.
    private class FighterState
    {
        public int block;
        public int stunTurns;
        public int attackBonus;
    }

    private readonly FighterState playerState = new FighterState();
    private readonly FighterState enemyState = new FighterState();

    // 내 행동과 적 행동이 모두 완료된 횟수다.
    private int completedTurns;

    // 같은 CardData를 사용하는 플레이어 카드들은 쿨타임을 공유한다.
    private readonly Dictionary<CardData, int> readyAtTurn =
        new Dictionary<CardData, int>();

    // 현재 전투 관리자를 등록한다.
    private void Awake()
    {
        Instance = this;
        impact = gameObject.AddComponent<BattleImpact>();
        impact.SetArt(battlePoses, battleBackdrop);
    }

    // 플레이어 카드의 남은 쿨타임을 조회한다.
    public int GetRemainingCooldown(CardData card)
    {
        if (card == null || !readyAtTurn.TryGetValue(card, out int readyTurn))
            return 0;

        return Mathf.Max(0, readyTurn - completedTurns);
    }

    // 카드 사용과 턴 넘기기가 가능한 전투 상태인지 확인하고 현재 적을 찾는다.
    private bool TryGetOpponent(out EnemyHealth enemy, out EnemyCard skills)
    {
        enemy = null;
        skills = null;

        if (!CanPlayCard || player == null || player.IsDead)
            return false;

        if (BattleResultManager.Instance != null &&
            BattleResultManager.Instance.IsBattleEnded)
            return false;

        enemy = FindFirstObjectByType<EnemyHealth>();

        if (enemy == null || enemy.CurrentHP <= 0)
            return false;

        if (!enemy.TryGetComponent(out skills))
        {
            Debug.LogWarning("적 프리팹에 EnemyCard를 붙여줘.", enemy);
            return false;
        }

        return true;
    }

    // 전투 소모품은 플레이어의 입력 시간에만 사용하고 턴을 넘기지 않는다.
    private bool ironGuardActive;
    private SpriteRenderer ironGuard;

    public bool TryUseItem(ItemData item)
    {
        if (!isActiveAndEnabled || !item || playerState.stunTurns > 0 ||
            !TryGetOpponent(out EnemyHealth enemy, out _)) return false;

        switch (item.effectType)
        {
            case ItemEffectType.ExplosiveFlask:
                if (!item.icon || item.effectValue <= 0) return false;
                CanPlayCard = false;
                StartCoroutine(ThrowFlask(enemy, item));
                return true;
            case ItemEffectType.TimePotion:
                var hand = RewardCardManager.Instance;
                if (!hand) return false;
                var waiting = new List<CardData>(4);
                foreach (var slot in hand.HandCards)
                    if (slot && GetRemainingCooldown(slot.cardData) > 0 && !waiting.Contains(slot.cardData))
                        waiting.Add(slot.cardData);
                if (waiting.Count == 0) return false;
                readyAtTurn.Remove(waiting[Random.Range(0, waiting.Count)]);
                return true;
            case ItemEffectType.IronBlood:
                if (ironGuardActive || !item.icon) return false;
                ironGuardActive = true;
                ironGuard = BattleIcon(player.transform, item.icon, 0.21f);
                var body = BattleImpact.FindBody(player.transform);
                if (body)
                    ironGuard.transform.position = body.bounds.center + Vector3.left * body.bounds.extents.x * 0.85f;
                ironGuard.transform.SetParent(player.transform, true);
                return true;
            default:
                return false;
        }
    }

    // 전투 캐릭터의 크기와 정렬 레이어에 맞춰 병을 표시한다.
    private SpriteRenderer BattleIcon(Transform owner, Sprite icon, float ratio)
    {
        var body = BattleImpact.FindBody(owner);
        var image = new GameObject("Battle item").AddComponent<SpriteRenderer>();
        image.sprite = icon;
        image.gameObject.layer = body ? body.gameObject.layer : owner.gameObject.layer;
        image.sortingLayerID = body ? body.sortingLayerID : 0;
        image.sortingOrder = body ? body.sortingOrder + 10 : 100;
        image.transform.position = body ? body.bounds.center : owner.position;
        image.transform.localScale = Vector3.one * ((body ? body.bounds.size.y : 4f) * ratio / icon.bounds.size.y);
        image.transform.SetParent(transform, true);
        return image;
    }

    private IEnumerator ThrowFlask(EnemyHealth enemy, ItemData item)
    {
        var bottle = BattleIcon(player.transform, item.icon, 0.26f);
        var body = BattleImpact.FindBody(enemy.transform);
        Vector3 start = bottle.transform.position;
        Vector3 end = body ? body.bounds.center : enemy.transform.position;
        float height = Vector3.Distance(start, end) * 0.23f;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.42f)
        {
            bottle.transform.position = Vector3.Lerp(start, end, t) + Vector3.up * (4f * height * t * (1f - t));
            bottle.transform.rotation = Quaternion.Euler(0, 0, -450f * t);
            yield return null;
        }
        Destroy(bottle.gameObject);
        if (!enemy || enemy.CurrentHP <= 0 || !player || player.IsDead) yield break;

        // 고정 피해는 카드의 공격력 보너스와 적 방어도를 소모하지 않는다.
        int before = enemy.CurrentHP;
        enemy.TakeDamage(item.effectValue);
        int dealt = before - enemy.CurrentHP;
        RunStats.RecordDamage(dealt);
        if (enemy.CurrentHP == 0) ClearEnemyPreview();
        yield return impact.React(enemy.transform, true, dealt, true, false, cameraKick, impactVolume, explosion: true);
        CanPlayCard = enemy && enemy.CurrentHP > 0 && player && !player.IsDead;
    }

    // 플레이어가 기절하지 않았고 카드가 준비되었으면 효과를 실행한다.
    public bool TryUsePlayerCard(CardData card)
    {
        if (card == null || playerState.stunTurns > 0 ||
            GetRemainingCooldown(card) > 0)
            return false;

        if (!TryGetOpponent(out EnemyHealth enemy, out EnemyCard skills))
            return false;

        // 입력을 잠그고 사용한 카드의 재사용 가능 턴을 기록한다.
        CanPlayCard = false;

        if (card.cooldownTurns > 0)
            readyAtTurn[card] = completedTurns + card.cooldownTurns;

        // 플레이어 카드의 효과를 실행하고 기존 적 행동으로 이어간다.
        StartCoroutine(PlayerAction(card, enemy, skills));
        return true;
    }

    // 플레이어가 공격이나 방어 없이 이번 차례를 넘긴다.
    public bool TryPassPlayerTurn()
    {
        if (!TryGetOpponent(out EnemyHealth enemy, out EnemyCard skills))
            return false;

        CanPlayCard = false;

        // 기절 중에 턴을 넘겼을 때만 기절 횟수를 1 소모한다.
        if (playerState.stunTurns > 0)
            playerState.stunTurns--;

        StartCoroutine(EnemyTurn(enemy, skills));
        return true;
    }

    // 전진과 복귀가 끝날 때까지 입력 잠금을 유지한다.
    private IEnumerator PlayerAction(CardData card, EnemyHealth enemy, EnemyCard skills)
    {
        yield return Perform(card, enemy, true);
        yield return EnemyTurn(enemy, skills);
    }

    // 공격은 전진이 끝나는 프레임에 한 번만 판정한다. 방어와 강화는 제자리에서 처리한다.
    private IEnumerator Perform(CardData card, EnemyHealth enemy, bool mine)
    {
        Transform actor = mine ? player.transform : enemy.transform;
        Transform target = mine ? enemy.transform : player.transform;
        bool attack = card.damage > 0;
        if (attack)
            yield return impact.Approach(actor, target, lungeDistance, impactVolume);

        if (!player || !enemy || player.IsDead || enemy.CurrentHP <= 0 ||
            (BattleResultManager.Instance && BattleResultManager.Instance.IsBattleEnded))
        {
            impact.ResetPose();
            yield break;
        }

        int before = mine ? enemy.CurrentHP : player.CurrentHP;
        bool critical = ResolveCard(card, enemy, mine);
        int after = mine ? enemy.CurrentHP : player.CurrentHP;
        int dealt = Mathf.Max(0, before - after);
        bool heavy = dealt > 0 && (critical || dealt >= heavyDamage || after == 0);

        // 방어로 전부 흡수한 공격에는 붉은 타격 효과를 표시하지 않는다.
        yield return impact.React(attack ? target : actor, mine, dealt, heavy,
            !attack && card.block <= 0, cameraKick, impactVolume);
    }

    // 플레이어와 적 모두 같은 규칙으로 카드 효과를 적용한다.
    private bool ResolveCard(CardData card, EnemyHealth enemy, bool usedByPlayer)
    {
        // 플레이어가 쓰면 대상은 적이고, 적이 쓰면 대상은 플레이어다.
        FighterState user = usedByPlayer ? playerState : enemyState;
        FighterState target = usedByPlayer ? enemyState : playerState;

        // 기본 피해가 있는 카드에만 저장된 다음 공격 보너스를 사용한다.
        int damage = card.damage;
        bool critical = false;

        if (damage > 0)
        {
            // 양쪽 모두 공격 카드마다 한 번만 판정하고 방어도 차감 전에 더한다.
            critical = Random.Range(0, 100) < 10;
            damage += user.attackBonus + (critical ? 5 : 0);
            user.attackBonus = 0;
        }

        // 대상의 방어를 먼저 적용한 뒤 실제로 줄어든 HP를 확인한다.
        bool guarded = !usedByPlayer && damage > 0 && ironGuardActive;
        if (guarded)
        {
            ironGuardActive = false;
            if (ironGuard) Destroy(ironGuard.gameObject);
            ironGuard = null;
            damage = 0;
        }
        else damage = ApplyBlock(damage, target);
        int hpBefore = usedByPlayer ? enemy.CurrentHP : player.CurrentHP;

        if (damage > 0)
        {
            if (usedByPlayer)
                enemy.TakeDamage(damage, critical);
            else
                player.TakeDamage(damage, critical);
        }

        int hpAfter = usedByPlayer ? enemy.CurrentHP : player.CurrentHP;
        int actualDamage = Mathf.Max(0, hpBefore - hpAfter);

        // 플레이어가 적에게 입힌 피해만 원정 기록에 반영한다.
        if (usedByPlayer)
            RunStats.RecordDamage(actualDamage);

        // 흡혈은 실제 피해를 기준으로 카드 사용자의 HP를 회복한다.
        int healing = (int)((long)actualDamage * card.lifeStealPercent / 100);

        if (healing > 0)
        {
            if (usedByPlayer)
                player.Heal(healing);
            else
                enemy.Heal(healing);
        }

        // 방어와 다음 공격 보너스는 카드 사용자에게 적용한다.
        user.block = Mathf.Max(user.block, card.block);
        user.attackBonus += card.nextAttackBonus;

        // 기절은 상대에게 적용한다. 기본 피해가 0인 기절 전용 카드도 동작한다.
        if (!guarded) target.stunTurns += card.targetStunTurns;

        // 다른 카드 쿨타임 감소는 플레이어가 사용했을 때만 적용한다.
        if (usedByPlayer && card.otherCooldownReduction > 0)
            ReduceOtherCooldowns(card, card.otherCooldownReduction);

        return critical && actualDamage > 0;
    }

    // 피해가 있는 공격을 받으면 저장된 방어를 한 번 사용한다.
    private static int ApplyBlock(int damage, FighterState target)
    {
        if (damage <= 0)
            return 0;

        int remainingDamage = Mathf.Max(0, damage - target.block);
        target.block = 0;
        return remainingDamage;
    }

    // 이번에 사용한 카드를 제외하고 현재 대기 중인 카드들의 쿨타임을 줄인다.
    private void ReduceOtherCooldowns(CardData usedCard, int amount)
    {
        // 값을 변경하면서 순회할 수 있도록 등록된 카드 목록만 복사한다.
        List<CardData> cards = new List<CardData>(readyAtTurn.Keys);

        foreach (CardData otherCard in cards)
        {
            int remaining = GetRemainingCooldown(otherCard);

            if (otherCard == usedCard || remaining == 0)
                continue;

            int reduced = Mathf.Max(0, remaining - amount);
            readyAtTurn[otherCard] = completedTurns + reduced;
        }
    }

    // 예고된 적 행동을 처리하고 살아 있는 플레이어에게 다음 차례를 넘긴다.
    private IEnumerator EnemyTurn(EnemyHealth enemy, EnemyCard skills)
    {
        if (enemy != null && enemy.CurrentHP > 0)
            yield return new WaitForSeconds(enemyActionDelay);

        // 적을 처치한 경우 예고 카드를 지우고 반격을 종료한다.
        if (enemy == null || enemy.CurrentHP <= 0)
        {
            ClearEnemyPreview();
            yield break;
        }

        if (player == null || player.IsDead)
            yield break;

        // 기절한 적은 이번 행동을 쉬고, 나머지 경우에는 예고한 카드를 사용한다.
        CardData played = null;
        if (enemyState.stunTurns > 0)
        {
            enemyState.stunTurns--;
        }
        else if (skills != null && skills.NextCard != null)
        {
            played = skills.NextCard;
            yield return Perform(played, enemy, false);
        }
        else
        {
            Debug.LogWarning("적에게 등록된 기술이 없어 턴을 넘겨.", enemy);
        }

        if (!player || player.IsDead || !enemy || enemy.CurrentHP <= 0)
            yield break;

        // 다음 행동이 기절로 취소될 예정이면 적 카드 예고도 숨긴다.
        if (enemyState.stunTurns > 0)
            ClearEnemyPreview();
        else if (skills != null)
            skills.PrepareNextCard(played);

        // 내 행동과 적 행동이 끝난 시점에 자연 쿨타임 감소를 한 번 적용한다.
        completedTurns++;
        CanPlayCard = true;
    }

    // 전투가 끝났거나 적의 다음 차례가 기절일 때 오른쪽 카드를 숨긴다.
    private void ClearEnemyPreview()
    {
        EnemyCardUI preview = FindFirstObjectByType<EnemyCardUI>();

        if (preview != null)
            preview.ShowCard(null);
    }

    // 전투가 끝날 때 관리자 참조를 정리한다.
    private void OnDestroy()
    {
        playerRow?.Dispose();
        enemyRow?.Dispose();
        if (Instance == this)
            Instance = null;
    }
}
