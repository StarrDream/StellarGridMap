using UnityEngine;

namespace GridMap.CameraController
{
    /// <summary>
    /// 2.5D angled top-down camera with WASD pan, mouse-wheel zoom,
    /// middle-mouse drag, Q/E rotation around the terrain center.
    /// Camera looks down at an adjustable pitch angle (default ~55°).
    /// </summary>
    public class TopDownCameraController : MonoBehaviour
    {
        [Header("View Angle")]
        [Range(30f, 90f)]
        public float pitch = 55f;
        public float distance = 45f;

        [Header("Pan")]
        public float keyboardPanSpeed = 30f;
        public float edgeScrollSpeed = 20f;
        public float edgeThreshold = 20f;
        [Tooltip("Delay in seconds before edge scroll activates (prevents camera drift on game start)")]
        public float edgeScrollStartDelay = 2f;
        [Tooltip("Enable edge scrolling with mouse at screen edges")]
        public bool enableEdgeScroll = true;

        [Header("Zoom")]
        public float zoomSpeed = 5f;
        public float minDistance = 10f;
        public float maxDistance = 120f;

        [Header("Drag")]
        public float dragSpeed = 0.08f;

        [Header("Rotation")]
        public float rotationSpeed = 60f;

        [Header("Bounds")]
        public bool clampPosition = true;
        public Vector2 minBounds = new Vector2(0, 0);
        public Vector2 maxBounds = new Vector2(308, 308);

        private UnityEngine.Camera cam;
        private Vector3 focusPoint;
        private float currentYaw;
        private float currentDistance;
        private Vector3 dragOrigin;
        private float startTime;
        private bool focusInitialized;

        void Awake()
        {
            cam = GetComponent<UnityEngine.Camera>();
            cam.orthographic = false;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 1000f;
            currentDistance = distance;
            // Don't initialize focusPoint here — wait for FocusOn() call from GameManager
        }

        void Start()
        {
            startTime = Time.time;
            if (!focusInitialized)
            {
                // Fallback: focus on transform position
                focusPoint = transform.position;
                focusPoint.y = 0f;
            }
            UpdateCameraTransform();
        }

        void Update()
        {
            HandleKeyboardPan();
            HandleEdgeScroll();
            HandleZoom();
            HandleDrag();
            HandleRotation();
            UpdateCameraTransform();
        }

        private void HandleKeyboardPan()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) < 0.01f && Mathf.Abs(v) < 0.01f) return;

            Vector3 forward = GetGroundForward();
            Vector3 right = GetGroundRight();

            Vector3 move = (forward * v + right * h) * keyboardPanSpeed * Time.deltaTime;
            focusPoint += move;
            ClampFocusPoint();
        }

        private void HandleEdgeScroll()
        {
            if (!enableEdgeScroll) return;
            if (Time.time - startTime < edgeScrollStartDelay) return;

            // Don't edge scroll when mouse is over UI
            if (IsPointerOverUI()) return;

            Vector3 mouse = Input.mousePosition;
            Vector3 move = Vector3.zero;

            if (mouse.x <= edgeThreshold && mouse.x >= 0) move -= GetGroundRight();
            else if (mouse.x >= Screen.width - edgeThreshold) move += GetGroundRight();

            if (mouse.y <= edgeThreshold && mouse.y >= 0) move -= GetGroundForward();
            else if (mouse.y >= Screen.height - edgeThreshold) move += GetGroundForward();

            if (move != Vector3.zero)
            {
                move.Normalize();
                focusPoint += move * edgeScrollSpeed * Time.deltaTime;
                ClampFocusPoint();
            }
        }

        private void HandleZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                currentDistance -= scroll * zoomSpeed * 10f;
                currentDistance = Mathf.Clamp(currentDistance, minDistance, maxDistance);
            }
        }

        private void HandleDrag()
        {
            if (Input.GetMouseButtonDown(2))
                dragOrigin = Input.mousePosition;

            if (Input.GetMouseButton(2))
            {
                Vector3 diff = (Vector3)Input.mousePosition - dragOrigin;
                float zoomFactor = currentDistance / 25f;
                diff *= dragSpeed * zoomFactor;

                Vector3 right = GetGroundRight();
                Vector3 forward = GetGroundForward();

                focusPoint -= right * diff.x + forward * diff.y;
                ClampFocusPoint();
                dragOrigin = Input.mousePosition;
            }
        }

        private void HandleRotation()
        {
            if (Input.GetKey(KeyCode.Q))
                currentYaw -= rotationSpeed * Time.deltaTime;
            if (Input.GetKey(KeyCode.E))
                currentYaw += rotationSpeed * Time.deltaTime;
        }

        private void UpdateCameraTransform()
        {
            float pitchRad = pitch * Mathf.Deg2Rad;
            float yawRad = currentYaw * Mathf.Deg2Rad;

            float horizDist = currentDistance * Mathf.Cos(pitchRad);
            float vertDist = currentDistance * Mathf.Sin(pitchRad);

            Vector3 offset = new Vector3(
                horizDist * Mathf.Sin(yawRad),
                vertDist,
                horizDist * Mathf.Cos(yawRad)
            );

            transform.position = focusPoint + offset;
            transform.LookAt(focusPoint);
        }

        private Vector3 GetGroundForward()
        {
            Vector3 f = transform.forward;
            f.y = 0;
            if (f.sqrMagnitude < 0.001f) return Vector3.forward;
            return f.normalized;
        }

        private Vector3 GetGroundRight()
        {
            Vector3 r = transform.right;
            r.y = 0;
            if (r.sqrMagnitude < 0.001f) return Vector3.right;
            return r.normalized;
        }

        private void ClampFocusPoint()
        {
            if (!clampPosition) return;

            float pitchRad = pitch * Mathf.Deg2Rad;
            float vertDist = currentDistance * Mathf.Cos(pitchRad);
            float fovRad = cam.fieldOfView * Mathf.Deg2Rad;
            float halfViewV = vertDist * Mathf.Tan(fovRad * 0.5f);
            float aspect = (float)Screen.width / Screen.height;
            float halfViewH = halfViewV * aspect;

            float margin = halfViewH * 0.05f;
            focusPoint.x = Mathf.Clamp(focusPoint.x, minBounds.x + margin, maxBounds.x - margin);
            float marginZ = halfViewV * 0.05f;
            focusPoint.z = Mathf.Clamp(focusPoint.z, minBounds.y + marginZ, maxBounds.y - marginZ);
            focusPoint.y = 0f;
        }

        /// <summary>Set the camera focus to look at a specific world position.</summary>
        public void FocusOn(Vector3 worldPos)
        {
            focusPoint = worldPos;
            focusPoint.y = 0f;
            focusInitialized = true;
            UpdateCameraTransform();
        }

        /// <summary>Set camera distance (zoom level).</summary>
        public void SetDistance(float dist)
        {
            currentDistance = Mathf.Clamp(dist, minDistance, maxDistance);
            distance = currentDistance;
            UpdateCameraTransform();
        }

        /// <summary>Set position bounds based on terrain dimensions. offset = border wall start.</summary>
        public void SetBounds(float mapWidth, float mapHeight, float offset = 0f)
        {
            minBounds = new Vector2(offset, offset);
            maxBounds = new Vector2(offset + mapWidth, offset + mapHeight);
        }

        private static bool IsPointerOverUI()
        {
            return UnityEngine.EventSystems.EventSystem.current != null &&
                   UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
    }
}
