using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace testKTR.Model
{
    /// <summary>
    /// Mặt cắt ngang dầm BTCT chữ nhật b × h đổ liền sàn dày h_f (mô hình thuần, KHÔNG phụ thuộc WPF).
    /// Gốc tọa độ tại góc dưới-trái của sườn dầm, đơn vị mm, trục y hướng lên. h tính cả chiều dày sàn.
    /// Sàn được thể hiện một đoạn dài e về mỗi phía rồi cắt lìa.
    ///
    ///   a = c + Ø_đai + Ø/2                         (mép bê tông → TÂM thanh thép dọc)
    ///   xᵢ = a + i·(b − 2a)/(n − 1),  i = 0…n−1       (n thanh chia đều theo bề rộng sườn)
    ///   s₀ = (b − 2a)/(n − 1) − Ø                     (khoảng hở thông thủy giữa hai thanh)
    /// </summary>
    public sealed class SlabBeamSection
    {
        public double B { get; init; } = 400;  //bề rộng dầm
        public double H { get; init; } = 450;            // chiều cao dầm h (kể cả sàn)
        public double Hf { get; init; } = 90;           // chiều dày sàn h_f
        public double SlabExt { get; init; } = 250;      // đoạn sàn thể hiện mỗi bên e
        public double Cover { get; init; } = 25;         // lớp bê tông bảo vệ c (tới mép cốt đai)
        public double StirrupDia { get; init; } = 6;
        public double StirrupSpacing { get; init; } = 200;
        public int TopCount { get; init; } = 4;          // thép trên (cấu tạo / chịu mô men âm)
        public double TopDia { get; init; } = 16;
        public int BottomCount { get; init; } = 4;       // thép dưới chạy suốt (hai thanh góc)
        public double BottomDia { get; init; } = 18;
        public int ExtraCount { get; init; } = 1;        // thép dưới gia cường (đặt giữa các thanh chạy suốt)

        /// <summary> Số hiệu thanh thép ghi trong ngoặc vuông trên bản vẽ</summary>
        public int MarkTop { get; init; } = 1;
        public int MarkBottom { get; init; } = 2;
        public int MarkExtra { get; init; } = 3;
        public int MarkStirrup { get; init; } = 4;

        public double MinClearBottom { get; init; } = 25;   // tham khảo yêu cầu cấu tạo TCVN 5574:2018
        public double MinClearTop { get; init; } = 30;
        /// <summary> khai báo đường bao bê tông (8 đỉnh, ngược chiều kim đồng hồ)</summary>
        /// 
        public P2[] Outline()  //Đường viền outline là 1 danh sách-mảng các điểm Point 2D
        {
            double e = SlabExt;
            return new P2[]
            {
                new(0,0), new P2(B,0),new P2(B,H-Hf),new P2(B+e,H-Hf),
                new P2(B+e,H),new P2(-e,H),new P2(-e,H-Hf),new P2(0,H-Hf)
            };

        }
        /// <summary>
        /// Các cạnh THẤY (nét đậm): đáy sàn – sườn dầm – đáy sàn, và mặt trên sàn.
        /// Hai cạnh đứng ở x = −e và x = b + e KHÔNG phải cạnh thật nên không vẽ nét đậm.
        /// </summary>
        public List<P2[]> VisibleEdges()
        {
            double e = SlabExt, ys = H - Hf;
            return new List<P2[]>
            {
                //nét thấy 1 
                new P2[] { new(-e, ys), new(0, ys), new(0, 0), new(B, 0), new(B, ys), new(B + e, ys) },
                //nét thấy 2
                new P2[] { new(-e, H), new(B + e, H) }
            };
        }
        /// <summary>Hai đoạn bị cắt lìa (từ đáy sàn lên mặt sàn): bên trái và bên phải.</summary>
        public (P2 A, P2 B)[] CutEdges()
        {
            double e = SlabExt, ys = H - Hf;
            return new[] { (new P2(-e, ys), new P2(-e, H)), (new P2(B + e, ys), new P2(B + e, H)) };
        }
        /// <summary>Đường TÂM cốt đai (đai bao hết chiều cao h, kể cả phần trong sàn).</summary>
        public (double X0, double Y0, double X1, double Y1) StirrupCenterline()
        {
            double o = Cover + StirrupDia / 2;
            return (o, o, B - o, H - o);
        }
        /// <summary>a = c + Ø_đai + Ø/2.</summary>
        public double EdgeToCenter(double barDia) => Cover + StirrupDia + barDia / 2;

        /// <summary>Tổng số thanh hàng dưới = thanh chạy suốt + thanh gia cường.</summary>
        public int BottomTotal => BottomCount + ExtraCount;

        /// <summary>Tâm các thanh của một hàng (top = true: hàng trên), xếp từ trái sang phải.</summary>
        public List<P2> BarCenters(bool top)
        {
            int n = top ? TopCount : BottomTotal;
            double d = top ? TopDia : BottomDia;
            double a = EdgeToCenter(d);
            double y = top ? H - a : a;
            var list = new List<P2>();
            if (n <= 0) return list;
            if (n == 1) { list.Add(new P2(B / 2, y)); return list; }
            double step = (B - 2 * a) / (n - 1);
            for (int i = 0; i < n; i++) list.Add(new P2(a + i * step, y));
            return list;
        }

        /// <summary>
        /// Chỉ số (trong hàng dưới) của các thanh GIA CƯỜNG: lấy ExtraCount thanh gần trục dầm nhất,
        /// hai thanh góc luôn là thanh chạy suốt.
        /// </summary>
        public HashSet<int> ExtraIndices()
        {
            int n = BottomTotal;
            double mid = (n - 1) / 2.0;
            return Enumerable.Range(0, n)
                             .Where(i => i != 0 && i != n - 1)
                             .OrderBy(i => Math.Abs(i - mid)).ThenBy(i => i)
                             .Take(Math.Max(0, ExtraCount))
                             .ToHashSet();
        }

        /// <summary>Khoảng hở s₀ giữa hai thanh liền kề (∞ nếu hàng chỉ có 1 thanh).</summary>
        public double ClearSpacing(bool top)
        {
            int n = top ? TopCount : BottomTotal;
            double d = top ? TopDia : BottomDia;
            if (n < 2) return double.PositiveInfinity;
            return (B - 2 * EdgeToCenter(d)) / (n - 1) - d;
        }

        /// <summary>Diện tích bê tông phần thể hiện trên bản vẽ (mm²): sườn + cánh.</summary>
        public double ConcreteArea => B * (H - Hf) + (B + 2 * SlabExt) * Hf;

        /// <summary>Kiểm tra dữ liệu và cấu tạo; trả về danh sách thông báo (rỗng = đạt).</summary>
        public List<string> Validate()
        {
            var msg = new List<string>();
            if (B <= 0 || H <= 0) msg.Add("Kích thước b, h phải dương.");
            if (Hf <= 0 || Hf >= H) msg.Add("Chiều dày sàn phải thỏa 0 < h_f < h.");
            if (SlabExt <= 0) msg.Add("Đoạn sàn thể hiện e phải dương.");
            if (Cover < 0 || StirrupDia <= 0) msg.Add("Lớp bảo vệ và Ø đai không hợp lệ.");
            if (TopCount < 0 || BottomCount < 0 || ExtraCount < 0) msg.Add("Số thanh thép không được âm.");
            if (ExtraCount > 0 && BottomCount < 2) msg.Add("Có thép gia cường thì phải có ít nhất 2 thanh chạy suốt ở hai góc.");
            Check(top: false, MinClearBottom, "dưới");
            Check(top: true, MinClearTop, "trên");
            return msg;

            void Check(bool top, double minClear, string name)
            {
                int n = top ? TopCount : BottomTotal;
                double d = top ? TopDia : BottomDia;
                if (n < 1) return;
                if (B - 2 * EdgeToCenter(d) < 0)
                {
                    msg.Add($"Hàng {name}: thanh Ø{d:0} không đặt vừa bề rộng b = {B:0}.");
                    return;
                }
                double need = Math.Max(d, minClear);
                double s0 = ClearSpacing(top);
                if (s0 < need)
                    msg.Add($"Hàng {name}: khoảng hở s₀ = {s0:0.#} mm < {need:0} mm → giảm số thanh hoặc tăng b.");
            }
        }
    }
}
