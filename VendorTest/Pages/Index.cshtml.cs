using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace VendorTest.Pages
{
    public class IndexModel : PageModel
    {
        #region Properties

        private static ConcurrentDictionary<int, int> CurrentPage { get; set; } = new ConcurrentDictionary<int, int>();

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties)]
        private static Type _CurrentType;

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.NonPublicProperties)]
        public static Type CurrentType
        {
            get
            {
                return _CurrentType;
            }
            set
            {
                _CurrentType = value;
                CurrentPage = new ConcurrentDictionary<int, int>();
                var CurrentProperties = new List<PropertyInfo>
                {
                    Base.GetPrimary(CurrentType)
                };
                foreach (var prop in GetProperties(CurrentType))
                    if (!CurrentProperties.Contains(prop)) CurrentProperties.Add(prop);
                CurrentTypeProperties = CurrentProperties.ToArray();
                CurrentTypePrimaryKey = Base.GetPrimaryKey(CurrentType);
            }
        }

        public static PropertyInfo[] CurrentTypeProperties { get; private set; }

        public static String CurrentTypePrimaryKey { get; private set; }

        public static PropertyInfo SubCollection { get; set; }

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

        public static async Task<IBase[]> GetRows(HttpRequest httpRequest)
        {
            string tableName = httpRequest.Query["table"].ToString();
            if (!String.IsNullOrEmpty(tableName))
                SetTypeFromCollection(tableName);

            // when a property collection is loaded it will contain subcollection and key
            var subcollection = httpRequest.Query["subcollection"];
            var key = httpRequest.Query["key"];
            if (!String.IsNullOrEmpty(subcollection) && !String.IsNullOrEmpty(key))
                return await RequestToGetSubCollection(subcollection, key);

            // if no subcollection / key, we're assuming refresh:
            if (!String.IsNullOrEmpty(tableName))
                return await RequestToRefresh(tableName);

            return null;            
        }
        public static async Task HandleFormCollection(IFormCollection fm)
        {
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

            if (fm.ContainsKey("table"))
            {
                String table = fm["table"];
                SetTypeFromCollection(table);
                return;
            }

            if (fm.ContainsKey("id") || fm.ContainsKey("_Add") || fm.ContainsKey("_Save"))
            {
                await BindFormCollectionToDbCollection(fm);
                return;
            }
            return;
        }


        #endregion

        #region Private

        [UnconditionalSuppressMessage("Don't worry about it", "IL2070")]
        private static IEnumerable<PropertyInfo> GetProperties(Type entityType)
        {
            IEnumerable<PropertyInfo> result = entityType.GetProperties();
            return result;
        }

        //private static async Task<IBase[]> RequestToChangeTypeAndLoadKey(Type newType, HttpRequest httpRequest)
        //{
        //    IBase[] rows;
        //    if (newType == null || !httpRequest.Query.ContainsKey("key")) return null;

        //    rows = (await QueryForReferencedItem(CurrentType, newType, httpRequest.Query["key"])).ToArray();
        //    CurrentType = newType;
        //    return rows;
        //}

        private static async Task<IBase[]> RequestToRefresh(string TableName)
        {
            SetTypeFromCollection(TableName);
            if (CurrentType == null) return null;
            Program.MainDBCollections = await BaseDictionary.RefreshCollection(Program.DBLocation, Program.MainDBCollections, CurrentType);

            int currentPage = CurrentPage.GetOrAdd(0, 0);
            int pageSize = 10;
            var rows = Program.MainDBCollections[CurrentType].Values
                .Cast<IBase>()
                .Skip(currentPage * pageSize)
                .Take(pageSize)
                .ToArray();

            return rows;
        }

        public static async Task<IBase[]> RequestToGetSubCollection(string subcollection, string key)
        {
            SubCollection = CurrentType.GetProperty(subcollection);
            return (await QueryForSubCollection(CurrentType, key)).ToArray();
        }
                
        private static void SetTypeFromCollection(String typeAsString)
        {
            CurrentType = Program.MainDBCollections.Keys.FirstOrDefault(a => a.FullName == typeAsString);
        }

        private static async Task<IBase[]> QueryForSubCollection(Type currentType, string chosenKey)
        {
            if (SubCollection == null)
                return null;

            // same collection
            Program.MainDBCollections = await BaseDictionary.RefreshCollection(Program.DBLocation, Program.MainDBCollections, currentType);

            if (!Program.MainDBCollections.TryGetValue(currentType, out var collectionDict))
                return null;

            if (!collectionDict.TryGetValue(chosenKey, out var chosenItem))
                return null;

            if (!SubCollection.PropertyType.IsArray)
                return null;

            var elementType = SubCollection.PropertyType.GetElementType();

            if (!elementType.GetInterfaces().Contains(typeof(IBase)))
                return null;

            IBase[] returnedrows = (IBase[]) SubCollection.GetValue(chosenItem);
            if (returnedrows == null)
                BaseDictionary.AddtoType(elementType,ref returnedrows);                
            return returnedrows;
        }

        //private static async Task<IEnumerable<IBase>> QueryForReferencedItem(Type currentType, Type foreignKeyType, string foreignKeyNumber)
        //{
        //    List<IBase> referencedItems = new List<IBase>();

        //    PropertyInfo foreignKeyProperty = FindForeignKeyProperty(currentType, foreignKeyType);

        //    if (foreignKeyProperty == null)
        //        return referencedItems;

        //    Program.MainDBCollections = await BaseDictionary.RefreshCollection(Program.DBLocation, Program.MainDBCollections, foreignKeyType);

        //    foreach (var item in Program.MainDBCollections[foreignKeyType].Values)
        //    {
        //        var foundValue = foreignKeyProperty.GetValue(item);
        //        if (foundValue != null && foundValue.ToString() == foreignKeyNumber)
        //            referencedItems.Add(item);
        //    }

        //    return referencedItems;
        //}

        //private static PropertyInfo FindForeignKeyProperty(System.Type currentType, System.Type ForeignKeyType)
        //{
        //    foreach (var tableprop in GetProperties(ForeignKeyType))
        //    {
        //        if (Base.GetAttribute(tableprop, typeof(Base.ForeignKey), out var foreignkey))
        //            if (((Base.ForeignKey)foreignkey).GetName().FullName == currentType.FullName)
        //                return tableprop;
        //    }
        //    return null;
        //}

        private static async Task BindFormCollectionToDbCollection(Microsoft.AspNetCore.Http.IFormCollection fm)
        {
            if (fm == null) return;

            if (fm.ContainsKey("_Add") && fm.ContainsKey("_Add_Type"))
            {
                string addType = fm["_Add_Type"].ToString();
                Type coreType = Assembly.Load("Core").GetType(addType);

                if (coreType != null)
                {
                    BaseDictionary.AddtoDBCollection(coreType, Program.MainDBCollections[coreType]);
                    await BaseDictionary.SaveDictionary(Program.DBLocation, coreType, Program.MainDBCollections[coreType]);
                }
                return;
            }

            foreach (Type thistype in Program.MainDBCollections.Keys)
            {
                for (int i = 0; i < fm["type"].Count; i++)
                {
                    if (thistype.FullName != fm["type"][i]) continue;
                    if (fm.ContainsKey(i + "_Delete"))
                    {
                        Program.MainDBCollections[thistype][fm["id"][i]].MarkDeleted();
                        await BaseDictionary.SaveDictionary(Program.DBLocation, thistype, Program.MainDBCollections[thistype]);
                        break;
                    }
                    else
                    {
                        Base item = (Base)Program.MainDBCollections[thistype][fm["id"][i]];

                        foreach (var prop in GetProperties(thistype))
                        {
                            if (Base.GetAttribute(prop, typeof(Base.PrimaryKey))) continue;
                            if (Base.GetAttribute(prop, typeof(JsonIgnoreAttribute))) continue;
                            if (Base.GetAttribute(prop, typeof(Base.ReadOnly))) continue;
                            if (Base.GetDisplayProperty(prop, typeof(Base.DisplayWidth), "") == "0") continue;
                            if (fm.ContainsKey(i + "_" + prop.Name))
                                item.SetProperty(prop, fm[i + "_" + prop.Name]);
                            else if (prop.PropertyType == typeof(bool))
                                item.SetProperty(prop, "false");
                            else
                                item.SetProperty(prop, null);
                        }
                    }
                    await BaseDictionary.SaveDictionary(Program.DBLocation, thistype, Program.MainDBCollections[thistype]);
                }
            }
        }

        #endregion
    }
}
//}
//}
