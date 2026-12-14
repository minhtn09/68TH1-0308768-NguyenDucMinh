using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Revit_API
{
        [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class Class1 : IExternalCommand

    {
        public Result Execute(
            ExternalCommandData commandData,
            ref string message,
            ElementSet elements)
        {
            UIDocument uidoc =
                commandData.Application.ActiveUIDocument;

            Document doc = uidoc.Document;

            ICollection<ElementId> ids =
                uidoc.Selection.GetElementIds();

            // DANH SACH 7 TRUONG DU LIEU TEXT
            string[] parameterNames =
            {
                "ElementID",
                "Position_X1",
                "Position_Y1",
                "Position_Z1",
                "Position_X2",
                "Position_Y2",
                "Position_Z2"
            };

            try
            {
                // PHAN 1: MO SHARED PARAMETER FILE
                string filePath = @"C:\ShareParameter.txt";

                if (!System.IO.File.Exists(filePath))
                {
                    message = "Khong tim thay Shared Parameter file: "
                        + filePath;
                    return Result.Failed;
                }

                doc.Application.SharedParametersFilename = filePath;

                DefinitionFile defFile =
                    doc.Application.OpenSharedParameterFile();

                if (defFile == null)
                {
                    message = "Shared Parameter file khong hop le.";
                    return Result.Failed;
                }

                // PHAN 2: TAO 7 PARAMETER CHO WALL
                using (Transaction trans = new Transaction(doc))
                {
                    trans.Start("Create Wall Parameters");

                    DefinitionGroup group =
                        defFile.Groups.get_Item("MyParameters");

                    if (group == null)
                    {
                        group =
                            defFile.Groups.Create("MyParameters");
                    }

                    CategorySet categories =
                        doc.Application.Create.NewCategorySet();

                    Category wallCategory =
                        Category.GetCategory(
                            doc,
                            BuiltInCategory.OST_Walls);

                    categories.Insert(wallCategory);

                    InstanceBinding binding =
                        doc.Application.Create.NewInstanceBinding(
                            categories);

                    BindingMap bindingMap =
                        doc.ParameterBindings;

                    foreach (string parameterName in parameterNames)
                    {
                        Definition definition =
                            group.Definitions.get_Item(parameterName);

                        if (definition == null)
                        {
                            ExternalDefinitionCreationOptions option =
                                new ExternalDefinitionCreationOptions(
                                    parameterName,
                                    SpecTypeId.String.Text);

                            definition =
                                group.Definitions.Create(option);
                        }

                        // Neu da duoc gan thi Insert tra ve false
                        bindingMap.Insert(
                            definition,
                            binding,
                            GroupTypeId.Text);
                    }

                    trans.Commit();
                }

                // PHAN 3: GHI ID VA TOA DO VAO PARAMETER
                int wallCount = 0;

                using (Transaction trans = new Transaction(doc))
                {
                    trans.Start("Set Wall Position Parameters");

                    foreach (ElementId id in ids)
                    {
                        Wall wall = doc.GetElement(id) as Wall;

                        if (wall == null)
                            continue;

                        XYZ point1 = null;
                        XYZ point2 = null;

                        LocationPoint locationPoint =
                            wall.Location as LocationPoint;

                        LocationCurve locationCurve =
                            wall.Location as LocationCurve;

                        if (locationPoint != null)
                        {
                            point1 = locationPoint.Point;
                        }
                        else if (locationCurve != null)
                        {
                            Curve curve = locationCurve.Curve;

                            if (curve != null && curve.IsBound)
                            {
                                point1 = curve.GetEndPoint(0);
                                point2 = curve.GetEndPoint(1);
                            }
                        }

                        // GHI ELEMENT ID
                        SetTextParameter(
                            wall,
                            "ElementID",
                            wall.Id.Value.ToString());

                        // GHI TOA DO DIEM DAU
                        SetPointParameters(wall, point1, "1");

                        // GHI TOA DO DIEM CUOI
                        SetPointParameters(wall, point2, "2");

                        wallCount++;
                    }

                    trans.Commit();
                }

                Autodesk.Revit.UI.TaskDialog.Show(
                    "Revit",
                    "Da tao 7 truong du lieu Text!" +
                    "\nSo tuong da cap nhat: " + wallCount);
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }

        // HAM GHI GIA TRI TEXT
        private void SetTextParameter(
            Element elem,
            string parameterName,
            string value)
        {
            Parameter para =
                elem.LookupParameter(parameterName);

            if (para != null &&
                !para.IsReadOnly &&
                para.StorageType == StorageType.String)
            {
                para.Set(value);
            }
        }

        // HAM GHI TOA DO X, Y, Z
        private void SetPointParameters(
            Element elem,
            XYZ point,
            string index)
        {
            SetTextParameter(
                elem,
                "Position_X" + index,
                point == null ? "" :
                point.X.ToString("R", CultureInfo.InvariantCulture));

            SetTextParameter(
                elem,
                "Position_Y" + index,
                point == null ? "" :
                point.Y.ToString("R", CultureInfo.InvariantCulture));

            SetTextParameter(
                elem,
                "Position_Z" + index,
                point == null ? "" :
                point.Z.ToString("R", CultureInfo.InvariantCulture));
        }
    }
}