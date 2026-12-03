using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using testKTR.Model;

namespace testKTR
{
    /// <summary>
    /// Bản vẽ mặt cắt dầm liền sàn. Thứ tự lớp vẽ:
    /// tô bê tông → cạnh thấy (nét đậm) → nét cắt lìa (nét mảnh) → cốt đai → thép dọc → kích thước → ghi chú.
    /// </summary>
    public sealed class SlabBeamScene : IDrawingScene
    {
        //khai báo các field (trường dữ liệu)
        private readonly SlabBeamSection _s;
        private readonly bool _symbols;
        /// <param name="symbols">true: ghi KÝ HIỆU tham số (b, h, hf…) thay cho con số – dùng làm sơ đồ tham số của đề bài.</param>
        /// 

        //Hàm khởi tạo - constructor (khởi tạo scene với các đối số người dùng truyền vào)
        public SlabBeamScene(SlabBeamSection s, bool symbols = false)
        {
            _s = s;
            _symbols = symbols;
        }
        /// <summary>Chữ ghi trên đường kích thước (dim): ký hiệu (chế độ sơ đồ tham số) hoặc null = tự ghi chiều dài.</summary>
        private string? Sym(string symbol) => _symbols ? symbol : null;
        /// <summary>Lề quanh hình (mm) để đặt kích thước và ghi chú.</summary>
        private double Margin => 0.5 * Math.Max(_s.B + 2 * _s.SlabExt, _s.H);

        public Rect WorldBounds
        {
            get
            {
                double m = Margin, e = _s.SlabExt;
                return new Rect(-e - 0.9 * m, -0.8 * m, _s.B + 2 * e + 2.2 * m, _s.H + 1.4 * m);
            }
        }

