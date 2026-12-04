using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Revit_API
{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Class1 : IExternalCommand
    {

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;
            Transaction tx = new Transaction(doc);
            tx.Start("Create Sloped Slab");

            XYZ point1 = uidoc.Selection.PickPoint();
            XYZ point2 = uidoc.Selection.PickPoint();
            XYZ point3 = uidoc.Selection.PickPoint();
            XYZ point4 = uidoc.Selection.PickPoint();

            Line line1 = Line.CreateBound(point1, point2);
            Line line2 = Line.CreateBound(point2, point3);
            Line line3 = Line.CreateBound(point3, point4);
            Line line4 = Line.CreateBound(point4, point1);

            CurveLoop curveArray = new CurveLoop();
            curveArray.Append(line1);
            curveArray.Append(line2);
            curveArray.Append(line3);
            curveArray.Append(line4);
            List<CurveLoop> profiles = new List<CurveLoop>
                                    {
                                        curveArray
                                    };
            Level level = new FilteredElementCollector(doc).OfClass(typeof(Level)).Where<Element>(e => e.Name.Equals("Level 2")).FirstOrDefault<Element>() as Level;
            //Floor floor = doc.Create.NewSlab(curveArray, level, curveArray.get_Item(1) as Line, 0, true);
            FloorType floorType = new FilteredElementCollector(doc)
                                .OfClass(typeof(FloorType))
                                .Cast<FloorType>()
                                .FirstOrDefault(e => !e.IsFoundationSlab);
            Floor floor = Floor.Create(
                            doc,
                            profiles,
                            floorType.Id,
                            level.Id,
                            true,
                            line2,
                            0.0
                        );
            tx.Commit();
            return Result.Succeeded;
        }
    }
}