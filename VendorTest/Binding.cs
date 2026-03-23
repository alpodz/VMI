using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using VendorTest.Pages;

namespace VendorTest
{
    public class Binding
    {
        private IBase[] SubCollectionRows;

        private async Task<bool> BindFormToAdd(Microsoft.AspNetCore.Http.IFormCollection fm)
        {
            if (!fm.ContainsKey("_Add") || !fm.ContainsKey("_Add_Type")) return false;

            string addType = fm["_Add_Type"].ToString();
            Type coreType = Program.Types[addType];

            if (coreType == null) return false;
            if (IndexModel.SubCollection == null)
            {
                BaseDictionary.AddtoDBCollection(coreType, Program.MainDBCollections[coreType]);
                await BaseDictionary.SaveDictionary(Program.DBLocation, coreType, Program.MainDBCollections[coreType]);
            }
            else
            {
                SubCollectionRows = BaseDictionary.AddtoType(coreType, SubCollectionRows);
                await BaseDictionary.SaveDictionary(Program.DBLocation, IndexModel.CurrentType, Program.MainDBCollections[IndexModel.CurrentType]);
            }
            return true;
        }

        private async Task<bool> BindFormDelete(Type thistype, IFormCollection fm, int i)
        {
            if (!fm.ContainsKey(i + "_Delete")) return false;
            var PrimaryKeyToRemove = fm["id"][i];
            if (IndexModel.SubCollection == null)
            {
                Program.MainDBCollections[thistype][PrimaryKeyToRemove].MarkDeleted();
                await BaseDictionary.SaveDictionary(Program.DBLocation, thistype, Program.MainDBCollections[thistype]);
            }
            else
            {
                SubCollectionRows = SubCollectionRows.Where(a => a.GetPrimaryKeyValue() != PrimaryKeyToRemove).ToArray();
                await BaseDictionary.SaveDictionary(Program.DBLocation, IndexModel.CurrentType, Program.MainDBCollections[IndexModel.CurrentType]);
            }
            return true;
        }

        private void BindtoExistingProperty(Type thistype, IFormCollection fm, int i)
        {
            Base item = null;
            if (IndexModel.SubCollection == null)
            {
                item = (Base)Program.MainDBCollections[thistype][fm["id"][i]];
            }
            else
            {
                item = (Base)SubCollectionRows.Where(a => a.GetPrimaryKeyValue() == fm["id"][i]).FirstOrDefault();
            }
            if (item == null) return;
            foreach (var prop in Base.GetProperties(thistype))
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

        private void PopulateCurrentTypeSubCollection(string key)
        {
            if (!Program.MainDBCollections.TryGetValue(IndexModel.CurrentType, out var currentTypeCollection))
            {
                // Handle invalid CurrentType case
                return;
            }

            if (!currentTypeCollection.TryGetValue(key, out var currentTypeItem))
            {
                // Handle invalid key case
                return;
            }

            var elementType = IndexModel.SubCollection.PropertyType.GetElementType();
            var newArray = Array.CreateInstance(elementType, SubCollectionRows.Length);
            SubCollectionRows.CopyTo(newArray, 0);

            IndexModel.SubCollection.SetValue(currentTypeItem, newArray);
            currentTypeItem.MarkDirty();
        }

        // we need to get creative -- the main object is handled this way, but we need to deal with bound property collections (subcollections too)
        public async Task BindFormCollectionToDbCollection(HttpRequest req)
        {
            var fm = req.Form;
            var query = req.Query;
            if (fm == null) return;

            if (!fm.ContainsKey("id") && !fm.ContainsKey("_Add") && !fm.ContainsKey("_Save")) return;

            if (await BindFormToAdd(fm)) return;

            foreach (Type thistype in Program.MainDBCollections.Keys)
            {
                for (int i = 0; i < fm["type"].Count; i++)
                {
                    if (thistype.FullName != fm["type"][i]) continue;

                    if (await BindFormDelete(thistype, fm, i)) break;

                    BindtoExistingProperty(thistype, fm, i);

                    if (await SaveMainObject(thistype)) continue;

                    if (await SaveSubCollection(query["key"])) continue;
                }
            }
        }

        private async Task<bool> SaveMainObject(Type thistype)
        {
            if (IndexModel.SubCollection != null) return false;
            await BaseDictionary.SaveDictionary(Program.DBLocation, thistype, Program.MainDBCollections[thistype]);
            return true;
        }

        private async Task<bool> SaveSubCollection(string key)
        {
            if (IndexModel.SubCollection == null || String.IsNullOrEmpty(key) || !IndexModel.SubCollection.PropertyType.IsArray) return false;
            PopulateCurrentTypeSubCollection(key);
            await BaseDictionary.SaveDictionary(Program.DBLocation, IndexModel.CurrentType, Program.MainDBCollections[IndexModel.CurrentType]);
            return true;
        }                     

    }
}
