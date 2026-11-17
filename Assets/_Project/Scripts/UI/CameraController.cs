using UnityEngine;

namespace CardNarrator.UI
{
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        public float MinZoom = 3f;
        public float MaxZoom = 8f;
        public Vector2 BoundsHalf = new Vector2(15f, 10f);

        Camera _cam;
        bool _panning;
        Vector3 _lastMouse;

        void Awake() => _cam = GetComponent<Camera>();

        void Update()
        {
            HandleZoom();
            HandlePan();
        }

        void HandleZoom()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.001f) return;
            _cam.orthographicSize = Mathf.Clamp(_cam.orthographicSize - scroll * 0.8f, MinZoom, MaxZoom);
            ClampPosition();
        }

        void HandlePan()
        {
            if (Input.GetMouseButtonDown(2)) { _panning = true; _lastMouse = Input.mousePosition; }
            if (Input.GetMouseButtonUp(2)) _panning = false;
            if (!_panning) return;
            Vector3 delta = Input.mousePosition - _lastMouse;
            _lastMouse = Input.mousePosition;
            float worldPerPixel = (2f * _cam.orthographicSize) / Screen.height;
            transform.position -= new Vector3(delta.x * worldPerPixel, delta.y * worldPerPixel, 0f);
            ClampPosition();
        }

        void ClampPosition()
        {
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            float minX = Mathf.Min(-BoundsHalf.x + halfW, BoundsHalf.x - halfW);
            float maxX = Mathf.Max(-BoundsHalf.x + halfW, BoundsHalf.x - halfW);
            float minY = Mathf.Min(-BoundsHalf.y + halfH, BoundsHalf.y - halfH);
            float maxY = Mathf.Max(-BoundsHalf.y + halfH, BoundsHalf.y - halfH);
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, minX, maxX);
            p.y = Mathf.Clamp(p.y, minY, maxY);
            transform.position = p;
        }
    }
}
