
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows.Forms;
namespace Revit_API
{
    [Transaction(TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            ICollection<ElementId> ids = uidoc.Selection.GetElementIds();
            Document doc = uidoc.Document;
            string modelPath = doc.PathName;
            string modelTitle = doc.Title;
            //MessageBox.Show("modelTitle = " + modelTitle);
            StreamWriter sw = new StreamWriter(modelPath.Replace(doc.Title + ".rvt", "Result.txt"));
            //MessageBox.Show("modelPath = " + modelPath.ToString());

            sw.WriteLine("BaseConstraint\tVolumne\tArea\tLength");
            foreach (ElementId elemId in ids)
            {
                Element elem = doc.GetElement(elemId);
                Wall wall = elem as Wall;
                if (wall != null)
                {
                    string condition = findCondition(wall, doc);
                    double volume = findVolume(wall);
                    double area = findArea(wall);
                    double length = findLength(wall);
                    sw.WriteLine(condition + "\t" + volume + "\t" + area + "\t" + length);
                }
            }
            sw.Close();
            MessageBox.Show("Đã lưu file dữ liệu của tường thành công");
            return Result.Succeeded;
        }
        private double findVolume(Element elem)
        {
            double volume = 0.0;
            volume = elem.LookupParameter("Volume").AsDouble();
            return volume;
        }
        private string findCondition(Element elem, Document doc)
        {
            string name = null;
            name = doc.GetElement(elem.LookupParameter("Base Constraint").AsElementId()).Name;
            return name;
        }
        private double findArea(Element elem)
        {
            double area = 0.0;
            area = elem.LookupParameter("Area").AsDouble();
            return area;
        }
        private double findLength(Element elem)
        {
            double length = 0.0;
            length = elem.LookupParameter("Length").AsDouble();
            return length;
        }
    }
}