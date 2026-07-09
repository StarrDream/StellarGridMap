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
        public float distance = 25f;

        [Header("Pan")]
        public float keyboardPanSpeed = 20f;
        public float edgeScrollSpeed = 15f;
        public float edgeThreshold = 25f;

        [Header("Zoom")]
        public float zoomSpeed = 5f;
        public float minDistance = 8f;
        public float maxDistance = 60f;

        [Header("Drag")]
        public float dragSpeed = 0.08f;

        [Header("Rotation")]
        public float rotationSpeed = 60f;

        [Header("Bounds")]
        public bool clampPosition = true;
        public Vector2 minBounds = new Vector2(-20, -20);
        public Vector2 maxBounds = new Vector2(100, 100);

        private UnityEngine.Camera cam;
        private Vector3 focusPoint;
        private float currentYaw;
        private float currentDistance;
        private Vector3 dragOrigin;

        void Awake()
        {
            cam = GetComponent<UnityEngine.Camera>();
            cam.orthographic = false;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 500f;
            currentDistance = distance;
            focusPoint = transform.position + transform.forward * distance;
        }

        void Start()
        {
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

            // Pan on the XZ plane relative to camera yaw
            Vector3 forward = GetGroundForward();
            Vector3 right = GetGroundRight();

            Vector3 move = (forward * v + right * h) * keyboardPanSpeed * Time.deltaTime;
            focusPoint += move;
            ClampFocusPoint();
        }

        private void HandleEdgeScroll()
        {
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

            // Spherical coordinates: offset from focus point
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
            // Forward projected onto XZ plane
            Vector3 f = transform.forward;
            f.y = 0;
            return f.normalized;
        }

        private Vector3 GetGroundRight()
        {
            Vector3 r = transform.right;
            r.y = 0;
            return r.normalized;
        }

        private void ClampFocusPoint()
        {
            if (!clampPosition) return;

            // Calculate how much the camera can see at the current distance/pitch
            // This prevents the camera from looking outside the terrain edges
            float pitchRad = pitch * Mathf.Deg2Rad;
            float vertDist = currentDistance * Mathf.Cos(pitchRad);
            float horizDist = currentDistance * Mathf.Sin(pitchRad);
            float fovRad = cam.fieldOfView * Mathf.Deg2Rad;
            float halfViewV = vertDist * Mathf.Tan(fovRad * 0.5f);
            float aspect = (float)Screen.width / Screen.height;
            float halfViewH = halfViewV * aspect;

            // Clamp so camera never sees beyond terrain
            float margin = halfViewH * 0.5f;
            focusPoint.x = Mathf.Clamp(focusPoint.x, minBounds.x + margin, maxBounds.x - margin);
            float marginZ = halfViewV * 0.5f;
            focusPoint.z = Mathf.Clamp(focusPoint.z, minBounds.y + marginZ, maxBounds.y - marginZ);
            focusPoint.y = 0f;
        }

        /// <summary>Set the camera focus to look at a specific world position.</summary>
        public void FocusOn(Vector3 worldPos)
        {
            focusPoint = worldPos;
            focusPoint.y = 0f;
            UpdateCameraTransform();
        }

        /// <summary>Set position bounds based on terrain dimensions. offset = border wall start.</summary>
        public void SetBounds(float mapWidth, float mapHeight, float offset = 0f)
        {
            minBounds = new Vector2(offset, offset);
            maxBounds = new Vector2(offset + mapWidth, offset + mapHeight);
        }
    }
}
