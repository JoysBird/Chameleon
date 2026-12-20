using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CircleTransition : MaskableGraphic
{
    // 게임 전체에서 하나의 화면 전환 오브젝트만 사용한다.
    private static CircleTransition instance;

    // 화면이 닫히고 열리는 시간을 설정한다.
    private const float fadeOutTime = 0.45f;
    private const float fadeInTime = 0.7f;

    // 화면이 완전히 검게 변한 뒤 유지할 시간이다.
    private const float blackScreenTime = 0.25f;

    // 원의 부드러움을 결정하는 꼭짓점 개수이다.
    private const int segments = 128;

    // 원의 현재 크기를 관리한다.
    // 1이면 화면 전체가 보이고 0이면 검은 화면이 된다.
    private float circleSize = 1f;

    // 현재 씬 전환이 진행 중인지 확인한다.
    private bool isTransitioning;
    public static bool Busy => instance != null && instance.isTransitioning;

    // 다른 스크립트에서 씬 전환을 요청할 때 사용하는 메서드이다.
    public static void LoadScene(string sceneName)
    {
        // 씬이 빌드 목록에 등록되어 있는지 확인한다.
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("씬을 불러올 수 없습니다: " + sceneName);
            return;
        }

        // 화면 전환 오브젝트가 없다면 자동으로 생성한다.
        if (instance == null)
            CreateTransition();

        // 이미 전환 중이라면 중복 요청을 방지한다.
        if (instance.isTransitioning)
            return;

        // 원형 화면 전환을 시작한다.
        instance.StartCoroutine(instance.TransitionRoutine(sceneName));
    }

    // 화면 전환에 사용할 Canvas와 원형 UI를 자동으로 생성한다.
    private static void CreateTransition()
    {
        // 화면 전환 전용 Canvas를 생성한다.
        GameObject canvasObject = new GameObject("TransitionCanvas");

        Canvas canvas = canvasObject.AddComponent<Canvas>();

        // 화면 전체에 UI를 표시하도록 설정한다.
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // 다른 UI보다 앞에 표시한다.
        canvas.sortingOrder = 32767;

        // 화면 전환 중 UI 클릭을 차단할 수 있도록 설정한다.
        canvasObject.AddComponent<GraphicRaycaster>();

        // 씬을 이동해도 화면 전환 오브젝트가 유지되도록 한다.
        DontDestroyOnLoad(canvasObject);

        // 원형 전환 효과를 그릴 UI 오브젝트를 생성한다.
        GameObject circleObject = new GameObject(
            "CircleTransition",
            typeof(RectTransform),
            typeof(CanvasRenderer)
        );

        // 생성한 오브젝트를 Canvas 아래에 배치한다.
        circleObject.transform.SetParent(canvasObject.transform, false);

        // 화면 전체 크기에 맞게 RectTransform을 설정한다.
        RectTransform rect = circleObject.GetComponent<RectTransform>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);

        // 원형 전환 효과를 담당하는 스크립트를 추가한다.
        instance = circleObject.AddComponent<CircleTransition>();

        // 화면을 덮을 색상을 검은색으로 설정한다.
        instance.color = Color.black;

        // 평소에는 클릭을 방해하지 않도록 한다.
        instance.raycastTarget = false;
    }

    // 페이드아웃, 씬 로딩, 페이드인을 순서대로 실행한다.
    private IEnumerator TransitionRoutine(string sceneName)
    {
        // 씬 전환 중이라는 상태를 기록한다.
        isTransitioning = true;

        // 전환 중 뒤에 있는 UI가 클릭되는 것을 방지한다.
        raycastTarget = true;

        // 화면 가장자리부터 중앙으로 원을 축소한다.
        yield return StartCoroutine(FadeCircle(1f, 0f, fadeOutTime));

        // 화면이 완전히 검게 덮인 상태를 잠시 유지한다.
        yield return new WaitForSecondsRealtime(blackScreenTime);

        // 다음 씬을 비동기 방식으로 불러온다.
        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);

        // 다음 씬의 로딩이 완료될 때까지 기다린다.
        if (operation != null)
            yield return operation;

        // 새 씬의 초기 UI가 준비될 시간을 한 프레임 확보한다.
        yield return null;

        // 화면 중앙에서 바깥쪽으로 원을 확대한다.
        yield return StartCoroutine(FadeCircle(0f, 1f, fadeInTime));

        // 화면 전환이 끝났으므로 UI 클릭을 다시 허용한다.
        raycastTarget = false;

        // 다음 씬 전환을 요청할 수 있도록 한다.
        isTransitioning = false;
    }

    // 원의 크기를 일정 시간 동안 부드럽게 변경한다.
    private IEnumerator FadeCircle(float start, float end, float duration)
    {
        // 애니메이션의 경과 시간을 초기화한다.
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // 게임이 일시정지되어 있어도 애니메이션을 진행한다.
            elapsed += Time.unscaledDeltaTime;

            // 현재 애니메이션의 진행률을 계산한다.
            float progress = Mathf.Clamp01(elapsed / duration);

            // 시작과 끝부분이 부드럽게 움직이도록 보정한다.
            float smooth = Mathf.SmoothStep(0f, 1f, progress);

            // 원의 크기를 변경한다.
            circleSize = Mathf.Lerp(start, end, smooth);

            // 변경된 원의 크기에 맞게 UI를 다시 그린다.
            SetVerticesDirty();

            yield return null;
        }

        // 애니메이션이 끝나면 정확한 최종 크기를 적용한다.
        circleSize = end;
        SetVerticesDirty();
    }

    // 중앙에 원형 구멍이 뚫린 검은색 UI를 그린다.
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        // 이전에 그려진 도형을 초기화한다.
        vh.Clear();

        // 화면이 완전히 열린 상태에서는 도형을 그리지 않는다.
        if (circleSize >= 1f)
            return;

        // 현재 화면의 크기와 중심 위치를 가져온다.
        Rect rect = rectTransform.rect;
        Vector2 center = rect.center;

        // 해상도와 관계없이 화면 모서리까지 덮을 수 있는 반지름을 계산한다.
        float maxRadius = rect.size.magnitude * 0.51f;

        // 중앙에 뚫려 있는 원의 반지름을 계산한다.
        float innerRadius = maxRadius * circleSize;

        // 화면 전체를 충분히 덮을 바깥쪽 반지름을 설정한다.
        float outerRadius = maxRadius * 1.1f;

        // 원을 구성하는 꼭짓점을 생성한다.
        for (int i = 0; i < segments; i++)
        {
            // 현재 꼭짓점의 각도를 계산한다.
            float angle = i * Mathf.PI * 2f / segments;

            // 해당 각도의 방향을 계산한다.
            Vector2 direction = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            );

            // 안쪽 원과 바깥쪽 원의 꼭짓점을 생성한다.
            Vector2 innerPoint = center + direction * innerRadius;
            Vector2 outerPoint = center + direction * outerRadius;

            vh.AddVert(innerPoint, color, Vector2.zero);
            vh.AddVert(outerPoint, color, Vector2.zero);
        }

        // 생성한 꼭짓점들을 삼각형으로 연결하여 검은색 영역을 만든다.
        for (int i = 0; i < segments; i++)
        {
            int current = i * 2;
            int next = ((i + 1) % segments) * 2;

            vh.AddTriangle(current, next, current + 1);
            vh.AddTriangle(current + 1, next, next + 1);
        }
    }
}