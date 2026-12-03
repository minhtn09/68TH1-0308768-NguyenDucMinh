using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace testKTR
{
    /// <summary>Bút vẽ và cỡ chữ dùng chung cho các bản vẽ (đơn vị DIP màn hình).</summary>
    internal static class DraftStyle
    {
        public static readonly Pen Outline = Painter.MakePen(Colors.Black, 2.0);
        public static readonly Pen Thin = Painter.MakePen(Color.FromRgb(0x30, 0x30, 0x30), 0.8);
        public static readonly Pen Dim = Painter.MakePen(Color.FromRgb(0x1A, 0x3D, 0x7C), 0.8);
        public static readonly Pen Stirrup = Painter.MakePen(Color.FromRgb(0x10, 0x10, 0x10), 1.6);
        public static readonly Pen Axis = Painter.MakePen(Color.FromRgb(0xC6, 0x28, 0x28), 0.9,
                                                            new DashStyle(new double[] { 14, 4, 2, 4 }, 0));   // chấm gạch
        public static readonly Pen AxisBubble = Painter.MakePen(Color.FromRgb(0xC6, 0x28, 0x28), 1.2);
        public static readonly Brush Bar = Brushes.Black;
        public const double TextSize = 12, TitleSize = 15, BubbleRadius = 12;
    }


}
