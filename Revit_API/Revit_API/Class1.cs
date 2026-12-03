using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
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
            string outputPath = modelPath.Replace(modelTitle + ".rvt", "Column_b_h_v_Length.txt");

            using (StreamWriter sw = new StreamWriter(outputPath))
            {
                sw.WriteLine("b\th\tv (Volume)\tLength");

                foreach (ElementId elemId in ids)
                {
                    Element elem = doc.GetElement(elemId);
                    FamilyInstance column = elem as FamilyInstance;

                    if (column != null && IsStructuralColumn(column))
                    {
                        double b = findB(column, doc);
                        double h = findH(column, doc);
                        double v = findV(column);
                        double length = findLength(column);

                        sw.WriteLine(b + "\t" + h + "\t" + v + "\t" + length);
                    }
                }
            }

            MessageBox.Show("Đã lưu thông tin b, h, v, Length của cột thành công!");
            return Result.Succeeded;
        }

        private bool IsStructuralColumn(FamilyInstance column)
        {
            return column.Category != null
                && column.Category.Id.IntegerValue == (int)BuiltInCategory.OST_StructuralColumns;
        }

        private double findB(FamilyInstance column, Document doc)
        {
            return GetParamFromInstanceOrType(column, doc, "b", "Width");
        }

        private double findH(FamilyInstance column, Document doc)
        {
            return GetParamFromInstanceOrType(column, doc, "h", "Depth");
        }

        private double findV(Element elem)
        {
            Parameter param = elem.LookupParameter("Volume");
            return (param != null && param.StorageType == StorageType.Double) ? param.AsDouble() : 0.0;
        }

        private double findLength(Element elem)
        {
            Parameter param = elem.LookupParameter("Length");
            return (param != null && param.StorageType == StorageType.Double) ? param.AsDouble() : 0.0;
        }

        private double GetParamFromInstanceOrType(FamilyInstance column, Document doc, params string[] paramNames)
        {
            foreach (string name in paramNames)
            {
                Parameter p = column.LookupParameter(name);
                if (p != null && p.StorageType == StorageType.Double)
                {
                    return p.AsDouble();
                }
            }

            FamilySymbol symbol = column.Symbol;
            if (symbol != null)
            {
                foreach (string name in paramNames)
                {
                    Parameter pType = symbol.LookupParameter(name);
                    if (pType != null && pType.StorageType == StorageType.Double)
                    {
                        return pType.AsDouble();
                    }
                }
            }

            return 0.0;
        }
    }
}