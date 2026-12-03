// ============================================================================
//  Học phần  : Đồ họa máy tính (Computer Graphics)
//  Bài       : Lab 05 (Buổi 5) – Thực hành 1 – Vẽ chi tiết bản vẽ xây dựng 2D
//  Tệp       : DrawingView.cs
//  Giảng viên: ThS. Nguyễn Văn Hải – hainv1@huce.edu.vn
//  Đơn vị    : NCM Tin học Xây dựng – Trường Đại học Xây dựng Hà Nội (HUCE)
// ============================================================================

using System;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace testKTR
{
    /// <summary>Một bản vẽ có thể hiển thị trên DrawingView (lưới trục, mặt cắt dầm, thép hình…).</summary>
    public interface IDrawingScene
    {
        /// <summary>Hộp bao theo tọa độ thực (mm, y hướng lên) – dùng cho Zoom Extents.</summary>
        Rect WorldBounds { get; }

        /// <summary>Vẽ toàn bộ bản vẽ qua Painter.</summary>
        void Draw(Painter p);
    }

    /// <summary>
    /// Vùng vẽ tự vẽ bằng OnRender (không dùng Shape): nhẹ, phù hợp bản vẽ nhiều đối tượng.
    /// Giữ ma trận nhìn _view (thế giới mm → màn hình DIP, lật trục y). Lăn chuột: zoom tại con trỏ
    /// (Matrix.ScaleAt); giữ chuột phải hoặc chuột giữa: pan (Matrix.Translate). Mỗi lần đổi _view chỉ cần
    /// InvalidateVisual() – WPF gọi lại OnRender.
    /// </summary>
    public sealed class DrawingView : FrameworkElement
    {
        private Matrix _view = Matrix.Identity;
        private IDrawingScene? _scene;
        private Point? _panLast;
        private bool _needFit = true;

        /// <summary>Báo tọa độ thực (mm) dưới con trỏ.</summary>
        public event Action<Point>? WorldMouseMove;

        /// <summary>Báo khi ma trận nhìn thay đổi (zoom, pan, đổi kích thước).</summary>
        public event Action? ViewChanged;

        public DrawingView()
        {
            ClipToBounds = true;
            Focusable = true;
            SizeChanged += (_, _) => { if (_needFit) ZoomExtents(); else InvalidateVisual(); };
        }

        public IDrawingScene? Scene
        {
            get => _scene;
            set { _scene = value; ZoomExtents(); }
        }

        /// <summary>Hệ số tỷ lệ s (DIP/mm).</summary>
        public double Scale => Math.Sqrt(Math.Abs(_view.M11 * _view.M22 - _view.M12 * _view.M21));

        /// <summary>Tỷ lệ bản vẽ tương đương 1 : N trên màn hình 96 DPI (1 DIP = 25,4/96 mm).</summary>
        public double ScaleDenominator => Scale > 0 ? 1 / (Scale * 25.4 / 96) : 0;

        public Matrix ViewMatrix => _view;

        /// <summary>Đưa toàn bộ bản vẽ vào khung nhìn, giữ tỷ lệ, lật trục y.</summary>
        public void ZoomExtents()
        {
            if (_scene is null || ActualWidth <= 0 || ActualHeight <= 0)
            {
                _needFit = true;
                InvalidateVisual();
                return;
            }
            _needFit = false;
            Rect b = _scene.WorldBounds;
            const double margin = 30;
            double s = Math.Min((ActualWidth - 2 * margin) / b.Width, (ActualHeight - 2 * margin) / b.Height);
            double cx = b.X + b.Width / 2, cy = b.Y + b.Height / 2;
            // xs = s·x + ox ;  ys = −s·y + oy   (vector hàng của WPF: M11 = s, M22 = −s)
            _view = new Matrix(s, 0, 0, -s, ActualWidth / 2 - s * cx, ActualHeight / 2 + s * cy);
            InvalidateVisual();
            ViewChanged?.Invoke();
        }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(RenderSize));   // nền trắng, nhận sự kiện chuột
            if (_scene is null) return;
            var painter = new Painter(dc, _view, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            _scene.Draw(painter);
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            Point p = e.GetPosition(this);
            double k = e.Delta > 0 ? 1.2 : 1 / 1.2;
            _view.ScaleAt(k, k, p.X, p.Y);   // T(p)·S(k)·T(−p): điểm dưới con trỏ đứng yên
            InvalidateVisual();
            ViewChanged?.Invoke();
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            Focus();
            if (e.ChangedButton is MouseButton.Right or MouseButton.Middle)
            {
                _panLast = e.GetPosition(this);
                CaptureMouse();
                Cursor = Cursors.SizeAll;
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point p = e.GetPosition(this);
            if (_panLast is Point last)
            {
                _view.Translate(p.X - last.X, p.Y - last.Y);
                _panLast = p;
                InvalidateVisual();
                ViewChanged?.Invoke();
            }
            Matrix inv = _view;
            if (inv.HasInverse)
            {
                inv.Invert();                          // màn hình → thế giới: ma trận nghịch đảo
                WorldMouseMove?.Invoke(inv.Transform(p));
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (_panLast is null) return;
            _panLast = null;
            ReleaseMouseCapture();
            Cursor = null;
            e.Handled = true;
        }

        /// <summary>Chụp vùng vẽ thành ảnh (để nộp bài).</summary>
        public BitmapSource Snapshot(double dpi = 192)
        {
            int w = (int)Math.Ceiling(ActualWidth * dpi / 96), h = (int)Math.Ceiling(ActualHeight * dpi / 96);
            var bmp = new RenderTargetBitmap(Math.Max(1, w), Math.Max(1, h), dpi, dpi, PixelFormats.Pbgra32);
            // Vẽ qua VisualBrush để ảnh không bị lệch theo vị trí của phần tử trong cửa sổ
            var dv = new DrawingVisual();
            using (DrawingContext c = dv.RenderOpen())
                c.DrawRectangle(new VisualBrush(this), null, new Rect(0, 0, ActualWidth, ActualHeight));
            bmp.Render(dv);
            return bmp;
        }
    }
}
