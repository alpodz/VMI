using System.Collections;

namespace Interfaces
{
    public interface IDBObject
    {
        Task SaveObjectAsync(IBase item);
        Task<IList> PopulateCollectionAsync(Type type, String ID = "%");
        Task<IList<T>> PopulateCollectionAsync<T>(String ID);
        Task SaveCollectionAsync(IList col);
        Task<T?> GetObjectAsync<T>(string ID);
    }
}