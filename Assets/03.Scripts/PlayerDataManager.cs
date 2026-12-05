using System;
using UnityEngine;

public class PlayerDataManager : MonoBehaviour
{
    // 모든 씬에서 같은 플레이어 HP 데이터를 사용한다.
    public static PlayerDataManager Instance { get; private set; }

    public int MaxHP { get; private set; }
    public int CurrentHP { get; private set; }
    public bool IsDead => CurrentHP <= 0;

    private bool isInitialized;

    // HP가 바뀌면 현재 HP와 최대 HP를 상단 바에 전달한다.
    public event Action<int, int> HPChanged;

    // 씬이 바뀌어도 데이터 관리자는 유지하고 중복 오브젝트는 제거한다.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // 기존 데이터를 가져오고, 최초 실행일 때만 HP를 초기화한다.
    public static PlayerDataManager GetOrCreate(int initialMaxHP = 30)
    {
        if (Instance == null)
        {
            GameObject manager = new GameObject("PlayerDataManager");
            manager.AddComponent<PlayerDataManager>();
        }

        if (!Instance.isInitialized)
            Instance.ResetHP(initialMaxHP);

        return Instance;
    }

    // 새 게임의 최대 HP와 현재 HP를 설정하고 화면에 반영한다.
    public void ResetHP(int maxHP)
    {
        MaxHP = Mathf.Max(1, maxHP);
        CurrentHP = MaxHP;
        isInitialized = true;

        HPChanged?.Invoke(CurrentHP, MaxHP);
    }

    // 전투 피해 또는 이벤트 HP 소모를 적용하고 변경된 값을 알린다.
    public void TakeDamage(int damage)
    {
        if (IsDead || damage <= 0)
            return;

        CurrentHP = Mathf.Max(0, CurrentHP - damage);
        HPChanged?.Invoke(CurrentHP, MaxHP);
    }

    // 최대 HP를 넘지 않도록 회복하고, 실제로 회복됐을 때만 true를 반환한다.
    public bool Heal(int amount)
    {
        if (IsDead || CurrentHP >= MaxHP || amount <= 0)
            return false;

        CurrentHP += Mathf.Min(amount, MaxHP - CurrentHP);
        HPChanged?.Invoke(CurrentHP, MaxHP);

        return true;
    }
}