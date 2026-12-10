using System.Collections;
using UnityEngine;

public class HitShake : MonoBehaviour
{
    // 이동 거리는 캐릭터 부모의 로컬 좌표 기준이다.
    [Header("피격 흔들림")]
    [SerializeField, Min(0.01f)] private float duration = 0.18f;
    [SerializeField, Min(0f)] private float distance = 0.12f;
    [SerializeField, Range(1, 5)] private int shakeCount = 2;

    private Vector3 startPosition;
    private Coroutine shakeRoutine;

    // 맞은 순간 호출한다. 연속 피격 시 같은 출발점에서 다시 시작한다.
    public void Play()
    {
        if (!isActiveAndEnabled)
            return;

        if (shakeRoutine != null)
        {
            StopCoroutine(shakeRoutine);
            transform.localPosition = startPosition;
        }

        startPosition = transform.localPosition;
        shakeRoutine = StartCoroutine(Shake());
    }

    // 좌우로 왕복하면서 흔들리는 폭을 점점 줄인다.
    private IEnumerator Shake()
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float progress = elapsed / duration;
            float wave = Mathf.Sin(progress * shakeCount * 2f * Mathf.PI);
            float offsetX = wave * distance * (1f - progress);

            transform.localPosition = startPosition + Vector3.right * offsetX;

            yield return null;
            elapsed += Time.deltaTime;
        }

        transform.localPosition = startPosition;
        shakeRoutine = null;
    }

    // 흔들리는 도중 오브젝트가 꺼져도 원래 위치를 복구한다.
    private void OnDisable()
    {
        if (shakeRoutine == null)
            return;

        StopCoroutine(shakeRoutine);
        transform.localPosition = startPosition;
        shakeRoutine = null;
    }
}