
using UnityEngine;
using System.Collections;

public class BaseRepairCameraTest : MonoBehaviour
{
    [Header("거점 오브젝트")]
    [SerializeField] private GameObject baseOff;
    [SerializeField] private GameObject baseOn;

    [Header("카메라 설정")]
    [SerializeField] private Transform cameraView;
    [SerializeField] private float repairDistance = 3f;
    [SerializeField] private float holdDuration = 3f;
    [SerializeField] private float rayDistance = 100f;

    [Header("화면 암전 설정")]
    [SerializeField] private CanvasGroup fadePanel;
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float darkDuration = 0.5f;

    [Header("디버그 설정")]
    [SerializeField] private float logInterval = 0.2f;
    [SerializeField] private bool showDebugRay = true;

    [Header("거점 발광 설정")]
    [SerializeField] private Color glowColor = Color.cyan;
    [SerializeField] private float glowIntensity = 5f;
    [SerializeField] private float glowRange = 2f;

    private float holdTimer;
    private float logTimer;

    private bool isRepairing;
    private bool isRepaired;

    private bool wasLookingAtRepair;
    private bool wasInRange;
    private bool wasTargetDetected;

    private GameObject glowObject;
    private Light targetGlow;

    private void Start()
    {
        Debug.Log("[거점 복구 테스트] 초기화 시작");

        // 카메라 자동 탐색
        if (cameraView == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
                mainCamera = FindFirstObjectByType<Camera>();

            if (mainCamera != null)
            {
                cameraView = mainCamera.transform;
                Debug.Log("[거점 복구 테스트] 카메라 자동 연결 성공");
            }
        }

        // 필수 참조 확인
        if (cameraView == null ||
            baseOff == null ||
            baseOn == null ||
            fadePanel == null)
        {
            Debug.LogError(
                "[거점 복구 테스트] 카메라, BaseOff, BaseOn 또는 FadePanel이 누락되었습니다."
            );

            enabled = false;
            return;
        }

        if (baseOff == baseOn)
        {
            Debug.LogError(
                "[거점 복구 테스트] BaseOff와 BaseOn은 서로 다른 오브젝트여야 합니다."
            );

            enabled = false;
            return;
        }

        // 초기 거점 상태 설정
        baseOff.SetActive(true);
        baseOn.SetActive(false);

        fadePanel.alpha = 0f;

        // 발광 장치 생성
        CreateGlowLight();

        Debug.Log("[거점 복구 테스트] 초기화 완료");
    }

    private void Update()
    {
        if (isRepairing || isRepaired)
            return;

        if (cameraView == null)
            return;

        bool lookingAtRepair = IsLookingAtRepair();

        if (lookingAtRepair)
        {
            if (!wasLookingAtRepair)
            {
                Debug.Log("[거점 복구] 거점 조준 성공");
                wasLookingAtRepair = true;
            }

            holdTimer += Time.deltaTime;

            if (holdTimer >= holdDuration)
            {
                Debug.Log("[거점 복구] 시간 조건 충족!");

                StartCoroutine(RepairSequence());
            }
        }
        else
        {
            if (wasLookingAtRepair)
            {
                Debug.Log("[거점 복구] 조준 해제 - 진행 시간 초기화");
            }

            wasLookingAtRepair = false;
            holdTimer = 0f;
        }
    }

    private bool IsLookingAtRepair()
    {
        if (cameraView == null || baseOff == null)
            return false;

        Ray ray = new Ray(
            cameraView.position,
            cameraView.forward
        );

        if (showDebugRay)
        {
            Debug.DrawRay(
                ray.origin,
                ray.direction * rayDistance,
                Color.yellow
            );
        }

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            rayDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            bool isBaseObject =
                hit.transform == baseOff.transform ||
                hit.transform.IsChildOf(baseOff.transform);

            logTimer += Time.deltaTime;

            if (logTimer >= logInterval)
            {
                Debug.Log(
                    $"[거리 확인] 감지: {hit.transform.name} / " +
                    $"거리: {hit.distance:F2}m / " +
                    $"진행: {holdTimer:F1}s"
                );

                logTimer = 0f;
            }

            if (isBaseObject)
            {
                if (!wasTargetDetected)
                {
                    Debug.Log("[거점 복구] Base Off 감지");
                    wasTargetDetected = true;
                }

                UpdateGlowLight(hit.point);

                if (hit.distance <= repairDistance)
                {
                    if (!wasInRange)
                    {
                        Debug.Log(
                            $"[거점 복구] 접근 성공: {hit.distance:F2}m"
                        );
                    }

                    wasInRange = true;
                    return true;
                }

                wasInRange = false;
                return false;
            }

            if (wasTargetDetected || wasInRange)
            {
                Debug.Log(
                    "[거점 복구] 다른 오브젝트가 시선을 가림: " +
                    hit.transform.name
                );
            }

            wasTargetDetected = false;
            wasInRange = false;

            SetGlowActive(false);

            return false;
        }

        wasTargetDetected = false;
        wasInRange = false;

        SetGlowActive(false);

        logTimer += Time.deltaTime;

        if (logTimer >= logInterval)
        {
            Debug.Log("[거리 확인] 감지된 오브젝트 없음");
            logTimer = 0f;
        }

        return false;
    }

    private void CreateGlowLight()
    {
        glowObject = new GameObject("RepairTargetGlow");

        targetGlow = glowObject.AddComponent<Light>();

        targetGlow.type = LightType.Point;
        targetGlow.color = glowColor;
        targetGlow.intensity = glowIntensity;
        targetGlow.range = glowRange;
        targetGlow.shadows = LightShadows.None;
        targetGlow.enabled = false;

        Debug.Log("[거점 복구] 발광 장치 생성");
    }

    private void UpdateGlowLight(Vector3 hitPoint)
    {
        if (targetGlow == null)
            return;

        targetGlow.transform.position = hitPoint;
        targetGlow.enabled = true;
    }

    private void SetGlowActive(bool active)
    {
        if (targetGlow != null)
            targetGlow.enabled = active;
    }

    private IEnumerator RepairSequence()
    {
        if (isRepairing || isRepaired)
            yield break;

        isRepairing = true;

        Debug.Log("[거점 복구] 복구 절차 시작");

        SetGlowActive(false);

        // 화면 암전
        yield return StartCoroutine(Fade(1f));

        Debug.Log("[거점 복구] 화면 암전 완료");

        // 거점 교체
        baseOff.SetActive(false);
        baseOn.SetActive(true);

        isRepaired = true;

        Debug.Log("[거점 복구] 거점 교체 완료");

        // 암전 유지
        yield return new WaitForSecondsRealtime(darkDuration);

        // 화면 밝아짐
        yield return StartCoroutine(Fade(0f));

        isRepairing = false;

        Debug.Log("[거점 복구] 모든 복구 절차 완료!");
    }

    private IEnumerator Fade(float targetAlpha)
    {
        float startAlpha = fadePanel.alpha;
        float timer = 0f;

        if (fadeDuration <= 0f)
        {
            fadePanel.alpha = targetAlpha;
            yield break;
        }

        while (timer < fadeDuration)
        {
            timer += Time.unscaledDeltaTime;

            fadePanel.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                timer / fadeDuration
            );

            yield return null;
        }

        fadePanel.alpha = targetAlpha;
    }

    private void OnDisable()
    {
        StopAllCoroutines();

        isRepairing = false;
        holdTimer = 0f;

        if (fadePanel != null)
            fadePanel.alpha = 0f;

        SetGlowActive(false);
    }

    private void OnDestroy()
    {
        if (glowObject != null)
            Destroy(glowObject);
    }
}
