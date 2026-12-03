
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
            UIApplication uiapp = commandData.Application;
            UIDocument uidoc = uiapp.ActiveUIDocument;
            Document doc = uidoc.Document;

            try
            {
                // 1. Tạo đường dẫn file Shared Parameter an toàn trong LocalApplicationData
                string folderPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "RevitSharedParams"
                );
                Directory.CreateDirectory(folderPath);

                string sharedParamPath = Path.Combine(folderPath, "ShareParameter.txt");

                // Chỉ tạo file mới nếu chưa tồn tại
                if (!File.Exists(sharedParamPath))
                {
                    using (FileStream fs = File.Create(sharedParamPath))
                    {
                    }
                }

                // 2. Gán và mở file Shared Parameter
                uiapp.Application.SharedParametersFilename = sharedParamPath;
                DefinitionFile defFile = uiapp.Application.OpenSharedParameterFile();

                if (defFile == null)
                {
                    message = "Không thể mở file Shared Parameter.";
                    return Result.Failed;
                }

                // 3. Bind parameter vào model trong Transaction
                bool bindResult = false;
                using (Transaction trans = new Transaction(doc, "Instance binding"))
                {
                    trans.Start();

                    bindResult = SetNewParameterToWall(uiapp, doc, defFile);

                    if (!bindResult)
                    {
                        trans.RollBack();
                        message = "Bind parameter thất bại.";
                        return Result.Failed;
                    }

                    trans.Commit();
                }

                MessageBox.Show("Successfully add the new parameter \"Note\" by instance binding!");
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                MessageBox.Show("Lỗi: " + ex.Message);
                return Result.Failed;
            }
        }

        public bool SetNewParameterToWall(UIApplication app, Document doc, DefinitionFile myDefinitionFile)
        {
            // Lấy hoặc tạo Group trong file Shared Parameter
            DefinitionGroups myGroups = myDefinitionFile.Groups;
            DefinitionGroup myGroup = myGroups.get_Item("Revit API Course") ?? myGroups.Create("Revit API Course");

            // Lấy hoặc tạo Definition "Note"
            Definition myDefinition = myGroup.Definitions.get_Item("Note");
            if (myDefinition == null)
            {
                ExternalDefinitionCreationOptions option = new ExternalDefinitionCreationOptions("Note", SpecTypeId.String.Text);
                myDefinition = myGroup.Definitions.Create(option);
            }

            // Tạo CategorySet chứa Category Wall
            CategorySet myCategories = app.Application.Create.NewCategorySet();
            Category wallCategory = Category.GetCategory(doc, BuiltInCategory.OST_Walls);
            if (wallCategory == null)
                return false;

            myCategories.Insert(wallCategory);

            // Tạo InstanceBinding và gán vào Document
            InstanceBinding instanceBinding = app.Application.Create.NewInstanceBinding(myCategories);
            BindingMap bindingMap = doc.ParameterBindings;

            // Nếu đã bind rồi thì ReInsert, chưa thì Insert
            if (bindingMap.Contains(myDefinition))
            {
                return bindingMap.ReInsert(myDefinition, instanceBinding, GroupTypeId.Text);
            }

            return bindingMap.Insert(myDefinition, instanceBinding, GroupTypeId.Text);
        }
    }
}