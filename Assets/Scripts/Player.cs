using System;
using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

public class Player : NetworkBehaviour
{
    [Header("Refs")]
    [SerializeField] private MeshRenderer[] modelParts;
    [SerializeField] private SimpleKCC kcc;
    [SerializeField] private Transform camTarget; // camera pivot (child of player)

    [Header("Look / Movement")]
    [SerializeField] private float lookSensitivity = 0.15f;
    [SerializeField] private float jumpImpulse = 10f;
    [SerializeField] private float baseSpeed = 5f;
    [SerializeField] private float sprintMultiplier = 1.5f;

    [Header("Crouch")]
    [SerializeField] private float crouchMultiplier = 0.5f;
    [SerializeField] private float crouchHeight = 1.2f;     // collider height when crouched (if you wire collider resize)
    [SerializeField] private float standingHeight = 1.8f;   // collider height when standing
    [SerializeField] private float camCrouchOffset = -0.4f; // visual dip when crouched

    [Header("Interact")]
    [SerializeField] private LayerMask interactMask;
    [SerializeField] private float interactDistance = 3f;

    // Networked state
    [Networked] private NetworkButtons PreviousButtons { get; set; }
    [Networked] public NetworkBool IsCrouching { get; set; }

    // Local cache
    private float _camDefaultLocalY;

    public override void Spawned()
    {
        kcc.SetGravity(Physics.gravity.y * 2f);

        // Cache camera default local height for crouch dip
        _camDefaultLocalY = camTarget.localPosition.y;

        if (HasInputAuthority)
        {
            foreach (var r in modelParts)
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

            CameraFollow.Singleton.SetTarget(camTarget);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetInput input))
            return;

        // Look
        kcc.AddLookRotation(input.LookDelta * lookSensitivity);
        UpdateCamTarget();

        // --- Buttons (edge + hold) ---
        var btns   = input.Buttons;
        bool jumpH = btns.IsSet(InputButton.Jump);
        bool sprintH = btns.IsSet(InputButton.Sprint);
        bool interactH = btns.IsSet(InputButton.Interact);

        // Toggle crouch on press edge
        if (btns.WasPressed(PreviousButtons, InputButton.Crouch))
            IsCrouching = !IsCrouching;

// If your SimpleKCC has a capsule resize API, uncomment and adjust:
/*
float h = IsCrouching ? crouchHeight : standingHeight;
float r = kcc.Radius; // or your KCC radius accessor if available
kcc.SetCapsule(r, h, h * 0.5f);
*/

        // --- Speed calc ---
        float moveSpeed = baseSpeed;
        if (sprintH && !IsCrouching) moveSpeed *= sprintMultiplier;
        if (IsCrouching)             moveSpeed *= crouchMultiplier;

        // --- Move ---
        Vector2 dir = input.Direction; // already clamped in OnInput if > 1
        Vector3 worldDir = kcc.TransformRotation * new Vector3(dir.x, 0f, dir.y);

        float jump = 0f;
        if (jumpH && kcc.IsGrounded)
            jump = jumpImpulse;

        kcc.Move(worldDir.normalized * moveSpeed, jump);

        // --- Interact (raycast from camera) ---
        if (interactH)
        {
            var origin = camTarget.position;
            var fwd    = camTarget.forward;

            if (Physics.Raycast(origin, fwd, out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Ignore))
            {
                var interactable = hit.collider.GetComponent<IInteractable>();
                if (interactable != null)
                    interactable.Interact(this);
            }
        }

        // Save for next tick (needed for WasPressed)
        PreviousButtons = btns;
    }

    public override void Render()
    {
        UpdateCamTarget();
    }

    private void UpdateCamTarget()
    {
        // Pitch from KCC, yaw handled on body (SimpleKCC convention)
        camTarget.localRotation = Quaternion.Euler(kcc.GetLookRotation().x, 0f, 0f);

        // Visual crouch dip (safe even if collider size stays constant)
        var p = camTarget.localPosition;
        p.y = _camDefaultLocalY + (IsCrouching ? camCrouchOffset : 0f);
        camTarget.localPosition = p;
    }
}
