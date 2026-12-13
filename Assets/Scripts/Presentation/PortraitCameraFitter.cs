using UnityEngine;

namespace FlowMaster.Presentation
{
    /// <summary>
    /// Automatically frames the 6x6 board cleanly for portrait mobile aspect ratios (9:16, 9:19.5, 3:4)
    /// while remaining fully playable in desktop editor preview windows.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PortraitCameraFitter : MonoBehaviour
    {
        [Header("Framing")]
        [SerializeField] private BoardView boardView;
        [SerializeField] private float pitchDegrees = 60f;
        [SerializeField] private float horizontalPadding = 1.18f;
        [SerializeField] private float verticalPadding = 1.50f;
        [SerializeField] private float verticalCenterOffset = -0.15f;
        [SerializeField] private Color backgroundColor = new Color(0.016f, 0.012f, 0.045f, 1f);

        private Camera _camera;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        public void BindBoard(BoardView view)
        {
            boardView = view;
            FitCamera();
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = backgroundColor;
            _camera.fieldOfView = 42f;
        }

        private void Start()
        {
            FitCamera();
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastScreenWidth || Screen.height != _lastScreenHeight)
            {
                FitCamera();
            }
        }

        public void FitCamera()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;

            float boardWidth = boardView != null ? boardView.WorldWidth : 6.9f;
            float boardDepth = boardView != null ? boardView.WorldDepth : 6.9f;
            Vector3 targetCenter = boardView != null ? boardView.transform.position : Vector3.zero;
            targetCenter.z += verticalCenterOffset;

            float aspect = _camera.aspect > 0.01f ? _camera.aspect : (9f / 16f);
            float vFovRad = _camera.fieldOfView * Mathf.Deg2Rad;
            float hFovRad = 2f * Mathf.Atan(Mathf.Tan(vFovRad * 0.5f) * aspect);

            float halfWidth = (boardWidth * horizontalPadding) * 0.5f;
            float halfDepthProjected = (boardDepth * verticalPadding * Mathf.Sin(pitchDegrees * Mathf.Deg2Rad)) * 0.5f;

            float distForWidth = halfWidth / Mathf.Max(0.1f, Mathf.Tan(hFovRad * 0.5f));
            float distForHeight = halfDepthProjected / Mathf.Max(0.1f, Mathf.Tan(vFovRad * 0.5f));
            float distance = Mathf.Max(distForWidth, distForHeight, 9.5f);

            Quaternion rot = Quaternion.Euler(pitchDegrees, 0f, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -distance);

            transform.position = targetCenter + offset;
            transform.rotation = rot;
        }
    }
}
