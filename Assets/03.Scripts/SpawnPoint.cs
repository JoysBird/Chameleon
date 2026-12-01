using UnityEngine;

// Inspector의 일반 적 목록에 등록할 프리팹 한 개를 저장한다.
[System.Serializable]
public class EnemySpawnData
{
    public GameObject enemyPrefab;
}

public class SpawnPoint : MonoBehaviour
{
    // 일반 전투 노드에서 무작위로 등장할 적들을 등록한다.
    [Header("일반 전투")]
    public EnemySpawnData[] enemyList;

    // 마지막 보스 노드에서 등장할 전용 적을 등록한다.
    [Header("보스 전투")]
    [SerializeField] private GameObject bossPrefab;

    // 전투 씬이 열리면 선택한 노드에 맞는 적 한 마리를 생성한다.
    private void Start()
    {
        GameObject prefabToSpawn;

        if (MapView.IsBossBattle)
        {
            // 보스 방에서는 Inspector에 지정한 보스를 사용한다.
            prefabToSpawn = bossPrefab;

            if (prefabToSpawn == null)
            {
                Debug.LogWarning("SpawnPoint의 Boss Prefab에 보스를 연결해줘.", this);
                return;
            }
        }
        else
        {
            // 일반 방에서는 기존 적 목록에서 한 마리를 뽑는다.
            prefabToSpawn = ChooseNormalEnemy();

            if (prefabToSpawn == null)
            {
                Debug.LogWarning("SpawnPoint의 Enemy List에 일반 적을 연결해줘.", this);
                return;
            }
        }

        // 선택한 적을 SpawnPoint의 위치와 회전으로 생성한다.
        Instantiate(prefabToSpawn, transform.position, transform.rotation);
    }

    // 빈 칸은 건너뛰고 등록된 일반 적 중에서 같은 확률로 한 마리를 뽑는다.
    private GameObject ChooseNormalEnemy()
    {
        if (enemyList == null)
            return null;

        var candidates = new System.Collections.Generic.List<GameObject>();

        foreach (EnemySpawnData enemy in enemyList)
        {
            if (enemy != null && enemy.enemyPrefab != null)
                candidates.Add(enemy.enemyPrefab);
        }

        if (candidates.Count == 0)
            return null;

        return candidates[Random.Range(0, candidates.Count)];
    }
}


//이하는enemydata를 통해 스크립트 테이블 쓰는방식. 
/*
public class EnemySpawnData
{
    public GameObject enemyPrefab;
    public EnemyData enemyData;
}

public class SpawnPoint : MonoBehaviour
{
    public EnemySpawnData[] enemyList;

    void Start()
    {
        SpawnRandomEnemy();
    }

    void SpawnRandomEnemy()
    {
        if (enemyList.Length == 0)
            return;

        int randomIndex = Random.Range(0, enemyList.Length);

        EnemySpawnData selectedEnemy = enemyList[randomIndex];

        GameObject enemy = Instantiate(
            selectedEnemy.enemyPrefab,
            transform.position,
            transform.rotation
        );

        EnemyHealth enemyHealth = enemy.GetComponent<EnemyHealth>();
        enemyHealth.Initialize(selectedEnemy.enemyData);
    }
*/