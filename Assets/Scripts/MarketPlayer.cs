using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

[RequireComponent(typeof(CharacterController))]
public sealed class MarketPlayer : MonoBehaviour
{
    [SerializeField] float speed = 2.45f;
    [SerializeField] float eyeHeight = 1.64f;
    [SerializeField] float sensitivity = .14f;
    [SerializeField, Min(.1f)] float introDuration = 3.2f;
    enum Phase { Menu, Approach, Playing }
    Phase phase;
    public bool IsPlaying => phase == Phase.Playing;
    float elapsed;
    bool playerHidden;
    GameObject menu;
    static readonly int Walking = Animator.StringToHash("Walking");
    CharacterController body;
    Animator animator;
    Camera view;
    float yaw, pitch, fallSpeed;

    void Awake()
    {
        body = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        yaw = transform.eulerAngles.y;
        view = Camera.main;
        if (!view) return;
        view.nearClipPlane = .03f;
        PositionCamera(0f);
        menu = MarketStartMenu.Create(Play);
    }

    void OnEnable() => SetMouseLook(phase == Phase.Playing);
    void OnDisable() => SetMouseLook(false);

    void Play()
    {
        if (phase != Phase.Menu) return;
        phase = Phase.Approach;
        menu.SetActive(false);
        Destroy(menu);
        SetMouseLook(true);
    }

    static void SetMouseLook(bool active)
    {
        Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !active;
    }

    void Update()
    {
        if (phase != Phase.Playing) return;
        var mouse = Mouse.current;
        var keys = Keyboard.current;
        if (keys != null && keys.escapeKey.wasPressedThisFrame)
            SetMouseLook(false);
        else if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetMouseLook(true);
        }
        else if (mouse != null)
        {
            var delta = mouse.delta.ReadValue() * sensitivity;
            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        Vector3 input = Vector3.zero;
        if (keys != null && Cursor.lockState == CursorLockMode.Locked)
        {
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) input.z++;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) input.z--;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) input.x--;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) input.x++;
        }
        Step(transform.rotation * input.normalized, Time.deltaTime);
    }

    void Step(Vector3 direction, float dt)
    {
        if (dt <= 0f) return;
        fallSpeed = body.isGrounded ? -2f : Mathf.Max(-30f, fallSpeed + Physics.gravity.y * dt);
        var before = transform.position;
        body.Move((direction * speed + Vector3.up * fallSpeed) * dt);
        var moved = transform.position - before;
        moved.y = 0;
        animator.SetBool(Walking, direction.sqrMagnitude > .001f && moved.magnitude > .1f * dt);
    }

    void LateUpdate()
    {
        if (!view || phase == Phase.Menu) return;
        if (phase == Phase.Playing)
        {
            view.transform.SetPositionAndRotation(
                transform.position + Vector3.up * eyeHeight, Quaternion.Euler(pitch, yaw, 0));
            return;
        }

        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(elapsed / Mathf.Max(.1f, introDuration));
        PositionCamera(Mathf.SmoothStep(0f, 1f, progress));
        if (progress >= 1f) phase = Phase.Playing;
    }

    void PositionCamera(float t)
    {
        var eyes = transform.position + Vector3.up * eyeHeight;
        // Cross above the entrance sign before descending to eye level.
        float remaining = 1f - t;
        var offset = new Vector3(3.5f * remaining, 13f, -3f - 7f * remaining * remaining);
        var position = eyes + transform.rotation * (offset * remaining);
        var overview = transform.rotation * Quaternion.Euler(40f, -12f, 0f);
        view.fieldOfView = Mathf.Lerp(54f, 70f, t);
        view.transform.SetPositionAndRotation(position,
            Quaternion.Slerp(overview, transform.rotation, t));
        if (!playerHidden && (position - eyes).sqrMagnitude < .55f * .55f)
        {
            playerHidden = true;
            foreach (var part in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
                part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
    }
}
