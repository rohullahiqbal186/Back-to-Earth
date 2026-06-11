using System.Collections;
using UnityEngine;

/// <summary>
/// When the shuttle launches, smoothly moves the XR Origin camera
/// to follow the shuttle toward the Earth window.
///
/// SETUP:
///   1. Add this script to any GameObject in scene (e.g. EndingSequence)
///   2. Assign xrOrigin → drag your XR Origin GameObject
///   3. Assign shuttleObject → drag your missile/shuttle GameObject
///   4. Assign earthLookTarget → empty Transform placed at Earth window
///   5. EndingSequence calls StartCameraFollow() when shuttle launches
/// </summary>
public class CameraFollowShuttle : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Drag your XR Origin GameObject here")]
    public Transform xrOrigin;

    [Tooltip("Drag your missile/shuttle GameObject here")]
    public Transform shuttleObject;

    [Tooltip("Empty Transform placed at the Earth window position")]
    public Transform earthLookTarget;

    [Header("Follow Settings")]
    [Tooltip("How fast the camera moves toward shuttle")]
    [SerializeField] float followSpeed = 1.5f;

    [Tooltip("How far behind the shuttle the camera stays")]
    [SerializeField] float followDistance = 1.5f;

    [Tooltip("How smoothly camera rotates to look at Earth")]
    [SerializeField] float rotationSpeed = 1.0f;

    [Tooltip("Total duration of the camera follow in seconds")]
    [SerializeField] float followDuration = 6f;

    // ── Called by EndingSequence when shuttle launches ──
    public void StartCameraFollow()
    {
        StartCoroutine(FollowShuttle());
    }

    IEnumerator FollowShuttle()
    {
        if (xrOrigin == null || shuttleObject == null)
        {
            Debug.LogWarning("[CameraFollow] xrOrigin or shuttleObject not assigned.");
            yield break;
        }

        Debug.Log("[CameraFollow] Camera starting to follow shuttle...");

        Vector3 startPosition = xrOrigin.position;
        Quaternion startRotation = xrOrigin.rotation;

        float elapsed = 0f;

        while (elapsed < followDuration && shuttleObject.gameObject.activeSelf)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / followDuration);

            // ── Move camera behind shuttle ──────────────────
            Vector3 targetPos = shuttleObject.position
                              - shuttleObject.forward * followDistance
                              + Vector3.up * 0.3f;

            xrOrigin.position = Vector3.Lerp(
                xrOrigin.position,
                targetPos,
                Time.deltaTime * followSpeed
            );

            // ── Rotate camera to look toward Earth ──────────
            if (earthLookTarget != null)
            {
                Vector3 directionToEarth = (earthLookTarget.position
                                         - xrOrigin.position).normalized;

                Quaternion targetRotation = Quaternion.LookRotation(directionToEarth);

                xrOrigin.rotation = Quaternion.Slerp(
                    xrOrigin.rotation,
                    targetRotation,
                    Time.deltaTime * rotationSpeed
                );
            }

            yield return null;
        }

        // ── Final look at Earth when shuttle arrives ────────
        if (earthLookTarget != null)
            yield return StartCoroutine(FinalLookAtEarth());

        Debug.Log("[CameraFollow] Camera follow complete.");
    }

    IEnumerator FinalLookAtEarth()
    {
        float t = 0f;
        float duration = 2f;
        Quaternion startRot = xrOrigin.rotation;

        Vector3 dir = (earthLookTarget.position - xrOrigin.position).normalized;
        Quaternion targetRot = Quaternion.LookRotation(dir);

        while (t < duration)
        {
            t += Time.deltaTime;
            xrOrigin.rotation = Quaternion.Slerp(startRot, targetRot, t / duration);
            yield return null;
        }
    }
}