using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Attach to XR Origin.
/// Configures Direct Interactors on both hands so they correctly
/// detect and interact with GrabbableItem objects.
///
/// SETUP GUIDE:
/// ───────────────────────────────────────────────────────────────────────────
/// 1. XR Origin hierarchy (already done per your notes):
///    XR Origin
///    ├── Camera Offset
///    │   └── Main Camera
///    ├── Hand Visualizer
///    ├── Left Hand Tracking
///    │   └── Left Hand Direct Interactor   ← needs XRDirectInteractor + SphereCollider
///    └── Right Hand Tracking
///        └── Right Hand Direct Interactor  ← needs XRDirectInteractor + SphereCollider
///
/// 2. On each "Direct Interactor" child object add:
///    - XRDirectInteractor component
///    - SphereCollider (IsTrigger = true, Radius ≈ 0.05)
///    - Rigidbody (IsKinematic = true)
///
/// 3. Item prefabs need:
///    - XRGrabInteractable component
///    - Rigidbody (NOT kinematic)
///    - Collider (Box or Sphere, NOT trigger)
///    - GrabbableItem.cs (this project's script)
///
/// 4. Interaction Layer Matrix (Edit → Project Settings → Physics):
///    Make sure "Default" layer can interact with itself (tick the grid).
/// ───────────────────────────────────────────────────────────────────────────
/// </summary>
public class XRHandPoser : MonoBehaviour
{
    [Header("Hand Interactors")]
    [SerializeField] XRDirectInteractor leftHandInteractor;
    [SerializeField] XRDirectInteractor rightHandInteractor;

    [Header("Haptics on Grab")]
    [SerializeField] float hapticAmplitude = 0.5f;
    [SerializeField] float hapticDuration  = 0.1f;

    void OnEnable()
    {
        HookInteractor(leftHandInteractor);
        HookInteractor(rightHandInteractor);
    }

    void OnDisable()
    {
        UnhookInteractor(leftHandInteractor);
        UnhookInteractor(rightHandInteractor);
    }

    void HookInteractor(XRDirectInteractor interactor)
    {
        if (interactor == null) return;
        interactor.selectEntered.AddListener(OnGrab);
        interactor.selectExited.AddListener(OnRelease);
    }

    void UnhookInteractor(XRDirectInteractor interactor)
    {
        if (interactor == null) return;
        interactor.selectEntered.RemoveListener(OnGrab);
        interactor.selectExited.RemoveListener(OnRelease);
    }

    void OnGrab(SelectEnterEventArgs args)
    {
        TriggerHaptic(args.interactorObject as XRBaseControllerInteractor, hapticAmplitude, hapticDuration);
    }

    void OnRelease(SelectExitEventArgs args)
    {
        TriggerHaptic(args.interactorObject as XRBaseControllerInteractor, hapticAmplitude * 0.3f, hapticDuration * 0.5f);
    }

    void TriggerHaptic(XRBaseControllerInteractor interactor, float amplitude, float duration)
    {
        if (interactor == null) return;
        interactor.SendHapticImpulse(amplitude, duration);
    }
}
