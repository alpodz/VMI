using Core;
using DB.Vendor;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Functions.Emails.Incoming.ToInternal;
public class processrequiredorder
{
    [FunctionName(nameof(ExchangedOrders.IncomingMessageType.processrequiredorder))]
    public static async Task Run(
        [QueueTrigger(nameof(ExchangedOrders.IncomingMessageType.processrequiredorder))] InProgressOrder response, 
        ILogger log)
    {
        if (response == null) return;
        string myappsettingsValue = await new CosmosDB.Config().GetValue("AzureCosmos");
        var DBLocation = new CosmosDB.CosmoObject(myappsettingsValue);
        // This is a misnomer, it's actually a part id coming back in this case
        var _Part =await DBLocation.GetObjectAsync<Part>(response.OrderedOrderID);

        if (_Part == null) return;
        var _Order = _Part.PartsOnOrder.FirstOrDefault(a => a.VendorOrder == true && !a.DateOrdered.HasValue);
        if (_Order == null) return; // error
        ((IBase)_Order).SendOrderService = new CosmosDB.AzureQueue(Environment.GetEnvironmentVariable("AzureWebJobsStorage"), nameof(ExchangedOrders.OutgoingMessageType.generateorder));
        _Order.DateOrdered = DateTime.Now.Date;
        await DBLocation.SaveObjectAsync(_Part);
    }
}
