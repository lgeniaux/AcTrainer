using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AcTrainer
{
    class Esp
    {
        private readonly MemoryClient _memory;
        private readonly IntPtr _moduleBase;
        private readonly IntPtr _gameHwnd;
        private Thread? _thread;
        private OverlayForm? _overlay;
        private bool _running;

        public bool IsEnabled => _running;

        public Esp(MemoryClient memory, IntPtr moduleBase, IntPtr gameHwnd)
        {
            _memory = memory;
            _moduleBase = moduleBase;
            _gameHwnd = gameHwnd;
        }

        public void Toggle()
        {
            if (_running) Stop();
            else Start();
        }

        private void Start()
        {
            _running = true;
            _thread = new Thread(() =>
            {
                Application.EnableVisualStyles();
                _overlay = new OverlayForm(_memory, _moduleBase, _gameHwnd, () => _running);
                Application.Run(_overlay);
            });

            _thread.SetApartmentState(ApartmentState.STA);
            _thread.IsBackground = true;
            _thread.Start();
        }

        private void Stop()
        {
            _running = false;
            _overlay?.Invoke(() => _overlay?.Close());
            _thread = null;
            _overlay = null;
        }
    }

    struct CameraState
    {
        public float X;
        public float Y;
        public float Z;
        public float Yaw;
        public float Pitch;
    }

    class OverlayForm : Form
    {
        private readonly MemoryClient _memory;
        private readonly IntPtr _moduleBase;
        private readonly IntPtr _gameHwnd;
        private readonly Func<bool> _isRunning;
        private readonly System.Windows.Forms.Timer _timer;

        private const int MaxEntities = 64;
        private const float HorizontalFov = 90f;

        private int _gameX;
        private int _gameY;
        private int _gameW;
        private int _gameH;

        private readonly Pen _boxPen = new(Color.Lime, 2);
        private readonly Pen _linePen = new(Color.Red, 1);
        private readonly SolidBrush _textBrush = new(Color.Lime);
        private readonly Font _font = new("Consolas", 10, FontStyle.Bold);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        public OverlayForm(MemoryClient memory, IntPtr moduleBase, IntPtr gameHwnd, Func<bool> isRunning)
        {
            _memory = memory;
            _moduleBase = moduleBase;
            _gameHwnd = gameHwnd;
            _isRunning = isRunning;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            Bounds = Screen.PrimaryScreen!.Bounds;

            _timer = new System.Windows.Forms.Timer { Interval = 33 };
            _timer.Tick += (_, _) =>
            {
                if (!_isRunning())
                {
                    Close();
                    return;
                }

                SyncToGameWindow();
                Invalidate();
            };
            _timer.Start();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TRANSPARENT = 0x20;
                const int WS_EX_LAYERED = 0x80000;
                const int WS_EX_NOACTIVATE = 0x08000000;

                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        private void SyncToGameWindow()
        {
            if (!GetClientRect(_gameHwnd, out RECT clientRect))
                return;

            var topLeft = new POINT { X = 0, Y = 0 };
            ClientToScreen(_gameHwnd, ref topLeft);

            _gameX = topLeft.X;
            _gameY = topLeft.Y;
            _gameW = clientRect.Right - clientRect.Left;
            _gameH = clientRect.Bottom - clientRect.Top;

            if (_gameW <= 0 || _gameH <= 0)
                return;

            if (Left != _gameX || Top != _gameY || Width != _gameW || Height != _gameH)
                SetBounds(_gameX, _gameY, _gameW, _gameH);
        }

        private bool TryReadCamera(out CameraState camera)
        {
            camera = new CameraState();

            int? localEntityAddr = _memory.ReadInt(_moduleBase + GameOffsets.PlayerPtr);
            if (localEntityAddr == null || localEntityAddr.Value == 0)
                return false;

            var local = new PlayerAddresses((IntPtr)localEntityAddr.Value);

            float? x = _memory.ReadFloat(local.HeadX);
            float? y = _memory.ReadFloat(local.HeadY);
            float? z = _memory.ReadFloat(local.HeadZ);
            float? yaw = _memory.ReadFloat(local.Yaw);
            float? pitch = _memory.ReadFloat(local.Pitch);

            if (x == null || y == null || z == null || yaw == null || pitch == null)
                return false;

            camera.X = x.Value;
            camera.Y = y.Value;
            camera.Z = z.Value;
            camera.Yaw = yaw.Value;
            camera.Pitch = pitch.Value;
            return true;
        }

        private static float NormalizeAngle(float angle)
        {
            while (angle > 180f) angle -= 360f;
            while (angle < -180f) angle += 360f;
            return angle;
        }

        private bool TryProject(CameraState camera, float targetX, float targetY, float targetZ, out float screenX, out float screenY)
        {
            screenX = 0f;
            screenY = 0f;

            float dx = targetX - camera.X;
            float dy = targetY - camera.Y;
            float dz = targetZ - camera.Z;

            float distance2D = MathF.Sqrt(dx * dx + dy * dy);
            if (distance2D < 0.001f)
                return false;

            float targetYaw = MathF.Atan2(dy, dx) * (180f / MathF.PI) + 90f;
            float targetPitch = -MathF.Atan2(dz, distance2D) * (180f / MathF.PI);

            float deltaYaw = NormalizeAngle(targetYaw - camera.Yaw);

            float cameraPitch = -camera.Pitch;
            float deltaPitch = NormalizeAngle(targetPitch - cameraPitch);

            float halfHorizontalFov = HorizontalFov * 0.5f;
            float aspect = _gameW / (float)_gameH;
            float verticalFov = 2f * MathF.Atan(MathF.Tan(halfHorizontalFov * (MathF.PI / 180f)) / aspect) * (180f / MathF.PI);
            float halfVerticalFov = verticalFov * 0.5f;

            if (Math.Abs(deltaYaw) > halfHorizontalFov)
                return false;
            if (Math.Abs(deltaPitch) > halfVerticalFov)
                return false;

            screenX = (_gameW * 0.5f) + (deltaYaw / halfHorizontalFov) * (_gameW * 0.5f);
            screenY = (_gameH * 0.5f) + (deltaPitch / halfVerticalFov) * (_gameH * 0.5f);
            return true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_gameW <= 0 || _gameH <= 0)
                return;

            if (!TryReadCamera(out CameraState camera))
                return;

            int? entityCount = _memory.ReadInt(_moduleBase + GameOffsets.EntityCount);
            int? entityListAddr = _memory.ReadInt(_moduleBase + GameOffsets.EntityList);
            if (entityCount == null || entityListAddr == null)
                return;
            if (entityCount.Value <= 0 || entityCount.Value > MaxEntities)
                return;
            if (entityListAddr.Value == 0)
                return;

            for (int i = 0; i < entityCount.Value; i++)
            {
                int? entityAddr = _memory.ReadInt((IntPtr)(entityListAddr.Value + i * 4));
                if (entityAddr == null || entityAddr.Value == 0)
                    continue;

                var entity = new PlayerAddresses((IntPtr)entityAddr.Value);

                int? hp = _memory.ReadInt(entity.Health);
                if (hp == null || hp.Value <= 0)
                    continue;

                float? headX = _memory.ReadFloat(entity.HeadX);
                float? headY = _memory.ReadFloat(entity.HeadY);
                float? headZ = _memory.ReadFloat(entity.HeadZ);
                float? footX = _memory.ReadFloat(entity.FootX);
                float? footY = _memory.ReadFloat(entity.FootY);
                float? footZ = _memory.ReadFloat(entity.FootZ);

                if (headX == null || headY == null || headZ == null)
                    continue;
                if (footX == null || footY == null || footZ == null) 
                    continue;

                if (!TryProject(camera, headX.Value, headY.Value, headZ.Value, out float headScreenX, out float headScreenY))
                    continue;

                if (!TryProject(camera, footX.Value, footY.Value, footZ.Value, out float footScreenX, out float footScreenY))
                    continue;

                float boxHeight = Math.Abs(footScreenY - headScreenY);
                if (boxHeight < 2f || boxHeight > _gameH)
                    continue;

                float boxWidth = boxHeight * 0.5f;
                float boxX = headScreenX - boxWidth * 0.5f;
                float boxY = headScreenY;

                g.DrawRectangle(_boxPen, boxX, boxY, boxWidth, boxHeight);
                g.DrawLine(_linePen, _gameW * 0.5f, _gameH, footScreenX, footScreenY);
                g.DrawString($"{hp.Value} HP", _font, _textBrush, boxX, boxY - 16);
            }
        }
    }
}
