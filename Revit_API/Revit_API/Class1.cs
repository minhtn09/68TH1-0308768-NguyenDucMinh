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

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            message = "Please check the highlighted elements";
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            ICollection<ElementId> ids = uidoc.Selection.GetElementIds();
            Document doc = uidoc.Document;
            Level level2 = new FilteredElementCollector(doc)
             .OfClass(typeof(Level))
             .Cast<Level>()
             .FirstOrDefault(l =>
             {
                 string name = l.Name.Trim().ToLower();
                 return name == "level 2"
                     || name == "tầng 2"
                     || name == "tang 2"
                     || name.Contains("level 2")
                     || name.Contains("tầng 2")
                     || name.Contains("tang 2");
             });

            if (level2 == null)
            {
                message = "Không tìm thấy cao độ Tầng 2 (Level 2 / Tầng 2) trong dự án.";
                return Result.Failed;
            }

            // 2. Lọc Cột kết cấu (OST_StructuralColumns) và Dầm kết cấu (OST_StructuralFraming)
            List<BuiltInCategory> categories = new List<BuiltInCategory>
        {
            BuiltInCategory.OST_StructuralColumns,
            BuiltInCategory.OST_StructuralFraming
        };

            ElementMulticategoryFilter categoryFilter = new ElementMulticategoryFilter(categories);
            ElementLevelFilter levelFilter = new ElementLevelFilter(level2.Id);

            IList<Element> targetElements = new FilteredElementCollector(doc)
                .WherePasses(categoryFilter)
                .WherePasses(levelFilter)
                .WhereElementIsNotElementType()
                .ToList();

            // Dự phòng: một số dầm/cột trong Revit có tham số Base Level / Reference Level
            // nhưng ElementLevelFilter có thể không bắt đủ nếu chỉ gắn Level ở tham số khác.
            // Nếu danh sách rỗng, thử lọc thêm theo tham số Level / Base Level / Reference Level.
            if (targetElements.Count == 0)
            {
                targetElements = new FilteredElementCollector(doc)
                    .WherePasses(categoryFilter)
                    .WhereElementIsNotElementType()
                    .Where(e => IsElementOnLevel(e, level2) == Result.Succeeded)
                    .ToList();
            }

            if (targetElements.Count == 0)
            {
                message = $"Không tìm thấy cột hoặc dầm nào thuộc '{level2.Name}'.";
                return Result.Failed;
            }

            // 3. Highlight / Select đối tượng trên giao diện Revit
            ICollection<ElementId> selectedIds = targetElements.Select(e => e.Id).ToList();
            uidoc.Selection.SetElementIds(selectedIds);

            // Đưa vào ElementSet để Revit highlight khi trả về Result.Failed (nếu cần)
            foreach (Element elem in targetElements)
            {
                elements.Insert(elem);
            }

            Autodesk.Revit.UI.TaskDialog.Show(
                "Kết quả chọn đối tượng",
                $"Đã chọn và highlight {targetElements.Count} đối tượng (Cột & Dầm) thuộc '{level2.Name}'."
            );

            return Result.Succeeded;
        }

        private Result IsElementOnLevel(Element elem, Level targetLevel)
        {
            if (elem.LevelId == targetLevel.Id)
                return Result.Succeeded;

            BuiltInParameter[] levelParams = new BuiltInParameter[]
            {
            BuiltInParameter.SCHEDULE_LEVEL_PARAM,
            BuiltInParameter.FAMILY_BASE_LEVEL_PARAM,
            BuiltInParameter.INSTANCE_REFERENCE_LEVEL_PARAM,
            BuiltInParameter.RBS_START_LEVEL_PARAM
            };

            foreach (BuiltInParameter bip in levelParams)
            {
                Parameter p = elem.get_Parameter(bip);
                if (p != null && p.StorageType == StorageType.ElementId && p.AsElementId() == targetLevel.Id)
                {
                    return Result.Succeeded;
                }
            }
            return Result.Failed;
        }
    }
}