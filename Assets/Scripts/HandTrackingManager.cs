using UnityEngine;

public class HandTrackingManager : MonoBehaviour
{
    [Header("OVR Hand References")]
    public OVRHand leftHand;
    public OVRHand rightHand;
    public OVRSkeleton leftSkeleton;
    public OVRSkeleton rightSkeleton;

    [Header("Zoom Gesture")]
    public float zoomThreshold = 0.03f;
    public float minDistance = 0.5f;
    public float maxDistance = 3f;
    private float prevHandDistance = -1f;

    [Header("References")]
    public VoiceInputManager voiceInputManager;
    public Transform canvasTransform;

    // 公开状态
    public bool IsLeftPinching { get; private set; }
    public bool IsRightPinching { get; private set; }
    public Vector3 LeftIndexTip { get; private set; }
    public Vector3 RightIndexTip { get; private set; }
    public Vector3 LeftPalmPos { get; private set; }
    public Vector3 RightPalmPos { get; private set; }
    public float ZoomDelta { get; private set; }

    private bool wasLeftPinching = false;

    void Update()
    {
        if (leftHand != null && leftHand.IsTracked)
            UpdateHandData(leftHand, leftSkeleton, true);

        if (rightHand != null && rightHand.IsTracked)
            UpdateHandData(rightHand, rightSkeleton, false);

        // 左手 Pinch → 开始/停止语音
        if (leftHand != null)
            IsLeftPinching = leftHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

        if (IsLeftPinching && !wasLeftPinching)
        {
            voiceInputManager?.ToggleVoice();
            Debug.Log("Left Pinch: Toggle Voice");
        }
        wasLeftPinching = IsLeftPinching;

        // 右手 Pinch → 射线点击 UI（由 Ray Interaction Building Block 处理）
        if (rightHand != null)
            IsRightPinching = rightHand.GetFingerIsPinching(OVRHand.HandFinger.Index);

        // Zoom 手势（双手张开/合拢调整面板距离）
        if (leftHand != null && rightHand != null &&
            leftHand.IsTracked && rightHand.IsTracked)
            DetectZoom();
    }

    void UpdateHandData(OVRHand hand, OVRSkeleton skeleton, bool isLeft)
    {
        if (skeleton == null) return;

        foreach (var bone in skeleton.Bones)
        {
            Vector3 pos = bone.Transform.position;
            switch (bone.Id)
            {
                case OVRSkeleton.BoneId.Hand_IndexTip:
                    if (isLeft) LeftIndexTip = pos;
                    else RightIndexTip = pos;
                    break;
                case OVRSkeleton.BoneId.Hand_WristRoot:
                    if (isLeft) LeftPalmPos = pos;
                    else RightPalmPos = pos;
                    break;
            }
        }
    }

    void DetectZoom()
    {
        float dist = Vector3.Distance(LeftPalmPos, RightPalmPos);
        if (prevHandDistance < 0f) { prevHandDistance = dist; return; }

        ZoomDelta = dist - prevHandDistance;

        if (Mathf.Abs(ZoomDelta) > zoomThreshold && canvasTransform != null)
        {
            Vector3 camForward = Camera.main.transform.forward;
            Vector3 currentPos = canvasTransform.position;
            float currentDist = Vector3.Distance(
                Camera.main.transform.position, currentPos);

            float newDist = Mathf.Clamp(
                currentDist + ZoomDelta, minDistance, maxDistance);

            canvasTransform.position = Camera.main.transform.position
                + camForward * newDist;

            Debug.Log(ZoomDelta > 0 ? "Zoom OUT" : "Zoom IN");
        }

        prevHandDistance = dist;
    }
}
