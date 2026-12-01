using UnityEngine;
using UnityEngine.XR;

/// <summary>Initializes only the study rig explicitly assigned in this scene.</summary>
[DefaultExecutionOrder(-500)]
[DisallowMultipleComponent]
public sealed class GroupStudyPlayerSetup : MonoBehaviour
{
    [SerializeField] private OVRCameraRig cameraRig;
    [SerializeField] private OVRManager manager;
    [SerializeField] private Camera desktopCamera;
    [SerializeField] private ExperimentLocomotion locomotion;
    [SerializeField] private CharacterController characterController;
    [SerializeField] private bool alignViewOnEntry;
    private AudioListener[] listeners;

    private void Start()
    {
        if (cameraRig == null || desktopCamera == null || locomotion == null || characterController == null)
        {
            Debug.LogError("Study player setup has missing scene references.", this);
            enabled = false;
            return;
        }
        locomotion.Initialize(cameraRig, manager, desktopCamera, characterController, ExperimentControlMode.VrController);
        if (alignViewOnEntry) cameraRig.UpdatedAnchors += AlignEntryView;
        SceneBucketManager.PrepareStudyScene(gameObject.scene, GetComponentInChildren<DM2350.Recording.RouteRecorder>(true));
        listeners = cameraRig.GetComponentsInChildren<AudioListener>(true);
        UpdateListeners();
    }

    private void LateUpdate() => UpdateListeners();

    private void OnDestroy()
    {
        if (cameraRig != null) cameraRig.UpdatedAnchors -= AlignEntryView;
    }

    private void AlignEntryView(OVRCameraRig rig)
    {
        var device = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (!device.TryGetFeatureValue(CommonUsages.isTracked, out var tracked) || !tracked) return;

        var head = rig.centerEyeAnchor;
        var headForward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (headForward.sqrMagnitude < 0.001f)
            headForward = Vector3.Cross(head.right, Vector3.up);

        var yaw = Vector3.SignedAngle(headForward, rig.transform.forward, Vector3.up);
        var trackingSpace = rig.trackingSpace;
        // Keep the headset's height and live tracking while aligning its horizontal pose to the scene spawn.
        trackingSpace.RotateAround(head.position, Vector3.up, yaw);
        trackingSpace.position += Vector3.ProjectOnPlane(rig.transform.position - head.position, Vector3.up);
        rig.UpdatedAnchors -= AlignEntryView;
    }

    private void UpdateListeners()
    {
        if (listeners == null) return;
        var selectedCamera = locomotion.ControlMode == ExperimentControlMode.DesktopGamepad
            ? desktopCamera : cameraRig.centerEyeAnchor.GetComponent<Camera>();
        foreach (var listener in listeners)
            listener.enabled = selectedCamera != null && selectedCamera.isActiveAndEnabled && listener.gameObject == selectedCamera.gameObject;
    }
}
