using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System;
using System.Reflection;
using VendorTest.Pages;

namespace VendorTest
{
    public class ProcessRequest
    {
        public async Task<IBase[]> GetRows(HttpRequest httpRequest)
        {
            string tableName = httpRequest.Query["table"].ToString();
            if (!String.IsNullOrEmpty(tableName))
                IndexModel.SetTypeFromCollection(tableName);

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

        private async Task<IBase[]> RequestToRefresh(string TableName)
        {
            IndexModel.SetTypeFromCollection(TableName);
            if (IndexModel.CurrentType == null) return null;
            Program.MainDBCollections = await BaseDictionary.RefreshCollection(Program.DBLocation, Program.MainDBCollections, IndexModel.CurrentType);

            return ResetPaging(Program.MainDBCollections[IndexModel.CurrentType].Values.Cast<IBase>());
        }

        private async Task<IBase[]> RequestToGetSubCollection(string subcollection, string key)
        {
            IndexModel.SetSubCollection(IndexModel.CurrentType.GetProperty(subcollection));
            var SubCollectionRows = await QueryForSubCollection(IndexModel.CurrentType, key);

            return ResetPaging(SubCollectionRows);
        }

        private IBase[] ResetPaging(IEnumerable<IBase> newrows)
        {
            int currentPage = 0;
            int pageSize = 10;
            return newrows
                .Skip(currentPage * pageSize)
                .Take(pageSize)
                .ToArray();
        }

        private async Task<IBase[]> QueryForSubCollection(Type currentType, string chosenKey)
        {
            if (IndexModel.SubCollection == null)
                return null;

            // same collection
            Program.MainDBCollections = await BaseDictionary.RefreshCollection(Program.DBLocation, Program.MainDBCollections, currentType);

            if (!Program.MainDBCollections.TryGetValue(currentType, out var collectionDict))
                return null;

            if (!collectionDict.TryGetValue(chosenKey, out var chosenItem))
                return null;

            if (!IndexModel.SubCollection.PropertyType.IsArray)
                return null;

            var elementType = IndexModel.SubCollection.PropertyType.GetElementType();

            if (!elementType.GetInterfaces().Contains(typeof(IBase)))
                return null;

            IBase[] returnedrows = (IBase[])IndexModel.SubCollection.GetValue(chosenItem);
            returnedrows ??= BaseDictionary.AddtoType(elementType, returnedrows);

            return returnedrows;
        }
    }
}
