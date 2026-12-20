using UnityEngine;

public static class RunStats
{
    // 이번 게임에서 확정한 카드 교체 횟수, 총 피해량, 한 번에 입힌 최대 피해를 저장한다.
    public static int CardSwapCount { get; private set; }
    public static int TotalDamage { get; private set; }
    public static int MaxDamage { get; private set; }

    // 새 게임을 시작하거나 에디터에서 Play를 다시 누르면 모든 기록을 초기화한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        CardSwapCount = 0;
        TotalDamage = 0;
        MaxDamage = 0;
    }

    // 보상 카드로 손패 한 칸을 교체했을 때 횟수를 기록한다.
    public static void RecordCardSwap()
    {
        CardSwapCount++;
    }

    // 이번 공격의 실제 피해를 누적하고, 최고 기록이면 최대 피해도 갱신한다.
    public static void RecordDamage(int amount)
    {
        int damage = Mathf.Max(0, amount);

        TotalDamage += damage;
        MaxDamage = Mathf.Max(MaxDamage, damage);
    }

    // 이어하기 시 이전 전투의 통계를 되살린다.
    public static void Restore(int swaps, int total, int max)
    {
        CardSwapCount = swaps;
        TotalDamage = total;
        MaxDamage = max;
    }
}
