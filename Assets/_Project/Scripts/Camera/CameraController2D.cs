using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kantarellworld
{
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class CameraController2D : MonoBehaviour
    {
        [SerializeField] private Transform originalMushroom;
        [SerializeField] private Rect worldBounds = new Rect(-48, -14, 96, 36);
        [SerializeField, Min(0.1f)] private float panSpeed = 12;
        [SerializeField, Min(0.1f)] private float zoomSpeed = 1.4f;
        [SerializeField, Min(0.1f)] private float minimumZoom = 3;
        [SerializeField, Min(0.1f)] private float maximumZoom = 14;
        [SerializeField, Min(0.1f)] private float inspectionZoom = 7;
        [SerializeField] private float inspectionHeight = -0.5f;
        [SerializeField] private bool scalePanWithZoom = true;
        [SerializeField] private bool zoomTowardsCursor = true;
        private UnityEngine.Camera view;

        public void Configure(Transform original, Rect bounds)
        {
            originalMushroom = original;
            worldBounds = bounds;
            FocusOriginal();
        }

        private void Awake()
        {
            view = GetComponent<UnityEngine.Camera>();
            view.orthographic = true;
        }

        private void Start() => FocusOriginal();

        private void Update()
        {
            float horizontal = 0;
            float scroll = 0;
            bool focus = false;
            Vector2 pointer = Vector2.zero;
            bool hasPointer = false;
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                horizontal = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                focus = keyboard.spaceKey.wasPressedThisFrame;
            }
            if (Mouse.current != null)
            {
                scroll = Mouse.current.scroll.ReadValue().y / 120f;
                pointer = Mouse.current.position.ReadValue();
                hasPointer = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            horizontal = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            scroll = Input.mouseScrollDelta.y;
            focus = Input.GetKeyDown(KeyCode.Space);
            pointer = Input.mousePosition;
            hasPointer = true;
#endif
            PanInput(horizontal,Time.unscaledDeltaTime);
            if (hasPointer) ZoomInput(scroll,pointer);
            if (focus) FocusOriginal();
            ClampView(); // Also handles a resized Game window.
        }

        public void Pan(float distance)
        {
            transform.position += Vector3.right * distance;
            ClampView();
        }

        public void PanInput(float horizontal, float seconds)
        {
            if (!view) view = GetComponent<UnityEngine.Camera>();
            float zoomFactor = scalePanWithZoom ? view.orthographicSize / Mathf.Max(0.1f,inspectionZoom) : 1;
            Pan(Mathf.Clamp(horizontal,-1,1) * panSpeed * zoomFactor * seconds);
        }

        public void Zoom(float scroll)
        {
            if (!view) view = GetComponent<UnityEngine.Camera>();
            view.orthographicSize *= Mathf.Exp(-scroll * zoomSpeed * 0.12f);
            ClampView();
        }

        public void ZoomAt(float scroll, Vector2 anchor)
        {
            if (!view) view = GetComponent<UnityEngine.Camera>();
            float previousSize = view.orthographicSize;
            float previousX = transform.position.x;
            Zoom(scroll);
            // Only change horizontal framing: the ground cross-section remains in view.
            float ratio = view.orthographicSize / Mathf.Max(0.01f,previousSize);
            Vector3 position = transform.position;
            position.x = anchor.x + (previousX-anchor.x) * ratio;
            transform.position = position;
            ClampView();
        }

        public void ZoomInput(float scroll, Vector2 screenPosition)
        {
            if (scroll == 0 || PrototypeUI.ContainsScreenPoint(screenPosition) || screenPosition.x < 0
                || screenPosition.x >= Screen.width || screenPosition.y < 0 || screenPosition.y >= Screen.height) return;
            if (!view) view = GetComponent<UnityEngine.Camera>();
            Vector2 anchor = view.ScreenToWorldPoint(new Vector3(screenPosition.x,screenPosition.y,-transform.position.z));
            if (zoomTowardsCursor) ZoomAt(scroll,anchor); else Zoom(scroll);
        }

        public void FocusOriginal()
        {
            if (!view) view = GetComponent<UnityEngine.Camera>();
            view.orthographic = true;
            view.orthographicSize = inspectionZoom;
            transform.position = new Vector3(originalMushroom ? originalMushroom.position.x : 0,
                inspectionHeight, -10);
            ClampView();
        }

        private void ClampView()
        {
            if (!view) view = GetComponent<UnityEngine.Camera>();
            float aspect = Mathf.Max(0.01f, view.aspect);
            float fit = Mathf.Min(worldBounds.height / 2, worldBounds.width / (2 * aspect));
            float upper = Mathf.Min(maximumZoom, fit);
            view.orthographicSize = Mathf.Clamp(view.orthographicSize, Mathf.Min(minimumZoom, upper), upper);
            float halfHeight = view.orthographicSize;
            float halfWidth = halfHeight * aspect;
            Vector3 position = transform.position;
            position.x = Mathf.Clamp(position.x, worldBounds.xMin + halfWidth, worldBounds.xMax - halfWidth);
            position.y = Mathf.Clamp(position.y, worldBounds.yMin + halfHeight, worldBounds.yMax - halfHeight);
            transform.position = position;
        }
    }
}
