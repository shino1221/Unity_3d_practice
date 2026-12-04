
using System;
using System.Reflection;
using UnityEngine;

public class PlayerControlLock : MonoBehaviour
{
    private MonoBehaviour playerControls;
    private MethodInfo setActionMethod;
    private PropertyInfo actionInProgressProperty;

    private bool isLocked;
    private bool wasActionInProgress;
    private bool hasPlayerControls;

    private bool previousInteractable;
    private bool previousBlocksRaycasts;

    private CanvasGroup lockedFadePanel;

    public bool IsLocked => isLocked;

    private void Awake()
    {
        FindPlayerControls();
    }

    // CapsulePlayerInput 자동 탐색
    private void FindPlayerControls()
    {
        playerControls = null;
        setActionMethod = null;
        actionInProgressProperty = null;

        // 먼저 현재 오브젝트에서 탐색
        MonoBehaviour[] localComponents = GetComponents<MonoBehaviour>();

        foreach (MonoBehaviour component in localComponents)
        {
            if (IsCapsulePlayerInput(component))
            {
                SetPlayerControls(component);
                return;
            }
        }

        // 현재 오브젝트에 없으면 씬 전체에서 탐색
        MonoBehaviour[] allComponents =
            FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);

        foreach (MonoBehaviour component in allComponents)
        {
            if (IsCapsulePlayerInput(component))
            {
                SetPlayerControls(component);
                return;
            }
        }

        // 플레이어가 없는 테스트 환경도 허용
        Debug.Log(
            "[PlayerControlLock] CapsulePlayerInput이 없습니다. " +
            "화면 패널만 관리합니다."
        );
    }

    // 필요한 함수와 속성이 있는 컴포넌트인지 확인
    private bool IsCapsulePlayerInput(MonoBehaviour component)
    {
        if (component == null)
            return false;

        if (component.GetType().Name != "CapsulePlayerInput")
            return false;

        Type componentType = component.GetType();

        MethodInfo method = componentType.GetMethod(
            "SetActionInProgress",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new Type[] { typeof(bool) },
            null
        );

        PropertyInfo property = componentType.GetProperty(
            "ActionInProgress",
            BindingFlags.Instance | BindingFlags.Public
        );

        return method != null &&
               property != null &&
               property.CanRead;
    }

    // 입력 컴포넌트의 함수와 속성 저장
    private void SetPlayerControls(MonoBehaviour component)
    {
        playerControls = component;

        Type componentType = component.GetType();

        setActionMethod = componentType.GetMethod(
            "SetActionInProgress",
            BindingFlags.Instance | BindingFlags.Public,
            null,
            new Type[] { typeof(bool) },
            null
        );

        actionInProgressProperty = componentType.GetProperty(
            "ActionInProgress",
            BindingFlags.Instance | BindingFlags.Public
        );

        hasPlayerControls = true;

        Debug.Log(
            "[PlayerControlLock] 입력 시스템 연결 성공: " +
            component.gameObject.name
        );
    }

    public bool LockControls(CanvasGroup fadePanel)
    {
        if (isLocked)
            return true;

        if (fadePanel == null)
        {
            Debug.LogError(
                "[PlayerControlLock] FadePanel이 없습니다."
            );

            return false;
        }

        // 입력 컴포넌트를 다시 탐색
        if (!hasPlayerControls ||
            playerControls == null)
        {
            FindPlayerControls();
        }

        // 기존 입력 상태 저장
        if (hasPlayerControls &&
            playerControls != null &&
            actionInProgressProperty != null)
        {
            try
            {
                wasActionInProgress =
                    (bool)actionInProgressProperty.GetValue(playerControls);
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[PlayerControlLock] 기존 입력 상태 확인 실패: " +
                    exception
                );

                return false;
            }

            // 실제 플레이어 입력 잠금
            if (!SetActionState(true))
                return false;
        }

        // 화면 패널 상태 저장
        previousInteractable = fadePanel.interactable;
        previousBlocksRaycasts = fadePanel.blocksRaycasts;

        lockedFadePanel = fadePanel;

        // 암전 패널이 UI 입력을 가로채도록 설정
        fadePanel.interactable = false;
        fadePanel.blocksRaycasts = true;

        isLocked = true;

        Debug.Log("[PlayerControlLock] 잠금 처리 완료");

        return true;
    }

    public void UnlockControls(CanvasGroup fadePanel)
    {
        RestoreControls(fadePanel);
    }

    private void RestoreControls(CanvasGroup fadePanel)
    {
        if (!isLocked)
            return;

        CanvasGroup targetPanel =
            lockedFadePanel != null ? lockedFadePanel : fadePanel;

        // 패널 설정 복구
        if (targetPanel != null)
        {
            targetPanel.interactable = previousInteractable;
            targetPanel.blocksRaycasts = previousBlocksRaycasts;
        }

        // 플레이어 입력 상태 복구
        if (hasPlayerControls &&
            playerControls != null)
        {
            SetActionState(wasActionInProgress);
        }

        lockedFadePanel = null;
        isLocked = false;

        Debug.Log("[PlayerControlLock] 잠금 해제 완료");
    }

    // CapsulePlayerInput의 입력 상태 변경 함수 호출
    private bool SetActionState(bool active)
    {
        if (playerControls == null || setActionMethod == null)
            return false;

        try
        {
            setActionMethod.Invoke(
                playerControls,
                new object[] { active }
            );

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[PlayerControlLock] 입력 상태 변경 실패: " +
                exception
            );

            return false;
        }
    }

    private void OnDisable()
    {
        if (isLocked)
            RestoreControls(lockedFadePanel);
    }
}
