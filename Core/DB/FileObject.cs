using Interfaces;
using System.Collections;
using System.Text.Json;

namespace Core.DB
{
    public class FileObject : IDBObject
    {
        public FileObject(string dBLocation) { _DBLocation = dBLocation; }

        private static string _DBLocation = string.Empty;

        private static readonly string FileFormat = ".json";

        private static string? _Name;
        private static string? Name
        {
            get { return $"{_DBLocation}{_Name}{FileFormat}"; }
            set { _Name = value; }
        }

        #region "Private"
        private static async Task SaveFileSystem(string json, Type CollectionType)
        {
            Name = CollectionType.Name;
            string tempFile = Path.GetTempFileName();
            await File.WriteAllTextAsync(tempFile, json);
            if (File.Exists(Name))
                File.Delete(Name);
            File.Move(tempFile, Name);
        }
        private static async Task<IList> ReadFileSystem(IList col)
        {
            var ElementType = col.GetType().GetElementType();
            if (ElementType == null) return col;
            Name = ElementType.Name;
            if (!File.Exists(Name)) throw new Exception(Name + "does not exist.");
            using FileStream openStream = File.OpenRead(Name);
            var returned = (IList?)await JsonSerializer.DeserializeAsync(openStream, col.GetType());
            if (returned == null) return col;
            return returned;
        }

        #endregion

        public async Task SaveCollectionAsync(IList CollectionToSave)
        {
            var listType = typeof(List<>);
            var constr = listType.MakeGenericType(CollectionToSave.GetType());
            if (Activator.CreateInstance(constr) is not IList<IBase> instance)
                throw new Exception(CollectionToSave.GetType().Name + " has no parameterless constructor");
            foreach (IBase obj in CollectionToSave)
                instance.Add(obj);
            using MemoryStream ms = new();
            using var writer = new Utf8JsonWriter(ms);
            System.Text.Json.JsonSerializer.Serialize(writer, instance, constr);
            await SaveFileSystem(System.Text.Encoding.UTF8.GetString(ms.ToArray()), CollectionToSave.GetType());
        }

        public static Task AsyncException()
        {
            throw new Exception("Not Implemented!");
        }

        public async Task SaveObjectAsync(IBase item)
        {
            await AsyncException();
        }

        public async Task<IList> PopulateCollectionAsync(Type type, String ID = "%")
        {
            var listType = typeof(List<>);
            var constr = listType.MakeGenericType(type);
            var instance = (IList?)Activator.CreateInstance(constr);
            return instance == null
                ? throw new Exception(type.Name + " has no parameterless constructor")
                : await ReadFileSystem(instance);
        }

        public async Task<IList<T>> PopulateCollectionAsync<T>(String ID = "%")
        {
            var listType = typeof(List<>);
            var constr = listType.MakeGenericType(typeof(T));
            var instance = (IList<T>?)Activator.CreateInstance(constr);
            if (instance == null)
                throw new Exception(typeof(T).Name + " has no parameterless constructor");
            var instance2 = (IList)instance;
            return (IList<T>) await ReadFileSystem(instance2);
        }



        public async Task<T?> GetObjectAsync<T>(string ID)
        {
            await AsyncException();
            return default;
        }

    }
}