        //code để vẽ mặt cắt
        void IDrawingScene.Draw(Painter p)
        {
            SlabBeamSection s = _s; //thông tin mặt cắt cần vẽ
            double m = Margin, e = s.SlabExt, ys = s.H - s.Hf;
            //1, Vẽ đường bao bê tông của hình tiết diện T (không viền)
            p.Polygon(s.Outline(), Hatch.Concrete, null);

            // 2. Cạnh thấy – nét đậm
            foreach (P2[] edge in s.VisibleEdges())
            {
                p.Polyline(edge, DraftStyle.Outline);
            }
            // 3. Nét cắt lìa ở hai đầu sàn – nét mảnh, vươn ra ngoài 0,4·h_f, tia chớp 0,25·h_f
            foreach (var (a, b) in s.CutEdges())
                p.Polyline(BreakLine.Points(a, b, 0.4 * s.Hf, 0.25 * s.Hf), DraftStyle.Thin);
            // 4. Cốt đai (đường tâm, bo góc) và móc 135° ở góc trên-trái
            var (sx0, sy0, sx1, sy1) = s.StirrupCenterline();
            p.RoundedRect(sx0, sy0, sx1, sy1, 2 * s.StirrupDia, DraftStyle.Stirrup);
            double hook = 6 * s.StirrupDia, k = hook / Math.Sqrt(2);
            p.Line(new P2(sx0 + 2 * s.StirrupDia, sy1), new P2(sx0 + 2 * s.StirrupDia + k, sy1 - k), DraftStyle.Stirrup);
            p.Line(new P2(sx0, sy1 - 2 * s.StirrupDia), new P2(sx0 + k, sy1 - 2 * s.StirrupDia - k), DraftStyle.Stirrup);
            // 5. Thép dọc
            List<P2> top = s.BarCenters(top: true), bot = s.BarCenters(top: false);
            foreach (P2 c in top) p.Circle(c, s.TopDia / 2, DraftStyle.Bar, null);
            foreach (P2 c in bot) p.Circle(c, s.BottomDia / 2, DraftStyle.Bar, null);

            // 6. Kích thước: b (dưới); chuỗi (h − h_f), h_f và tổng h (bên trái, gióng từ mép sàn x = −e)
            p.Dimension(new DimensionSpec(new P2(s.B, 0), new P2(0, 0), 0.22 * m, Sym("b")), DraftStyle.Dim, DraftStyle.TextSize);
            p.Dimension(new DimensionSpec(new P2(-e, 0), new P2(-e, ys), 0.22 * m, Sym("h − hf")), DraftStyle.Dim, DraftStyle.TextSize);
            p.Dimension(new DimensionSpec(new P2(-e, ys), new P2(-e, s.H), 0.22 * m, Sym("hf")), DraftStyle.Dim, DraftStyle.TextSize);
            p.Dimension(new DimensionSpec(new P2(-e, 0), new P2(-e, s.H), 0.5 * m, Sym("h")), DraftStyle.Dim, DraftStyle.TextSize);
            if (_symbols)
            {
                // Sơ đồ tham số: thêm đoạn sàn e (phía trên) và khoảng cách a từ mép đáy tới tâm thép dưới
                p.Dimension(new DimensionSpec(new P2(-e, s.H), new P2(0, s.H), 0.3 * m, "e"), DraftStyle.Dim, DraftStyle.TextSize);
                p.Dimension(new DimensionSpec(new P2(s.B, s.H), new P2(s.B + e, s.H), 0.3 * m, "e"), DraftStyle.Dim, DraftStyle.TextSize);
                p.Dimension(new DimensionSpec(new P2(0, 0), new P2(0, s.EdgeToCenter(s.BottomDia)), 0.12 * m, "a"),
                            DraftStyle.Dim, DraftStyle.TextSize);
            }

            // 7. Ghi chú thép: [số hiệu] số lượng Ø đường kính. Đường dẫn tính bằng DIP nên phải đổi
            //    khoảng cách mm → DIP bằng p.Scale để chữ luôn nằm NGOÀI phần sàn bên phải.
            double sc = p.Scale, ts = DraftStyle.TextSize + 1;
            double Out(P2 from) => (s.B + e - from.X) * sc + 26;            // DIP từ điểm ghi chú tới ngoài mép sàn phải
            if (top.Count > 0)
                p.Leader(top[^1], 34, -((s.H - top[^1].Y) * sc + 30), 80, _symbols ? "[1] TopCount Ø TopDia" : $"[{s.MarkTop}] {s.TopCount}Ø{s.TopDia:0}", DraftStyle.Thin, ts);
            p.Leader(new P2(sx1, 0.62 * ys), Out(new P2(sx1, 0)), -12, 100,
                     _symbols ? "[4] Ø StirrupDia a StirrupSpacing" : $"[{s.MarkStirrup}] Ø{s.StirrupDia:0} a{s.StirrupSpacing:0}",
                     DraftStyle.Thin, ts);
            var extra = s.ExtraIndices();
            if (extra.Count > 0)
            {
                int i = Max(extra);
                p.Leader(bot[i], Out(bot[i]), -34, 100, _symbols ? "[3] ExtraCount Ø BottomDia" : $"[{s.MarkExtra}] {s.ExtraCount}Ø{s.BottomDia:0}",
                         DraftStyle.Thin, ts);
            }
            if (s.BottomCount > 0 && bot.Count > 0)
                p.Leader(bot[^1], Out(bot[^1]), 26, 100, _symbols ? "[2] BottomCount Ø BottomDia" : $"[{s.MarkBottom}] {s.BottomCount}Ø{s.BottomDia:0}",
                         DraftStyle.Thin, ts);

            // 8. Tên bản vẽ
            p.Text(new P2(s.B / 2, -0.42 * m),
                   _symbols ? "SƠ ĐỒ THAM SỐ – MẶT CẮT DẦM LIỀN SÀN" : $"MẶT CẮT DẦM {s.B:0}×{s.H:0} LIỀN SÀN DÀY {s.Hf:0}",
                   DraftStyle.TitleSize, 0, -1, bold: true);
        }
        private static int Max(HashSet<int> set)
        {
            int best = int.MinValue;
            foreach (int v in set) if (v > best) best = v;
            return best;
        }
    }
}
