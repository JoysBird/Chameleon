using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MapView : MonoBehaviour
{
    // 지도에 표시할 다섯 종류의 버튼 프리팹을 연결한다.
    [Header("노드 버튼 프리팹")]
    [SerializeField] private Button startPrefab;
    [SerializeField] private Button battlePrefab;
    [SerializeField] private Button eventPrefab;
    [SerializeField] private Button hpPrefab;
    [SerializeField] private Button bossPrefab;

    // Map Width를 키우면 가로로 스크롤할 수 있는 지도 영역이 넓어진다.
    [Header("노드크기")]
    [SerializeField, Min(1f)] private float mapWidth = 3200f;
    [SerializeField, Min(1f)] private float nodeSize = 150f;

    // 투명 여백을 포함한 길의 전체 폭과 굽이를 설정한다.
    [Header("오솔길")]
    [SerializeField] private Texture2D trailTexture;
    [SerializeField, Range(12f, 48f)] private float trailWidth = 36f;
    [SerializeField, Range(0f, 1f)] private float trailBend = 1f;
    [Tooltip("구간마다 큰 굽이가 생길 확률입니다. 0.15는 15%입니다.")]
    [SerializeField, Range(0f, 1f)] private float trailCurveChance = 0.15f;
    [SerializeField] private Color lineColor = Color.white;

    // 각 노드에서 열 씬과 HP 방의 회복량을 설정한다.
    [Header("노드 동작")]
    [SerializeField] private string battleSceneName = "04BattleScene";
    [SerializeField] private string eventSceneName = "06EventScene";
    [SerializeField] private string bossSceneName = "04BattleScene";
    [SerializeField, Min(1)] private int healAmount = 5;

    // 씬이 바뀌어도 이번 플레이의 지도와 현재 위치를 유지한다.
    private static List<MapRoom> runRooms;
    private static MapRoom currentRoom;
    private static MapRoom pendingRoom;

    // 현재 방과 실제로 지나온 순서를 따로 관리한다.
    private static readonly List<MapRoom> route = new List<MapRoom>();
    private readonly List<(MapRoom from, MapRoom to, MapTrail trail)> paths =
        new List<(MapRoom, MapRoom, MapTrail)>();
    private readonly Dictionary<MapRoom, GameObject> checks = new Dictionary<MapRoom, GameObject>();

    [Header("현재 위치 표시")]
    [SerializeField] private Color routeColor = new Color32(255, 195, 58, 255);
    [SerializeField] private Sprite playerMarker;
    private RectTransform marker;
    private Outline highlight;
    private Vector2 markerHome;
    // 전투 씬에서 마지막으로 선택한 노드가 보스 방인지 확인한다.
    public static bool IsBossBattle
    {
        get
        {
            return pendingRoom != null && pendingRoom.Type == MapRoomType.Boss;
        }
    }

    // 현재 지도 화면에 생성된 버튼을 각 방과 연결한다.
    private readonly Dictionary<MapRoom, Button> roomButtons =
        new Dictionary<MapRoom, Button>();

    private RectTransform mapRoot;
    private ScrollRect mapScroll;
    private bool loadingRoom;

    // 에디터에서 Play를 다시 시작하거나 메인 메뉴에서 새 게임을 누르면 지도를 초기화한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetMap()
    {
        route.Clear();
        runRooms = null;
        currentRoom = null;
        pendingRoom = null;
    }

    // 지도 씬이 열리면 연결을 확인하고 이번 플레이의 지도를 그린다.
    private void Start()
    {
        mapRoot = GetComponent<RectTransform>();
        mapScroll = GetComponentInParent<ScrollRect>();

        if (!CheckSetup())
            return;

        // 새 게임이거나 지도 씬에서 바로 Play한 경우에만 지도를 생성한다.
        if (runRooms == null)
        {
            runRooms = MapGenerator.Generate();
            currentRoom = runRooms.Find(room => room.Type == MapRoomType.Start);
        }

        // 전투 보상이나 이벤트를 마치고 돌아오면 해당 방에서 진행을 이어간다.
        if (pendingRoom != null)
        {
            currentRoom = pendingRoom;
            pendingRoom = null;
        }

        SetMapSize();
        DrawMap();
        RefreshMap();
        SaveCheckpoint();
    }

    // 설정이 빠진 경우 Console에 확인할 위치를 표시한다.
    private bool CheckSetup()
    {
        if (mapRoot == null)
        {
            Debug.LogWarning("MapView를 RectTransform이 있는 MapRoot에 붙여줘.", this);
            return false;
        }

        if (mapScroll == null)
        {
            Debug.LogWarning("MapRoot를 Scroll View의 Viewport 아래에 넣어줘.", this);
            return false;
        }

        if (mapScroll.viewport == null || mapScroll.content != mapRoot)
        {
            Debug.LogWarning(
                "Scroll View의 Scroll Rect에서 Viewport에는 Viewport를, Content에는 MapRoot를 연결해줘.",
                this
            );
            return false;
        }

        if (startPrefab == null || battlePrefab == null || eventPrefab == null ||
            hpPrefab == null || bossPrefab == null)
        {
            Debug.LogWarning("MapView의 노드 버튼 프리팹 5칸을 모두 연결해줘.", this);
            return false;
        }

        return true;
    }

    // 지도는 Viewport 높이에 맞추고, 가로로는 지정한 너비만큼 펼친다.
    private void SetMapSize()
    {
        mapScroll.horizontal = true;
        mapScroll.vertical = false;
        mapScroll.movementType = ScrollRect.MovementType.Clamped;

        Canvas.ForceUpdateCanvases();

        float width = Mathf.Max(mapWidth, mapScroll.viewport.rect.width);

        mapRoot.anchorMin = new Vector2(0f, 0f);
        mapRoot.anchorMax = new Vector2(0f, 1f);
        mapRoot.pivot = new Vector2(0.5f, 0.5f);
        mapRoot.localScale = Vector3.one;
        mapRoot.sizeDelta = new Vector2(width, 0f);
        mapRoot.anchoredPosition = new Vector2(width * 0.5f, 0f);

        mapRoot.ForceUpdateRectTransforms();
    }

    // 오솔길을 먼저 만든 뒤 그 위에 버튼을 올린다.
    private void DrawMap()
    {
        int seed = GetTrailSeed();
        foreach (MapRoom room in runRooms)
        {
            foreach (MapRoom nextRoom in room.NextRooms)
            {
                int edge = (room.Column * MapGenerator.RowCount + room.Row) * MapGenerator.RowCount + nextRoom.Row;
                var obj = new GameObject($"Trail_{room.Column}_{room.Row}_{nextRoom.Row}",
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(MapTrail));
                obj.transform.SetParent(mapRoot, false);
                var trail = obj.GetComponent<MapTrail>();

                // 방을 불러오는 순서와 무관하게 같은 구간에 큰 굽이를 유지한다.
                // 그림과 폭을 고르는 기존 난수는 그대로 두고 평소 굴곡만 8%로 줄인다.
                int curveSeed = unchecked(seed ^ (edge * (int)0x9E3779B9u));
                bool winding = new System.Random(curveSeed).NextDouble() < trailCurveChance;
                float bend = winding ? trailBend : trailBend * 0.08f;
                trail.Build(GetRoomPosition(room), GetRoomPosition(nextRoom), trailTexture,
                    unchecked(seed + edge * 104729), mapRoot.rect.height / MapGenerator.RowCount,
                    bend, trailWidth);
                paths.Add((room, nextRoom, trail));
            }
        }

        foreach (MapRoom room in runRooms)
        {
            CreateRoomButton(room);
        }
    }

    // 열은 왼쪽에서 오른쪽으로, 행은 위에서 아래로 배치한다.
    private Vector2 GetRoomPosition(MapRoom room)
    {
        int totalColumns = MapGenerator.MiddleColumnCount + 2;

        float cellWidth = mapRoot.rect.width / totalColumns;
        float cellHeight = mapRoot.rect.height / MapGenerator.RowCount;

        float x = mapRoot.rect.xMin + cellWidth * (room.Column + 0.5f);
        float y = mapRoot.rect.yMax - cellHeight * (room.Row + 0.5f);

        return new Vector2(x, y);
    }

    // 저장되는 방 종류와 갈림길에서 시드를 얻는다. 복귀와 이어하기에서도 같은 길을 그린다.
    // NextRooms는 불러올 때 순서가 달라질 수 있으므로 연결된 행을 비트로 모은다.
    private static int GetTrailSeed()
    {
        unchecked
        {
            int seed = 17;
            foreach (var room in runRooms)
            {
                int exits = 0;
                foreach (var next in room.NextRooms) exits |= 1 << next.Row;
                seed = (seed * 31 + (int)room.Type) * 31 + exits;
            }
            return seed;
        }
    }

    // 해당 방의 프리팹을 생성하고 클릭하면 그 방을 선택하도록 연결한다.
    private void CreateRoomButton(MapRoom room)
    {
        Button button = Instantiate(GetPrefab(room.Type), mapRoot, false);
        RectTransform rect = (RectTransform)button.transform;
        Vector2 center = new Vector2(0.5f, 0.5f);

        rect.anchorMin = center;
        rect.anchorMax = center;
        rect.pivot = center;
        rect.localScale = Vector3.one;
        rect.sizeDelta = new Vector2(nodeSize, nodeSize);
        rect.anchoredPosition = GetRoomPosition(room);

        button.name = $"{room.Type}_열{room.Column}_행{room.Row}";

        // 복제된 버튼의 클릭을 여기서 연결해 기존 씬 이동 함수의 중복 호출을 막는다.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => SelectRoom(room));
        button.gameObject.SetActive(true);

        roomButtons.Add(room, button);
    }

    // 방 종류에 맞는 버튼 프리팹을 반환한다.
    private Button GetPrefab(MapRoomType type)
    {
        switch (type)
        {
            case MapRoomType.Start:
                return startPrefab;
            case MapRoomType.Battle:
                return battlePrefab;
            case MapRoomType.Event:
                return eventPrefab;
            case MapRoomType.HP:
                return hpPrefab;
            case MapRoomType.Boss:
                return bossPrefab;
            default:
                throw new System.ArgumentOutOfRangeException(nameof(type));
        }
    }

    // 현재 방에서 선으로 연결된 다음 방만 누를 수 있도록 갱신한다.
    private void RefreshMap()
    {
        // 맵에 복귀한 방과 즉시 처리되는 회복 방을 같은 방식으로 기록한다.
        if (route.Count == 0 || route[route.Count - 1] != currentRoom)
            route.Add(currentRoom);

        foreach (var entry in roomButtons)
            UpdateRoom(entry.Key, entry.Value);

        UpdatePaths();
        MoveMarker();

        // 지도에 복귀하면 현재 방이 보이도록 가로 스크롤을 맞춘다.
        Canvas.ForceUpdateCanvases();
        mapScroll.StopMovement();

        float viewWidth = mapScroll.viewport.rect.width;
        float scrollRange = mapRoot.rect.width - viewWidth;

        if (scrollRange <= 0f)
            return;

        float roomX = GetRoomPosition(currentRoom).x - mapRoot.rect.xMin;
        float scrollPosition = (roomX - viewWidth * 0.5f) / scrollRange;

        mapScroll.horizontalNormalizedPosition = Mathf.Clamp01(scrollPosition);
    }

    [Header("미니어처 걸음")]
    [SerializeField, Range(1f, 3f)] private float portraitScale = 2f;
    [SerializeField, Range(0.35f, 2f)] private float walkDuration = 0.86f;
    [SerializeField, Range(2, 10)] private int stepCount = 5;
    [SerializeField, Range(0f, 0.18f)] private float hopHeight = 0.075f;
    [SerializeField, Range(0f, 22f)] private float stepTilt = 10f;
    [SerializeField, Range(0.05f, 0.6f)] private float arrivalPause = 0.18f;
    [SerializeField, Range(0f, 1f)] private float stepVolume = 0.24f;
    // 이동 시간, 걸음 수, 높이, 기울기, 도착 여운, 발소리 크기를 조절한다.

    private bool walking;
    private AudioSource feet;
    private AudioClip tap;

    private void PlayStep(int step)
    {
        if (stepVolume <= 0f || AudioSettings.outputSampleRate <= 0) return;
        if (!feet)
        {
            feet = gameObject.AddComponent<AudioSource>();
            feet.playOnAwake = false;
            feet.spatialBlend = 0f;
            const int rate = 24000;
            float[] samples = new float[2400];
            var noise = new System.Random(135);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float impact = Mathf.Sin(2f * Mathf.PI * (135f * t + 1.1f * (1f - Mathf.Exp(-75f * t))));
                float grit = (float)noise.NextDouble() * 2f - 1f;
                samples[i] = 0.68f * impact * Mathf.Exp(-55f * t) + 0.24f * grit * Mathf.Exp(-165f * t);
            }
            tap = AudioClip.Create("MapFootstep", samples.Length, 1, rate, false);
            tap.SetData(samples, 0);
            // 짧은 발소리를 한 번만 만들어 좌우 걸음에 번갈아 사용한다.
        }
        feet.pitch = step % 2 == 0 ? 0.92f : 1.12f;
        feet.PlayOneShot(tap, stepVolume);
    }

    private void OnDestroy()
    {
        if (tap) Destroy(tap);
    }

    private void SelectRoom(MapRoom room)
    {
        if (loadingRoom || walking || CircleTransition.Busy || !currentRoom.NextRooms.Contains(room)) return;
        string scene = null;
        switch (room.Type)
        {
            case MapRoomType.HP: break;
            case MapRoomType.Event: scene = eventSceneName; break;
            case MapRoomType.Boss: scene = bossSceneName; break;
            case MapRoomType.Battle: scene = battleSceneName; break;
            default: return;
        }
        if (room.Type != MapRoomType.HP &&
            (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene)))
        {
            Debug.LogWarning($"Build Profiles의 Scene List를 확인해 주세요. {scene}", this);
            return;
        }
        walking = true;
        StartCoroutine(WalkToRoom(room, scene));
        // 입력을 먼저 잠그고 목적지에 도착할 때까지 기존 방과 저장 상태를 유지한다.
    }

    private Vector2 GetMarkerHome(MapRoom room, out bool above)
    {
        Vector2 pos = GetRoomPosition(room);
        if (playerMarker)
        {
            above = false;
            return pos;
            // 미니어처는 노드 정중앙에 놓고 기본 화살표에만 여백을 둔다.
        }
        above = mapRoot.rect.yMax - pos.y >= nodeSize * 1.15f;
        Vector2 side = pos.x + nodeSize * 1.1f < mapRoot.rect.xMax ? Vector2.right : Vector2.left;
        return pos + (above ? Vector2.up : side) * (nodeSize * 0.75f);
        // 위쪽 공간이 부족하면 옆으로, 오른쪽 끝에서는 왼쪽으로 표시한다.
    }

    private System.Collections.IEnumerator WalkToRoom(MapRoom room, string scene)
    {
        Vector2 from = marker.anchoredPosition;
        Vector2 to = GetMarkerHome(room, out bool above);
        // 그려진 오솔길을 그대로 따라간다. 미니어처 대신 사용하는 위치 화살표는 기존 여백을 유지한다.
        MapTrail trail = paths.Find(p => p.from == currentRoom && p.to == room).trail;
        Vector2 target = GetRoomPosition(room);
        float width = mapScroll.viewport.rect.width;
        float range = mapRoot.rect.width - width;
        mapScroll.StopMovement();
        float scrollStart = Mathf.Clamp01(mapScroll.horizontalNormalizedPosition);
        float scrollEnd = range > 0f ? Mathf.Clamp01((target.x - mapRoot.rect.xMin - width * 0.5f) / range) : 0f;
        marker.SetAsLastSibling();
        int steps = Mathf.Clamp(stepCount, 2, 10);
        float duration = Mathf.Max(0.35f, walkDuration);
        float elapsed = 0f;
        int landed = 0;
        Quaternion endRotation = !above && !playerMarker ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;
        Quaternion startRotation = marker.localRotation;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float stride = t * steps;
            float hop = Mathf.Sin(Mathf.PI * (stride - Mathf.Floor(stride)));
            float sway = Mathf.Sin(Mathf.PI * stride);
            float progress = Mathf.SmoothStep(0f, 1f, t);
            Vector2 ground = playerMarker && trail ? trail.PointAt(progress) : Vector2.Lerp(from, to, progress);
            marker.anchoredPosition = ground + Vector2.up * (nodeSize * hopHeight * hop);
            marker.localRotation = Quaternion.Slerp(startRotation, endRotation, progress)
                * Quaternion.Euler(0f, 0f, stepTilt * sway);
            float squash = Mathf.Sin(2f * Mathf.PI * stride) * 0.05f;
            marker.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            // 한 걸음마다 상하로 튀고 좌우로 번갈아 기울며 착지할 때 살짝 눌린다.

            if (range > 0f)
            {
                mapScroll.StopMovement();
                mapScroll.horizontalNormalizedPosition = Mathf.Lerp(scrollStart, scrollEnd, progress);
            }
            if ((int)stride > landed)
            {
                landed = (int)stride;
                PlayStep(landed);
            }
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        markerHome = to;
        marker.anchoredPosition = to;
        marker.localRotation = endRotation;
        marker.localScale = Vector3.one;
        mapScroll.StopMovement();
        if (range > 0f) mapScroll.horizontalNormalizedPosition = scrollEnd;
        PlayStep(steps);
        yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, arrivalPause));
        // 마지막 발이 닿은 모습을 보여준 다음에만 방의 효과나 씬 전환을 실행한다.

        if (CircleTransition.Busy) { walking = false; MoveMarker(); yield break; }
        if (room.Type == MapRoomType.HP)
        {
            PlayerDataManager.GetOrCreate().Heal(healAmount);
            currentRoom = room;
            RefreshMap();
            SaveCheckpoint();
            walking = false;
            yield break;
        }
        walking = false;
        loadingRoom = true;
        pendingRoom = room;
        CircleTransition.LoadScene(scene);
        // 전투와 이벤트는 기존 복귀 처리에서 방문을 확정한다.
    }

    // 완료된 방만 저장한다. 전투와 이벤트 도중에는 마지막 지도 상태를 유지한다.
    private const string SaveKey = "Chameleon.Run.Map.v1";

    [System.Serializable]
    private class Checkpoint
    {
        public int[] types, edges, visited;
        public int room, hp, maxHP, swaps, total, best;
        public string[] cards, items;
    }

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    // 방 순서와 연결을 비트로 보관해 무작위 지도를 그대로 재구성한다.
    private static void SaveCheckpoint()
    {
        if (runRooms == null || currentRoom == null || pendingRoom != null)
            return;

        var player = PlayerDataManager.GetOrCreate();
        if (player.IsDead)
        {
            ClearCheckpoint();
            return;
        }

        var data = new Checkpoint
        {
            types = new int[runRooms.Count],
            edges = new int[runRooms.Count],
            visited = route.ConvertAll(room => runRooms.IndexOf(room)).ToArray(),
            room = runRooms.IndexOf(currentRoom),
            hp = player.CurrentHP,
            maxHP = player.MaxHP,
            swaps = RunStats.CardSwapCount,
            total = RunStats.TotalDamage,
            best = RunStats.MaxDamage,
            cards = System.Array.ConvertAll(RewardCardManager.Snapshot(), c => c ? c.name : ""),
            items = System.Array.ConvertAll(InventoryManager.Snapshot(), i => i ? i.name : "")
        };
        for (int i = 0; i < runRooms.Count; i++)
        {
            data.types[i] = (int)runRooms[i].Type;
            foreach (var next in runRooms[i].NextRooms)
                data.edges[i] |= 1 << runRooms.IndexOf(next);
        }
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    // 검증 단계에서는 진행 중인 게임을 건드리지 않는다.
    public static bool ReadCheckpoint(EnemyCardUI.CardPreview[] catalog, GameObject[] itemPool, bool apply)
    {
        if (!PlayerPrefs.HasKey(SaveKey) || catalog == null || itemPool == null)
            return false;
        Checkpoint data;
        try { data = JsonUtility.FromJson<Checkpoint>(PlayerPrefs.GetString(SaveKey)); }
        catch (System.ArgumentException) { return false; }

        const int count = MapGenerator.MiddleColumnCount * MapGenerator.RowCount + 2;
        if (data == null || data.types?.Length != count || data.edges?.Length != count ||
            data.room < 0 || data.room >= count - 1 || data.hp <= 0 || data.hp > data.maxHP ||
            data.cards?.Length != 4 || data.items?.Length != 4)
            return false;

        // 복원할 카드와 아이템을 실제 에셋에 연결한다.
        var cards = new CardData[4];
        var prefabs = new GameObject[4];
        var items = new GameObject[4];
        for (int i = 0; i < 4; i++)
        {
            if (!string.IsNullOrEmpty(data.cards[i]))
            {
                var entry = System.Array.Find(catalog, x => x != null && x.cardData &&
                    x.cardData.name == data.cards[i] && x.cardPrefab);
                if (entry == null) return false;
                cards[i] = entry.cardData;
                prefabs[i] = entry.cardPrefab;
            }
            if (!string.IsNullOrEmpty(data.items[i]))
            {
                items[i] = System.Array.Find(itemPool, x => x && x.name == data.items[i]);
                if (!items[i]) return false;
            }
        }

        // 생성기의 열 우선 순서대로 방을 만들고 다음 열로 이어지는 경로만 허용한다.
        var rooms = new List<MapRoom>();
        for (int i = 0; i < count; i++)
        {
            var type = (MapRoomType)data.types[i];
            if (i == 0 && type == MapRoomType.Start)
                rooms.Add(new MapRoom(0, 1, type));
            else if (i == count - 1 && type == MapRoomType.Boss)
                rooms.Add(new MapRoom(MapGenerator.MiddleColumnCount + 1, 1, type));
            else if (i > 0 && i < count - 1 && data.types[i] >= (int)MapRoomType.Battle &&
                     data.types[i] <= (int)MapRoomType.HP)
                rooms.Add(new MapRoom(1 + (i - 1) / MapGenerator.RowCount, (i - 1) % MapGenerator.RowCount, type));
            else return false;
        }
        for (int i = 0; i < count; i++)
        {
            for (int j = 0; j < count; j++)
            {
                if ((data.edges[i] & (1 << j)) == 0) continue;
                if (rooms[j].Column != rooms[i].Column + 1) return false;
                rooms[i].NextRooms.Add(rooms[j]);
            }
            if (i < count - 1 && rooms[i].NextRooms.Count == 0) return false;
        }
        if (!apply) return true;

        // 모든 참조를 찾은 뒤 한 번에 원정을 복구한다.
        // 예전 저장에는 경로가 없다. 검증되지 않은 과거 이동은 추측하지 않는다.
        route.Clear();
        if (data.visited != null && data.visited.Length <= count)
        {
            foreach (int index in data.visited)
            {
                if (index < 0 || index >= count ||
                    (route.Count > 0 && !route[route.Count - 1].NextRooms.Contains(rooms[index])))
                {
                    route.Clear();
                    break;
                }
                route.Add(rooms[index]);
            }
        }
        if (route.Count > 0 && route[route.Count - 1] != rooms[data.room])
            route.Clear();

        runRooms = rooms;
        currentRoom = rooms[data.room];
        pendingRoom = null;
        var player = PlayerDataManager.GetOrCreate();
        player.ResetForNewRun();
        player.SetEventHealth(data.hp, data.maxHP);
        RewardCardManager.Restore(cards, prefabs);
        InventoryManager.Restore(items);
        RunStats.Restore(data.swaps, data.total, data.best);
        return true;
    }

    // 방문 표시와 위치 화살표는 UI 이벤트를 가로채지 않는다.
    private Image AddSymbol(Transform parent, string label, Vector2 position, Vector2 size, float angle)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(Image));
        var image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = routeColor;
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0, 0, angle);
        return image;
    }

    // 현재 방은 금색 외곽선, 지나온 방은 체크, 선택 가능한 방은 밝은 원색으로 표시한다.
    private void UpdateRoom(MapRoom room, Button button)
    {
        bool here = room == currentRoom;
        bool next = currentRoom.NextRooms.Contains(room);
        bool visited = !here && route.Contains(room);
        var colors = button.colors;
        colors.fadeDuration = 0f;
        colors.disabledColor = here ? Color.white : (visited
            ? new Color(0.82f, 0.82f, 0.82f, 0.93f)
            : new Color(0.62f, 0.62f, 0.62f, 0.55f));
        button.colors = colors;
        button.interactable = next;
        button.transform.localScale = Vector3.one * (here ? 1.12f : 1f);

        if (visited && !checks.ContainsKey(room))
        {
            var badge = AddSymbol(button.transform, "Visited", new Vector2(0.33f, -0.33f) * nodeSize,
                Vector2.one * (nodeSize * 0.31f), 0);
            badge.color = new Color(0.09f, 0.065f, 0.04f, 0.97f);
            AddSymbol(badge.transform, "Short", new Vector2(-0.052f, -0.022f) * nodeSize,
                new Vector2(0.1f, 0.035f) * nodeSize, -45);
            AddSymbol(badge.transform, "Long", new Vector2(0.033f, 0.002f) * nodeSize,
                new Vector2(0.18f, 0.035f) * nodeSize, 48);
            checks.Add(room, badge.gameObject);
        }
        if (checks.TryGetValue(room, out var check)) check.SetActive(visited);
    }

    // 두 방이 실제 방문 순서상 연속할 때만 금색으로 연결한다.
    private void UpdatePaths()
    {
        foreach (var path in paths)
        {
            int i = route.IndexOf(path.from);
            bool walked = i >= 0 && i + 1 < route.Count && route[i + 1] == path.to;
            bool next = path.from == currentRoom;
            Color tint = walked ? routeColor : lineColor;
            if (!walked && !next) tint.a *= 0.52f;
            path.trail.SetStyle(tint, trailWidth * (walked ? 1.2f : next ? 1.1f : 0.88f));
        }
    }

    // 별도 이미지 없이도 V자 마커를 만든다. 스프라이트가 있으면 대신 표시한다.
    private void MoveMarker()
    {
        if (highlight != null) highlight.enabled = false;
        var button = roomButtons[currentRoom];
        if (button.targetGraphic != null)
        {
            highlight = button.targetGraphic.GetComponent<Outline>();
            if (!highlight) highlight = button.targetGraphic.gameObject.AddComponent<Outline>();
            highlight.effectColor = routeColor;
            highlight.effectDistance = new Vector2(4, -4);
            highlight.enabled = true;
        }
        if (!marker)
        {
            marker = new GameObject("CurrentRoomMarker", typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(mapRoot, false);
            marker.anchorMin = marker.anchorMax = marker.pivot = Vector2.one * 0.5f;
            marker.sizeDelta = Vector2.one * nodeSize * 0.36f;
            if (playerMarker)
            {
                var icon = AddSymbol(marker, "Portrait", Vector2.zero, marker.sizeDelta, 0);
                icon.sprite = playerMarker;
                icon.preserveAspect = true;
                icon.color = Color.white;
                icon.rectTransform.localScale = Vector3.one * portraitScale;
                // 노드 크기는 유지하고 초상화만 확대한다.
            }
            else
            {
                foreach (int sign in new[] { -1, 1 })
                    AddSymbol(marker, "Arrow", Vector2.right * (sign * nodeSize * 0.075f),
                        new Vector2(0.24f, 0.065f) * nodeSize, sign * 42);
            }
        }
        markerHome = GetMarkerHome(currentRoom, out bool above);
        marker.localRotation = !above && !playerMarker ? Quaternion.Euler(0, 0, -90) : Quaternion.identity;
        marker.anchoredPosition = markerHome;
    }

    // 대기 중에는 미니어처를 중앙에 고정하고 기본 화살표만 움직인다.
    private void Update()
    {
        if (marker && !playerMarker && !walking && !loadingRoom)
            marker.anchoredPosition = markerHome + Vector2.up *
                (nodeSize * 0.035f * Mathf.Sin(Time.unscaledTime * 3.6f));
    }
}
