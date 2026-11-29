using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

[RequireComponent(typeof(BoxCollider))]
public sealed class TrampolineBounce : MonoBehaviour
{
    public XRBodyTransformer body;
    public CharacterController player;
    public TeleportationProvider teleport;
    [Min(0.1f)] public float jumpHeight = 1.6f;

    BoxCollider pad;
    float speed;
    bool armed = true;

    void Awake() => pad = GetComponent<BoxCollider>();

    void OnEnable()
    {
        if (teleport) teleport.locomotionStarted += ResetSpeed;
    }

    void OnDisable()
    {
        if (teleport) teleport.locomotionStarted -= ResetSpeed;
    }

    void ResetSpeed(LocomotionProvider _) => speed = 0f;

    void OnTriggerEnter(Collider other) => TryBounce(other);
    void OnTriggerStay(Collider other) => TryBounce(other);

    void TryBounce(Collider other)
    {
        if (other != player || !armed || speed > 0f) return;
        float foot = player.bounds.min.y;
        if (foot < pad.bounds.min.y - player.skinWidth ||
            foot > pad.bounds.max.y + player.skinWidth) return;

        speed = Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * jumpHeight);
        armed = false;
    }

    void LateUpdate()
    {
        if (!player || !player.enabled || !body || body.constrainedBodyManipulator == null) return;
        Bounds zone = pad.bounds;
        Bounds capsule = player.bounds;
        // Sortir per dalt durant el salt no torna a armar el trampolí.
        if (capsule.max.x < zone.min.x || capsule.min.x > zone.max.x ||
            capsule.max.z < zone.min.z || capsule.min.z > zone.max.z) armed = true;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        float next = speed + Physics.gravity.y * dt;
        float dy = (speed + next) * 0.5f * dt;
        // XRI centra la càpsula sota el visor i crida CharacterController.Move.
        CollisionFlags hits = body.constrainedBodyManipulator.MoveBody(Vector3.up * dy);
        bool floor = dy <= 0f && (hits & CollisionFlags.Below) != 0;
        bool ceiling = dy > 0f && (hits & CollisionFlags.Above) != 0;
        speed = floor || ceiling ? 0f : next;
    }
}
