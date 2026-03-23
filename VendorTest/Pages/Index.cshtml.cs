using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace VendorTest.Pages
{
    public class IndexModel : PageModel
    {
        #region Properties

        private static ConcurrentDictionary<int, int> CurrentPage { get; set; } = new ConcurrentDictionary<int, int>();

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties)]
        public static Type CurrentType { get; private set; }
        public static PropertyInfo SubCollection { get; private set; }

        public static PropertyInfo[] CurrentTypeProperties
        {
            get
            {
                var CurrentProperties = new List<PropertyInfo>
                {
                    Base.GetPrimary(GridType)
                };
                foreach (var prop in Base.GetProperties(GridType))
                    if (!CurrentProperties.Contains(prop)) CurrentProperties.Add(prop);
                return CurrentProperties.ToArray();
            }
        }

        public static String CurrentTypePrimaryKey
        {
            get
            {
                return Base.GetPrimaryKey(GridType);
            }
        }

        public static Type GridType
        {
            get
            {
                if (SubCollection == null) return CurrentType;
                return SubCollection.PropertyType.GetElementType();
            }
        }

        #endregion

        #region Public

        public static bool IsPrimaryKey(PropertyInfo prop)
        {
            return CurrentTypePrimaryKey == prop.Name;
        }

        public static bool PropertyNotVisible(PropertyInfo prop)
        {
            return Base.GetDisplayProperty(prop, typeof(Base.DisplayWidth), "") == "0";
        }

        public static string GetLabel(PropertyInfo prop)
        {
            return Base.GetDisplayProperty(prop, typeof(Base.Label), prop.Name);
        }

        public static bool SetTypeFromCollection(String typeAsString)
        {
            if (String.IsNullOrEmpty(typeAsString)) return false;
            SubCollection = null;
            CurrentType = Program.MainDBCollections.Keys.FirstOrDefault(a => a.FullName == typeAsString);
            CurrentPage = new ConcurrentDictionary<int, int>();
            return true;
        }

        public static bool SetSubCollection(PropertyInfo subCollection)
        {
            if (subCollection == null) return false;
            SubCollection = subCollection;
            CurrentPage = new ConcurrentDictionary<int, int>();
            return true;
        }

        public static async Task HandleFormCollection(HttpRequest req)
        {
            IFormCollection fm = req.Form;

            // Navigation
            var nextkey = fm.Keys.FirstOrDefault(a => a.StartsWith("_Next", StringComparison.InvariantCultureIgnoreCase));
            if (nextkey != null && nextkey.Split('_').Length > 2 && int.TryParse(nextkey.Split('_')[2], out var tablenumber))
            {
                CurrentPage[tablenumber] += 1;
                return;
            }
            var prevkey = fm.Keys.FirstOrDefault(a => a.StartsWith("_Previous", StringComparison.InvariantCultureIgnoreCase));
            if (prevkey != null && prevkey.Split('_').Length > 2 && int.TryParse(prevkey.Split('_')[2], out var tablenumber2))
            {
                CurrentPage[tablenumber2] -= 1;
                return;
            }

            if (IndexModel.SetTypeFromCollection(fm["table"])) return;

            var FormBinding = new Binding();
            await FormBinding.BindFormCollectionToDbCollection(req);
        }

        #endregion
    }
}
//}
//}
