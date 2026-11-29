using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

[DefaultExecutionOrder(-300)]
public sealed class LocomotionModeSwitcher : MonoBehaviour
{
    public SnapTurnProvider snap;
    public ContinuousTurnProvider continuous;
    public Renderer vignette;
    public bool useSnap = true;
    public bool useVignette = true;

    readonly InputAction stick = new InputAction("Gir", InputActionType.Value,
        "<XRController>{RightHand}/primary2DAxis");
    readonly InputAction mode = new InputAction("Mode", InputActionType.Button,
        "<XRController>{LeftHand}/primaryButton");
    readonly InputAction comfort = new InputAction("Confort", InputActionType.Button,
        "<XRController>{LeftHand}/secondaryButton");
    bool armed;

    void OnEnable() { stick.Enable(); mode.Enable(); comfort.Enable(); }
    void OnDisable() { stick.Disable(); mode.Disable(); comfort.Disable(); }
    void OnDestroy() { stick.Dispose(); mode.Dispose(); comfort.Dispose(); }

    void Update()
    {
        var keys = Keyboard.current;
        if (mode.WasPressedThisFrame() || keys?.tKey.wasPressedThisFrame == true) useSnap = !useSnap;
        if (comfort.WasPressedThisFrame() || keys?.vKey.wasPressedThisFrame == true) useVignette = !useVignette;
        vignette.forceRenderingOff = !useVignette;

        var axis = stick.ReadValue<Vector2>();
        snap.rightHandTurnInput.manualValue = Vector2.zero;
        continuous.rightHandTurnInput.manualValue = Vector2.zero;

        // Deixa que XRI tanqui el gir anterior abans de desactivar el proveïdor.
        if (useSnap && continuous.enabled && continuous.isLocomotionActive ||
            !useSnap && snap.enabled && snap.isLocomotionActive) return;

        if (useSnap) continuous.enabled = false;
        else snap.enabled = false;
        snap.enabled = useSnap;
        continuous.enabled = !useSnap;

        if (axis.magnitude < 0.3f) armed = true;
        if (!useSnap) continuous.rightHandTurnInput.manualValue = axis;
        else if (armed && Mathf.Abs(axis.x) >= 0.7f && Mathf.Abs(axis.x) > Mathf.Abs(axis.y))
        {
            snap.rightHandTurnInput.manualValue = new Vector2(Mathf.Sign(axis.x), 0f);
            armed = false;
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var door = hit.rigidbody;
        if (!door || !door.TryGetComponent<HingeJoint>(out _)) return;
        var push = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up);
        if (push.sqrMagnitude > 0.1f)
            door.AddForceAtPosition(push * 28f * Time.deltaTime, hit.point, ForceMode.Impulse);
    }
}
