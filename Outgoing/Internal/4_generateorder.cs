using Core;
using DB.Vendor;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using System.Threading.Tasks.Dataflow;

public class generateorder
{

    // NOTE: WE NEED TO WRITE A MESSAGE TO THE VENDOR
    // The vendor should get a nice order message requiring their response, this will be processed through incomingemail
    // and be shuffled to 'completeorder'
    // 'sendauto' is the outgoing email.
    [FunctionName(nameof(ExchangedOrders.OutgoingMessageType.generateorder))]
    public static async Task Run(
        [QueueTrigger(nameof(ExchangedOrders.OutgoingMessageType.generateorder))] Order inorder, 
        ILogger log)
    {
        string myappsettingsValue = await new CosmosDB.Config().GetValue("AzureCosmos");
        var DBLocation = new CosmosDB.CosmoObject(myappsettingsValue);
        //var MainDBCollections = await Base.PopulateMainCollection(DBLocation);

        log.LogInformation($"C# queue trigger function processed message: {inorder.CustomerOrderID}");
        // only process if these items are set
        //if (MainDBCollections == null || 
        if (!inorder.DateOrdered.HasValue || string.IsNullOrEmpty(inorder.PartID) || string.IsNullOrEmpty(inorder.CustomerID) || string.IsNullOrEmpty(inorder.id)) return;

        if (!inorder.VendorOrder) return;
        
            var part = await DBLocation.GetObjectAsync<Part>(inorder.PartID);
            var PullVendor = await DBLocation.GetObjectAsync<Customer>(inorder.CustomerID);
            if (PullVendor == null || part == null) return;

            //if (!part.Populated) part.PopulateDerivedFields(DBLocation, ref MainDBCollections);
            if (part.AssignedVendorPart == null) return;
            var currentVendor = part.AssignedVendorPart[0];
            inorder.VendorPartName = currentVendor.VendorPartName;

            var OutgoingOrder = new InProgressOrder()
            {
                OrderedOrderID = inorder.id,
                OrderedPartName = inorder.VendorPartName,
                OrderedPartTotal = inorder.TotalAmountOrdered,
                to = PullVendor.EmailAddress,
            };
            // we're going to push the required by date because perhaps it's 'too late', we'll make it the current date
            var requiredby = part.DateRequiredBy.Value;
            if (requiredby < DateTime.Now.Date) requiredby = DateTime.Now.Date.AddDays(currentVendor.LeadDays);

            OutgoingOrder.RequiredBy = requiredby;
            if (inorder.DateScheduled.HasValue) OutgoingOrder.RequiredBy = inorder.DateScheduled.Value;

            if (String.IsNullOrEmpty(OutgoingOrder.to))
                CosmosDB.AzureQueue.SendToService("AzureWebJobsStorage",  nameof(ExchangedOrders.IncomingMessageType.processorder), OutgoingOrder);
            else
                CosmosDB.AzureQueue.SendToService("AzureWebJobsStorage", nameof(ExchangedOrders.OutgoingEmailType.sendauto), ConvertToEmail(OutgoingOrder));
    }

    private static string ConvertToEmail(InProgressOrder o)
    {
        var body = $"Your Customer would like to place an order. Replying to this email will automatically be interpreted that you will be able to complete this order.<BR>Vendor Part Name: {o.OrderedPartName}<BR>Number of Parts:{o.OrderedPartTotal}<BR>Required by Date:{o.RequiredBy}";
       
        var subject = ExchangedOrders.SetSubject(ExchangedOrders.OutgoingMessageType.generateorder) + o.OrderedOrderID;
        var toAddress = o.to;

        var outgoingQueueMessage = $"{toAddress}||{subject}||{body}";
        return outgoingQueueMessage;
    }
}