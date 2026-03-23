using Interfaces;
using System.Collections;
using System.Reflection;

public class BaseDictionary
{

    public static Dictionary<Type, Dictionary<String, IBase>> CreateDictionary(Dictionary<string, Type> DBClassObjects)
    {
 //       var DBClassObjects = Assembly.Load("Core").GetTypes().Where(t => t.IsSubclassOf(typeof(Base)));
        var MainDBCollections = new Dictionary<Type, Dictionary<String, IBase>>();
        foreach (Type item in DBClassObjects.Values)
            MainDBCollections.Add(item, new Dictionary<string, IBase>());
        return MainDBCollections;
    }

    public static void AddDynamic(Type item,out Base? newbase,out string guid)
    {
        newbase = null;
        guid = string.Empty;
        if (item == null) return;
        if (Activator.CreateInstance(item) is not Base newi) return;
        if (Base.GetPrimaryKey(item) is not string primarykey) return;
        if (item.GetRuntimeProperty(primarykey) is not PropertyInfo prop) return;
        guid = Guid.NewGuid().ToString();      
        newi.IsDirty = true;
        prop.SetValue(newi, guid);
        newbase = newi;
    }

    public static IBase[] AddtoType(Type item,IBase[] instance)
    {
        AddDynamic(item, out var newbase, out var guid);
        if (instance == null)
            if(newbase != null)
                instance = new IBase[] { newbase };
            else
                instance = Array.Empty<IBase>();
        return instance;
    }

    public static void AddtoDBCollection(Type item, Dictionary<String, IBase> instance)
    {
        AddDynamic(item, out var newbase,out var guid);
        if (newbase != null)
            instance.Add(guid, newbase);
    }

    public async static Task<Dictionary<String, IBase>> PopulateDictionary(IDBObject DBLocation, Type item)
    {
        var col = await DBLocation.PopulateCollectionAsync(item);
        return col.Cast<IBase>().ToDictionary(a => a.GetPrimaryKeyValue());
    }

    public async static Task<Dictionary<Type, Dictionary<String, IBase>>> RefreshCollection(IDBObject DBLocation, Dictionary<Type, Dictionary<String, IBase>> CurrentCollection, Type TypetoRefresh)
    {
        var Exists = CurrentCollection.ContainsKey(TypetoRefresh);
        var ReloadedDict = await PopulateDictionary(DBLocation, TypetoRefresh);
        if (!Exists)
            CurrentCollection.Add(TypetoRefresh, ReloadedDict);
        else
            CurrentCollection[TypetoRefresh] = ReloadedDict;

        return CurrentCollection;
    }

    public async static Task<Dictionary<Type, Dictionary<String, IBase>>> PopulateMainCollection(IDBObject DBLocation)
    {
        var DBClassObjects = Assembly.Load("Core").GetTypes().Where(t => t.IsSubclassOf(typeof(Base)));
        var MainDBCollections = new Dictionary<Type, Dictionary<String, IBase>>();
        foreach (Type item in DBClassObjects)
        {
            MainDBCollections.Add(item, await PopulateDictionary(DBLocation, item));
            // for some collections, I want to include 'None option'            
            if (item == typeof(DB.Admin.Workcenter) && !MainDBCollections[typeof(DB.Admin.Workcenter)].ContainsKey("0"))
            {
                var DefaultWC = new DB.Admin.Workcenter
                {
                    id = "0",
                    Name = "Shipment From Vendor"
                };
                MainDBCollections[typeof(DB.Admin.Workcenter)].Add("0", DefaultWC);
            }
        }
        return MainDBCollections;
    }

    public async static Task SaveDictionary(IDBObject DBLocation, Type CollectionType, Dictionary<String, IBase> CollectionToSave)
    {
        IList col = CollectionToSave.Values.ToList();
        await DBLocation.SaveCollectionAsync(col);
    }
}
