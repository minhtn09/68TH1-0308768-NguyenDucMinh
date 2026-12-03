using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using testKTR.Model;

namespace testKTR
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void btnDraw_Click(object sender, RoutedEventArgs e)
        {
            View.Scene = BuildScene();
        }

        private IDrawingScene BuildScene()
        {
            //lấy dữ liệu từ giao diện (textbox,..)
            var s = new SlabBeamSection
            {
                B = Read(TxtB, "b"),
                H = Read(TxtH, "h"),
                Hf = Read(TxtHf, "h_f"),
                SlabExt = Read(TxtExt, "e"),
                Cover = Read(TxtCover, "c"),
                StirrupDia = Read(TxtStirrup, "Ø đai"),
                StirrupSpacing = Read(TxtStirrupS, "bước đai"),
                TopCount = (int)Read(TxtTopN, "số thanh trên"),
                TopDia = Read(TxtTopD, "Ø trên"),
                BottomCount = (int)Read(TxtBotN, "số thanh dưới chạy suốt"),
                ExtraCount = (int)Read(TxtExtraN, "số thanh dưới gia cường"),
                BottomDia = Read(TxtBotD, "Ø dưới")
            };
            if (s.Hf <= 0 || s.Hf >= s.H || s.B <= 0 || s.SlabExt <= 0 || s.StirrupDia <= 0)
                throw new FormatException(string.Join("\n", s.Validate()));

            var sb = new StringBuilder();
            sb.AppendLine($"a dưới = c + Øđ + Ø/2 = {s.EdgeToCenter(s.BottomDia):0.#} mm");
            sb.AppendLine($"a trên = {s.EdgeToCenter(s.TopDia):0.#} mm");
            sb.AppendLine($"s₀ dưới = {Fmt(s.ClearSpacing(false))} mm");
            sb.AppendLine($"s₀ trên = {Fmt(s.ClearSpacing(true))} mm");
            sb.AppendLine("Tâm thép dưới (x, mm):");
            sb.AppendLine("  " + string.Join("; ", s.BarCenters(false).Select(c => c.X.ToString("0.#", CultureInfo.InvariantCulture))));
            sb.AppendLine($"Diện tích bê tông phần vẽ = {s.ConcreteArea / 100:0.#} cm²");
            var msg = s.Validate();
            sb.AppendLine();
            sb.AppendLine(msg.Count == 0 ? "ĐẠT yêu cầu cấu tạo." : string.Join("\n", msg));
            TxtLog.Text = sb.ToString();
            return new SlabBeamScene(s, ChkSymbols.IsChecked == true);
        }

        private static string Fmt(double v) => double.IsInfinity(v) ? "– (1 thanh)" : v.ToString("0.#", CultureInfo.InvariantCulture);
        private static double Read(TextBox box, string name)
        {
            if (double.TryParse(box.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= 0)
                return v;
            throw new FormatException($"Giá trị \"{name}\" không hợp lệ: \"{box.Text}\".");
        }
    }
}