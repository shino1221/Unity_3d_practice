using MineSurvival;
using UnityEngine;

public class PlayerControlLock : MonoBehaviour
{
    CapsulePlayerInput controls; // 기존 플레이어의 이동·시점·도구 입력을 잠급니다.
    CanvasGroup lockedPanel; // 잠금을 해제할 때 원래 상태로 돌릴 암전 패널입니다.
    bool wasActionInProgress, wasInteractable, wasBlocking; // 잠그기 전 입력과 패널 상태입니다.
    public bool IsLocked { get; private set; }

    public bool LockControls(CanvasGroup panel)
    {
        if (IsLocked) return true;
        if (panel == null) return false;
        if (controls == null) controls = FindFirstObjectByType<CapsulePlayerInput>();
        if (controls == null) return false;

        wasActionInProgress = controls.ActionInProgress;
        wasInteractable = panel.interactable;
        wasBlocking = panel.blocksRaycasts;
        lockedPanel = panel;
        controls.SetActionInProgress(true);
        panel.interactable = false;
        panel.blocksRaycasts = true;
        IsLocked = true;
        return true;
    }

    public void UnlockControls(CanvasGroup panel)
    {
        if (!IsLocked) return;
        if (lockedPanel != null)
        {
            lockedPanel.interactable = wasInteractable;
            lockedPanel.blocksRaycasts = wasBlocking;
        }
        if (controls != null) controls.SetActionInProgress(wasActionInProgress);
        lockedPanel = null;
        IsLocked = false;
    }

    void OnDisable() => UnlockControls(lockedPanel);
}
