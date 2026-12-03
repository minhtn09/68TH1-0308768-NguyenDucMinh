// ============================================================================
//  Học phần  : Đồ họa máy tính (Computer Graphics)
//  Bài       : Lab 05 (Buổi 5) – Thực hành 1 – Vẽ chi tiết bản vẽ xây dựng 2D
//  Tệp       : Painter.cs
//  Giảng viên: ThS. Nguyễn Văn Hải – hainv1@huce.edu.vn
//  Đơn vị    : NCM Tin học Xây dựng – Trường Đại học Xây dựng Hà Nội (HUCE)
// ============================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace testKTR
{
    /// <summary>
    /// Bộ vẽ bản vẽ kỹ thuật trên DrawingContext với ma trận nhìn View (thế giới mm → màn hình DIP).
    ///
    /// Nguyên tắc (Buổi 3–4):
    ///   • HÌNH HỌC khai báo bằng tọa độ thực (mm) rồi gắn Geometry.Transform = MatrixTransform(View)
    ///     → WPF biến đổi hình học TRƯỚC khi vẽ nét → độ dày nét (Pen) KHÔNG đổi khi zoom.
    ///   • CHỮ (FormattedText), dấu chặn kích thước, ký hiệu trục: chỉ biến đổi ĐIỂM NEO sang màn hình,
    ///     kích thước vẽ tính bằng DIP → cỡ chữ KHÔNG đổi khi zoom.
    /// </summary>
    public sealed class Painter
    {
        private readonly DrawingContext _dc;
        private readonly Matrix _view;
        private readonly MatrixTransform _viewTransform;
        private readonly double _pixelsPerDip;
        private static readonly Typeface Font = new(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        private static readonly Typeface FontBold = new(new FontFamily("Arial"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        public Painter(DrawingContext dc, Matrix view, double pixelsPerDip)
        {
            _dc = dc;
            _view = view;
            _viewTransform = new MatrixTransform(view);
            _viewTransform.Freeze();
            _pixelsPerDip = pixelsPerDip;
        }

        /// <summary>Hệ số tỷ lệ hiện tại (DIP trên 1 mm).</summary>
        public double Scale => Math.Sqrt(Math.Abs(_view.M11 * _view.M22 - _view.M12 * _view.M21));

        /// <summary>Thế giới → màn hình.</summary>
        public Point ToScreen(P2 p) => _view.Transform(new Point(p.X, p.Y));

        /// <summary>Bút vẽ có độ dày tính bằng DIP màn hình.</summary>
        public static Pen MakePen(Color c, double thickness, DashStyle? dash = null)
        {
            var pen = new Pen(new SolidColorBrush(c), thickness)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Flat,
                EndLineCap = PenLineCap.Flat,
                DashStyle = dash ?? DashStyles.Solid
            };
            pen.Freeze();
            return pen;
        }

        // =====================================================================
        // Hình học theo tọa độ thực – Geometry.Transform
        // =====================================================================

        /// <summary>Đa giác kín (fill có thể là hatch).</summary>
        public void Polygon(IReadOnlyList<P2> pts, Brush? fill, Pen? pen) => Path(pts, true, fill, pen);

        /// <summary>Đường gấp khúc hở.</summary>
        public void Polyline(IReadOnlyList<P2> pts, Pen pen) => Path(pts, false, null, pen);

        public void Line(P2 a, P2 b, Pen pen) => Path(new[] { a, b }, false, null, pen);

        private void Path(IReadOnlyList<P2> pts, bool closed, Brush? fill, Pen? pen)
        {
            if (pts.Count < 2) return;
            var g = new StreamGeometry();
            using (StreamGeometryContext ctx = g.Open())
            {
                ctx.BeginFigure(new Point(pts[0].X, pts[0].Y), fill is not null, closed);
                for (int i = 1; i < pts.Count; i++)
                    ctx.LineTo(new Point(pts[i].X, pts[i].Y), true, true);
            }
            g.Transform = _viewTransform;   // biến đổi hình học, KHÔNG biến đổi nét
            _dc.DrawGeometry(fill, pen, g);
        }

        /// <summary>Đường tròn tâm c, bán kính r (mm).</summary>
        public void Circle(P2 c, double r, Brush? fill, Pen? pen)
        {
            var g = new EllipseGeometry(new Point(c.X, c.Y), r, r) { Transform = _viewTransform };
            _dc.DrawGeometry(fill, pen, g);
        }

        /// <summary>Hình chữ nhật bo góc (mm), ví dụ đường tâm cốt đai.</summary>
        public void RoundedRect(double x0, double y0, double x1, double y1, double radius, Pen pen)
        {
            var g = new RectangleGeometry(new Rect(new Point(x0, y0), new Point(x1, y1)), radius, radius)
            {
                Transform = _viewTransform
            };
            _dc.DrawGeometry(null, pen, g);
        }

        // =====================================================================
        // Ký hiệu cỡ cố định trên màn hình
        // =====================================================================

        /// <summary>
        /// Chữ tại điểm neo thế giới. hAlign: −1 trái, 0 giữa, 1 phải; vAlign: −1 trên, 0 giữa, 1 dưới
        /// (tính theo điểm neo). dx, dy: dịch thêm (DIP). angle: góc xoay (độ, chiều màn hình).
        /// </summary>
        public void Text(P2 anchor, string text, double size, int hAlign = 0, int vAlign = 0,
                         double dx = 0, double dy = 0, double angle = 0, Brush? brush = null, bool bold = false)
            => TextAt(ToScreen(anchor), text, size, hAlign, vAlign, dx, dy, angle, brush, bold);

        public void TextAt(Point s, string text, double size, int hAlign = 0, int vAlign = 0,
                           double dx = 0, double dy = 0, double angle = 0, Brush? brush = null, bool bold = false)
        {
            var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                                       bold ? FontBold : Font, size, brush ?? Brushes.Black, _pixelsPerDip);
            double ox = hAlign switch { 0 => -ft.Width / 2, > 0 => -ft.Width, _ => 0 };
            double oy = vAlign switch { 0 => -ft.Height / 2, > 0 => -ft.Height, _ => 0 };
            bool rotate = Math.Abs(angle) > 1e-6;
            if (rotate) _dc.PushTransform(new RotateTransform(angle, s.X, s.Y));
            _dc.DrawText(ft, new Point(s.X + dx + ox, s.Y + dy + oy));
            if (rotate) _dc.Pop();
        }

        /// <summary>Ký hiệu trục: vòng tròn bán kính rPx (DIP) và tên trục, tâm tại điểm màn hình s.</summary>
        public void AxisBubble(Point s, string name, double rPx, Pen pen, double textSize)
        {
            _dc.DrawEllipse(Brushes.White, pen, s, rPx, rPx);
            TextAt(s, name, textSize, 0, 0, bold: true);
        }

        /// <summary>
        /// Đường kích thước kiểu kiến trúc: đường gióng, đường kích thước, dấu chặn xiên 45°, con số.
        /// Vị trí (A′, B′) tính theo mm; khe hở, độ vươn, dấu chặn, chữ tính theo DIP.
        /// </summary>
        public void Dimension(DimensionSpec d, Pen pen, double textSize)
        {
            Point sa = ToScreen(d.A), sb = ToScreen(d.B), ta = ToScreen(d.DimA), tb = ToScreen(d.DimB);
            Vector u = tb - ta;
            if (u.Length < 1e-6) return;
            u.Normalize();
            Vector n = ta - sa;                       // hướng từ vật thể ra đường kích thước (màn hình)
            if (n.Length < 1e-6) n = new Vector(-u.Y, u.X); else n.Normalize();

            const double gap = 3, overshoot = 4, tick = 4.5, ext = 3;
            _dc.DrawLine(pen, sa + n * gap, ta + n * overshoot);          // đường gióng A
            _dc.DrawLine(pen, sb + n * gap, tb + n * overshoot);          // đường gióng B
            _dc.DrawLine(pen, ta - u * ext, tb + u * ext);                // đường kích thước

            Vector slash = u + n; slash.Normalize();                      // dấu chặn xiên 45°
            var thick = new Pen(pen.Brush, pen.Thickness * 1.8);
            _dc.DrawLine(thick, ta - slash * tick, ta + slash * tick);
            _dc.DrawLine(thick, tb - slash * tick, tb + slash * tick);

            // Con số: giữa đường kích thước, đặt về phía ngoài, xoay theo phương đường kích thước
            double ang = Math.Atan2(u.Y, u.X) * 180 / Math.PI;
            // Chuẩn hóa để chữ luôn đọc được: ngang đọc từ trái, đứng đọc từ dưới lên (góc −90°)
            if (ang > 90.01) ang -= 180;
            if (ang <= -90.01) ang += 180;
            if (Math.Abs(ang - 90) < 0.01) ang = -90;
            Point mid = ta + (tb - ta) / 2 + n * (textSize * 0.75);
            TextAt(mid, d.Label, textSize, 0, 0, angle: ang);
        }

        /// <summary>Đường dẫn ghi chú: từ điểm thế giới p đi xiên rồi nằm ngang, chữ ở cuối.</summary>
        public void Leader(P2 p, double dxPx, double dyPx, double shelfPx, string text, Pen pen, double textSize)
        {
            Point s = ToScreen(p);
            Point k = new(s.X + dxPx, s.Y + dyPx);
            Point e = new(k.X + Math.Sign(dxPx == 0 ? 1 : dxPx) * shelfPx, k.Y);
            _dc.DrawLine(pen, s, k);
            _dc.DrawLine(pen, k, e);
            _dc.DrawEllipse(pen.Brush, null, s, 2, 2);
            bool right = dxPx >= 0;
            TextAt(right ? k : e, text, textSize, -1, 1, 2, -1);
        }
    }
}
