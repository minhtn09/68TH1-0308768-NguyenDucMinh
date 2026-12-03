// ============================================================================
//  Học phần  : Đồ họa máy tính (Computer Graphics)
//  Bài       : Lab 05 (Buổi 5) – Thực hành 1 – Vẽ chi tiết bản vẽ xây dựng 2D
//  Tệp       : DimensionSpec.cs
//  Giảng viên: ThS. Nguyễn Văn Hải – hainv1@huce.edu.vn
//  Đơn vị    : NCM Tin học Xây dựng – Trường Đại học Xây dựng Hà Nội (HUCE)
// ============================================================================

using System;
using System.Globalization;

namespace testKTR
{
    /// <summary>
    /// Đường kích thước giữa hai điểm A, B (mô hình thuần, KHÔNG phụ thuộc WPF).
    ///   u = (B − A)/|B − A|                 vector chỉ phương
    ///   n = (−u_y; u_x)                     pháp tuyến TRÁI của u (quay u 90° ngược chiều kim đồng hồ)
    ///   A′ = A + d·n,  B′ = B + d·n         hai đầu đường kích thước (d: khoảng cách đặt, mm, có dấu)
    /// Con số ghi là chiều dài |B − A| làm tròn mm (hoặc Text nếu được gán).
    /// </summary>
    public sealed record DimensionSpec(P2 A, P2 B, double Offset, string? Text = null)
    {
        public double Length => (B - A).Length;

        public P2 Direction
        {
            get
            {
                double len = Length;
                return len == 0 ? new P2(1, 0) : (1 / len) * (B - A);
            }
        }

        public P2 Normal => new(-Direction.Y, Direction.X);

        public P2 DimA => A + Offset * Normal;
        public P2 DimB => B + Offset * Normal;

        public string Label => Text ?? Math.Round(Length).ToString("0", CultureInfo.InvariantCulture);
    }
}
