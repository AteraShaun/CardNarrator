using UnityEngine;

namespace CardNarrator.UI
{
    // 相机：稍稍倾斜俯视桌面的透视相机，位于桌面 y 方向的下方（-y 侧）向 +y 俯瞰，
    // 桌面的"远端"落在屏幕上方，符合自然的桌游视角。
    // 正交投影拍不出卡牌 z 抬升的悬浮感，因此运行时把相机转为透视：
    // 缩放 = 改变相机高度（越贴近桌面看得越近），中键拖动平移或 WASD 移动，
    // 视线落点夹在桌面范围内。
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        // 俯角（相对水平面的角度，始终为正）：数值越接近 90 桌面越平，
        // 但屏幕远端会露出桌面之外；数值越小桌面越陡但更满屏。56 是平衡点，可按手感微调。
        public float TiltAngle = 25f;
        public float FieldOfView = 24f;
        public float MinHeight = 6f;      // 相机离桌面最近 = 最大放大
        public float MaxHeight = 24f;     // 相机离桌面最远 = 最大缩小（拉远时屏幕远端会露出桌面外，属预期）
        public float StartHeight = 18.5f; // 16:9 开局能看到右下角的怀表和桌沿
        public float ZoomStep = 1.2f;     // 每格滚轮改变的高度
        public float MoveSpeed = 0.5f;    // WASD 移动速度系数（实际速度 = 系数 x 当前高度，屏幕手感一致）
        public Vector2 BoundsHalf = new Vector2(15f, 10f); // 桌面范围一半（世界单位）

        Camera _cam;
        bool _panning;
        Vector3 _lastMouse;
        Vector2 _target;   // 视线落在桌面上的点（平移围绕它进行）
        float _height;     // 当前相机高度（即缩放状态）

        void Awake()
        {
            _cam = GetComponent<Camera>();
            // 场景里配的是正交相机（拍不出悬浮），运行时统一转为透视俯视
            _cam.orthographic = false;
            _cam.fieldOfView = FieldOfView;
            _cam.nearClipPlane = 0.3f;
            _cam.farClipPlane = 200f;
            _target = new Vector2(transform.position.x, transform.position.y);
            // 只在开局补偿窄屏的水平视野，之后由玩家自由缩放和平移。
            _height = Mathf.Clamp(StartHeight * Mathf.Max(1f, (16f / 9f) / _cam.aspect), MinHeight, MaxHeight);
            ApplyTransform();
        }

        void Update()
        {
            HandleZoom();
            HandlePan();
            HandleKeyboard();
        }

        void HandleZoom()
        {
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) < 0.001f) return;
            // 缩放 = 抬高/降低相机高度：越低看得越近（放大），越高看得越广（缩小）
            _height = Mathf.Clamp(_height - scroll * ZoomStep, MinHeight, MaxHeight);
            ApplyTransform();
        }

        void HandlePan()
        {
            if (Input.GetMouseButtonDown(2)) { _panning = true; _lastMouse = Input.mousePosition; }
            if (Input.GetMouseButtonUp(2)) _panning = false;
            if (!_panning) return;
            Vector3 delta = Input.mousePosition - _lastMouse;
            _lastMouse = Input.mousePosition;
            // 抓桌拖动：把鼠标像素位移换算成桌面世界位移（随高度变化，近似值）
            float worldPerPixel =
                (2f * _height * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) / Screen.height;
            _target -= new Vector2(delta.x * worldPerPixel, delta.y * worldPerPixel);
            ClampTarget();
            ApplyTransform();
        }

        void HandleKeyboard()
        {
            // WASD 相机移动：W/S 沿桌面 y 方向前进/后退，A/D 左右平移；
            // 速度随高度缩放，不同缩放级别下按住扫过的屏幕距离大致一致
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) < 0.001f && Mathf.Abs(v) < 0.001f) return;
            float step = MoveSpeed * _height * Time.deltaTime;
            _target += new Vector2(h * step, v * step);
            ClampTarget();
            ApplyTransform();
        }

        void ClampTarget()
        {
            _target.x = Mathf.Clamp(_target.x, -BoundsHalf.x, BoundsHalf.x);
            _target.y = Mathf.Clamp(_target.y, -BoundsHalf.y, BoundsHalf.y);
        }

        // 由"视线落点 + 高度 + 俯角"反推相机位姿：
        // 相机放在桌面 y 方向下方（-y 侧）、按俯角后撤，旋转取负使视线朝 +y 俯视，
        // 保证视线正好穿过桌面上的落点
        void ApplyTransform()
        {
            float pitch = TiltAngle * Mathf.Deg2Rad;
            transform.rotation = Quaternion.Euler(-TiltAngle, 0f, 0f);
            transform.position = new Vector3(
                _target.x,
                _target.y - _height,
                -_height / Mathf.Tan(pitch));
        }
    }
}
