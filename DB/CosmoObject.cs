using Interfaces;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Cosmos.Serialization.HybridRow;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections;
using System.Diagnostics;

namespace CosmosDB
{
    public class CosmoObject : IDBObject
    {
        #region "Cosmo Unique"
        CosmosClient _client;
        Container? _container;
        Database? _db;
        //Type? _typeofContainer;

        string ContainerName { get { return "Objects"; } }
        string PartitionKey { get { return "Partition"; } }

        public CosmoObject(String connectionString)
        {
            _client = new CosmosClient(connectionString);
            var task = PrepConnection();
            task.Wait();
        }

        private async Task PrepConnection()
        {
            //_db = await _client.CreateDatabaseIfNotExistsAsync("VMI");
            //await _db.DeleteAsync();
            _db = await _client.CreateDatabaseIfNotExistsAsync("VMI");
            if (_db == null || ContainerName == null || PartitionKey == null) return;
            _container = await _db.CreateContainerIfNotExistsAsync(ContainerName, "/" + PartitionKey);
        }

        #endregion

        #region Private Methods
        private async Task Save(IBase item, bool listsave)
        {
            if (_container == null || item is not Base baseItem) return;
            if (baseItem.IsDeleted)
            {
                await _container.DeleteItemStreamAsync(item.GetPrimaryKeyValue(), new PartitionKey(baseItem.Partition));
                return;
            }
            if (listsave && !baseItem.IsDirty && !baseItem.IsNew) return;
            
            using MemoryStream savestream = new();
            await using StreamWriter writer = new(savestream);

            await writer.WriteAsync(System.Text.Json.JsonSerializer.Serialize(item, item.GetType()));
            await writer.FlushAsync();
            savestream.Position = 0;

            await _container.UpsertItemStreamAsync(savestream, new PartitionKey(baseItem.Partition));
            baseItem.IsDirty = false;
        }

        private async Task<IList> PopulateTypeCollection(Type type,String ID = "%")
        {
            var listType = typeof(List<>);
            var constr = listType.MakeGenericType(type);
            var instance = (IList?)Activator.CreateInstance(constr);
            if (instance == null)
                throw new Exception("The Type: " + type.Name + " has no constructor which has no parameter!");

            var query = ID == "%"
                ? $"SELECT * FROM _{ContainerName} c WHERE STARTSWITH(c.Partition, '_{type.Name}_')"
                : $"SELECT * FROM _{ContainerName} c WHERE c.Partition = '_{type.Name}_{ID}' AND c.id = {ID}";

            if (_container == null)
                return instance;

            using (FeedIterator iter = this._container.GetItemQueryStreamIterator(new QueryDefinition(query)))
            {
                while (iter.HasMoreResults)
                {
                    using ResponseMessage response = await iter.ReadNextAsync();
                    if (response == null)
                        return instance;

                    using var reader = new StreamReader(response.Content);
                    String output = await reader.ReadToEndAsync();
                    var obj = JObject.Parse(output);
                    Debug.WriteLine(System.Text.ASCIIEncoding.Unicode.GetByteCount(output));
                    if (!obj.TryGetValue("Documents", StringComparison.InvariantCultureIgnoreCase, out var _documents))
                        return instance;
                    var result = (IList) JsonConvert.DeserializeObject(_documents.ToString(), instance.GetType());
                    if (result == null)
                        return instance;

                    foreach (IBase item in result)
                    {
                        item.MarkOld();
                        instance.Add(item);
                    }
                }
            }

            return instance;
        }

        #endregion

        public async Task SaveObjectAsync(IBase item)
        {
            await Save(item, false);
        }

        public async Task<IList<T>> PopulateCollectionAsync<T>(String id = "%")
        {
            return (IList<T>)await PopulateTypeCollection(typeof(T), id);
        }

        public async Task<IList> PopulateCollectionAsync(Type type, String id = "%")
        {
            return await PopulateTypeCollection(type, id);
        }

        public async Task SaveCollectionAsync(IList col)
        {
            foreach (IBase item in col)
                await Save(item, true);
        }

        public async Task<T?> GetObjectAsync<T>(string ID)
        {
            var col = (IList<T>) await PopulateTypeCollection(typeof(T), ID);
            return col.FirstOrDefault();
        }                
    }

}
