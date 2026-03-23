using DB.Admin;
using DB.Vendor;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Functions.Internal
{
    public class adjinventory
    {
        [FunctionName(nameof(adjinventory))]
        public async Task Run([QueueTrigger(nameof(adjinventory))] Order order, ILogger log)
        {
            string myappsettingsValue = await new CosmosDB.Config().GetValue("AzureCosmos");
            var DBLocation = new CosmosDB.CosmoObject(myappsettingsValue);

            log.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");

            var objPart = await DBLocation.GetObjectAsync<Part>(order.PartID);
            if (objPart == null) return;

            if (order.VendorOrder)
            {
                objPart.InStock += order.TotalAmountOrdered;
                order.Message = "Vendor - Shipment Arrived.";
                await DBLocation.SaveObjectAsync(objPart);
            }
            else
            {
                foreach (var objRecipe in objPart.PartRecipe)
                {
                    var objAssocPart = await DBLocation.GetObjectAsync<Part>(objRecipe.PartID);
                    if (objAssocPart == null) return;
                    objAssocPart.InStock -= order.TotalAmountOrdered;
                    await DBLocation.SaveObjectAsync(objAssocPart);
                }
                order.Message = "Customer - Shipment Ready.";
            }
            await DBLocation.SaveObjectAsync(order);

        }
    }
}
