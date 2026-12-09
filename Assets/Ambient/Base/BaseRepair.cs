
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BaseRepair : MonoBehaviour
{
    [Header("거점 오브젝트")]
    [SerializeField] private GameObject baseOff;
    [SerializeField] private GameObject baseOn;

    [Header("카메라 설정")]
    [SerializeField] private Transform playerView;
    [SerializeField] private float interactDistance = 3f;

    [Header("상호작용 설정")]
    [SerializeField] private float holdDuration = 2.5f;

    [Header("화면 암전 설정")]
    [SerializeField] private CanvasGroup fadePanel;
    [SerializeField] private float fadeDuration = 0.3f;
    [SerializeField] private float darkDuration = 0.5f;

    [Header("입력 잠금 설정")]
    [SerializeField] private PlayerControlLock controlLock;

    private float holdTimer;
    private bool isHolding;
    private bool isRepairing;
    private bool isRepaired;
    private bool controlsLocked;

    private void Start()
    {
        if (playerView == null || !playerView.gameObject.activeInHierarchy)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
                mainCamera = FindFirstObjectByType<Camera>();

            if (mainCamera != null)
                playerView = mainCamera.transform;
        }

        if (controlLock == null)
            controlLock = GetComponent<PlayerControlLock>();

        if (controlLock == null)
            controlLock = gameObject.AddComponent<PlayerControlLock>();

        if (!FindRepairReferences())
        {
            enabled = false;
            return;
        }

        isRepaired = !baseOff.activeSelf && baseOn.activeSelf;

        fadePanel.alpha = 0f;

        Debug.Log("[거점 복구] 초기화 완료");
    }

    private void Update()
    {
        if (isRepairing || isRepaired) return;
        // 메뉴·인벤토리·다른 행동 중에는 수리 입력을 받지 않습니다.
        if (MinePrototype.Player.Instance == null || !MinePrototype.Player.Instance.Inventory.CanAct)
        {
            ResetHold();
            return;
        }
        if (playerView == null) return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null) return;

        // E키를 놓으면 진행 취소
        if (keyboard.eKey.wasReleasedThisFrame)
        {
            ResetHold();
            return;
        }

        // E키를 처음 누르면 상호작용 확인
        if (!isHolding && keyboard.eKey.wasPressedThisFrame)
        {
            if (IsLookingAtRepair())
            {
                isHolding = true;
                holdTimer = 0f;
            }
        }

        if (!isHolding) return;

        // 누르는 중 E키를 놓거나 대상에서 시선을 돌리면 취소
        if (!keyboard.eKey.isPressed || !IsLookingAtRepair())
        {
            ResetHold();
            return;
        }

        holdTimer += Time.deltaTime;

        if (holdTimer >= holdDuration)
        {
            ResetHold();
            StartCoroutine(RepairSequence());
        }
    }

    private bool IsLookingAtRepair()
    {
        if (playerView == null || baseOff == null)
            return false;

        if (Physics.Raycast(
            playerView.position,
            playerView.forward,
            out RaycastHit hit,
            interactDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            return hit.transform == baseOff.transform ||
                   hit.transform.IsChildOf(baseOff.transform);
        }

        return false;
    }

    private void ResetHold()
    {
        isHolding = false;
        holdTimer = 0f;
    }

    private IEnumerator RepairSequence()
    {
        if (!FindRepairReferences()) yield break;

        controlsLocked = controlLock != null && controlLock.LockControls(fadePanel);
        if (!controlsLocked) yield break;
        isRepairing = true;

        try
        {
            yield return StartCoroutine(Fade(1f));

            baseOff.SetActive(false);
            baseOn.SetActive(true);

            isRepaired = true;

            yield return new WaitForSecondsRealtime(darkDuration);

            yield return StartCoroutine(Fade(0f));
        }
        finally
        {
            if (controlsLocked && controlLock != null)
            {
                controlLock.UnlockControls(fadePanel);
                controlsLocked = false;
            }

            isRepairing = false;
        }
    }

    private bool FindRepairReferences()
    {
        if (baseOff == null ||
            baseOn == null ||
            fadePanel == null ||
            playerView == null)
        {
            Debug.LogError(
                "BaseRepair: BaseOff, BaseOn, FadePanel 또는 Camera 참조가 누락되었습니다."
            );

            return false;
        }

        if (baseOff == baseOn)
        {
            Debug.LogError(
                "BaseRepair: BaseOff와 BaseOn은 서로 다른 오브젝트여야 합니다."
            );

            return false;
        }

        if (baseOff == gameObject || baseOn == gameObject)
        {
            Debug.LogError(
                "BaseRepair: 이 스크립트는 BaseOff/BaseOn 외부에 있어야 합니다."
            );

            return false;
        }

        return true;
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
        ResetHold();

        if (controlsLocked && controlLock != null)
        {
            controlLock.UnlockControls(fadePanel);
            controlsLocked = false;
        }

        if (fadePanel != null)
            fadePanel.alpha = 0f;

        isRepairing = false;
    }
}
