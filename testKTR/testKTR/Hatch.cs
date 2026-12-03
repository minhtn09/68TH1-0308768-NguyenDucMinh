// ============================================================================
//  Học phần  : Đồ họa máy tính (Computer Graphics)
//  Bài       : Lab 05 (Buổi 5) – Thực hành 1 – Vẽ chi tiết bản vẽ xây dựng 2D
//  Tệp       : Hatch.cs
//  Giảng viên: ThS. Nguyễn Văn Hải – hainv1@huce.edu.vn
//  Đơn vị    : NCM Tin học Xây dựng – Trường Đại học Xây dựng Hà Nội (HUCE)
// ============================================================================

using System.Windows;
using System.Windows.Media;

namespace testKTR
{
    /// <summary>
    /// Ký hiệu vật liệu (hatch) bằng DrawingBrush lặp ô (TileMode.Tile).
    /// ViewportUnits = Absolute: kích thước ô mẫu tính bằng DIP màn hình → mật độ nét gạch
    /// KHÔNG đổi khi zoom (giống hatch "theo khổ giấy" trong phần mềm CAD).
    /// </summary>
    public static class Hatch
    {
        /// <summary>Bê tông: nét gạch chéo 45° thưa kèm chấm (mô phỏng cốt liệu).</summary>
        public static Brush Concrete { get; } = CreateConcrete();

        /// <summary>Thép: nét gạch chéo 45° dày (kiểu ANSI31).</summary>
        public static Brush Steel { get; } = CreateSteel();

        private static Brush CreateConcrete()
        {
            const double t = 14;   // cạnh ô mẫu (DIP)
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x80)), 0.8);
            var dot = new SolidColorBrush(Color.FromRgb(0x90, 0x90, 0x90));
            var group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF2)), null, new Rect(0, 0, t, t));
                dc.DrawLine(pen, new Point(0, t), new Point(t, 0));          // nét chéo
                dc.DrawEllipse(dot, null, new Point(3.5, 3.5), 0.9, 0.9);     // chấm cốt liệu
                dc.DrawEllipse(dot, null, new Point(10, 9.5), 0.7, 0.7);
            }
            return Freeze(new DrawingBrush(group)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, t, t),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, t, t),
                ViewboxUnits = BrushMappingMode.Absolute
            });
        }

        private static Brush CreateSteel()
        {
            const double t = 6;
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(0x45, 0x5A, 0x64)), 0.9);
            var group = new DrawingGroup();
            using (DrawingContext dc = group.Open())
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(0xE3, 0xE8, 0xEC)), null, new Rect(0, 0, t, t));
                dc.DrawLine(pen, new Point(0, t), new Point(t, 0));
            }
            return Freeze(new DrawingBrush(group)
            {
                TileMode = TileMode.Tile,
                Viewport = new Rect(0, 0, t, t),
                ViewportUnits = BrushMappingMode.Absolute,
                Viewbox = new Rect(0, 0, t, t),
                ViewboxUnits = BrushMappingMode.Absolute
            });
        }

        private static Brush Freeze(Brush b)
        {
            b.Freeze();   // Brush đóng băng: dùng chung an toàn, vẽ nhanh hơn
            return b;
        }
    }
}
