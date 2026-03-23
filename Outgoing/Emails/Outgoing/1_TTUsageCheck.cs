using Core;
using CosmosDB;
using DB.Admin;
using DB.Vendor;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

public class TTUsageChecker
{
    /// <summary>
    /// Checks the Usage of Items and sends email via 'sendadmin'
    /// 
    /// Notifies Admin to Take Action
    /// </summary>
    /// <param name="myTimer"></param>
    /// <param name="log"></param>
    /// <returns></returns>
    [FunctionName(nameof(TTUsageChecker))]
    public static async Task Run([TimerTrigger("* */5 * * * *")] TimerInfo myTimer, ILogger log)
    {
        log.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");

        string myappsettingsValue = await new CosmosDB.Config().GetValue("AzureCosmos");
        var DBLocation = new CosmosDB.CosmoObject(myappsettingsValue);
        var Parts = await BaseDictionary.PopulateDictionary(DBLocation,typeof(Part));
        var AdminEmail = await DBLocation.GetObjectAsync<Configuration>(nameof(ExchangedOrders.RequiredConfiguration.AdminEmail));

        // only process if these items are set
        if (Parts == null || AdminEmail == null) return;
               
        // calculate first
        foreach (var objPart in Parts.Values.Cast<Part>())
            objPart.CalculateFields(ref Parts);

        // schedule next
        foreach (var objPart in Parts.Values.Cast<Part>())
        {
            if (objPart.AssignedVendorPart == null) return;
            if (objPart.PullQuantity == 0) return;
            if (objPart.PullQuantity < objPart.InStock + objPart.OrderedAmt) return;
            // check existing orders
            // these have not been ordered so we're skipping them (need work)
            if (objPart.PartsOnOrder.FirstOrDefault(a => a.VendorOrder == true && !a.DateOrdered.HasValue) != null) return;
            SendAdmin(DBLocation, objPart, AdminEmail.Value);
        }
    }

    private static async void SendAdmin(CosmoObject DBLocation, Part objPart, String AdminEmail)
    {
        // we're going to push the required by date because perhaps it's 'too late', we'll make it the current date
        var requiredby = objPart.DateRequiredBy.Value;
        var assignedVendor = objPart.AssignedVendorPart[0];
        if (requiredby < DateTime.Now.Date) requiredby = DateTime.Now.Date.AddDays(assignedVendor.LeadDays);
        var guid = Guid.NewGuid().ToString();

        var objOrder = new Order()
        {
            id = guid,
            CustomerID = assignedVendor.CustomerID,
            PartID = objPart.id,
            VendorOrder = true,
            //ShipmentAmount = objPart.PullQuantity,
            TotalAmountOrdered = objPart.PullQuantity,
            //Shipment = "1 of 1",
            Message = $"Order Required!",
            RequiredBy = requiredby,
            VendorPartName = assignedVendor.VendorPartName,
            WorkcenterID = "0",
        };

        // Puts it in the Grid
        objOrder.DateAdminLastNotified = DateTime.Now.Date;
        objPart.PartsOnOrder = (Order[])objPart.PartsOnOrder.Append(objOrder);
        await DBLocation.SaveObjectAsync(objPart);

        var body = $"{objOrder.Message} {objOrder.VendorPartName} with a Quantity of: {objOrder.TotalAmountOrdered} and is needed by: {objOrder.RequiredBy.GetValueOrDefault(DateTime.MinValue)}";
        if (objPart.DateRequiredBy.GetValueOrDefault(DateTime.MinValue) < DateTime.Now.Date) body += " WARNING: The Date Required is in the Past, we will request the current date plus lead time";
        body += $"<BR><BR>Reply to this Email to Proceed. (Subject must be: 'Re: VENDOR ORDER NEEDED:')).";

        // Purposes of Emailing (for easy splitting)
        string ToAddress = AdminEmail;
        string Subject = ExchangedOrders.SetSubject(ExchangedOrders.OutgoingMessageType.requiredorder) + objPart.id;
        string Body = body;

        string OutgoingQueueMessage = $"{ToAddress}||{Subject}||{Body}";
        CosmosDB.AzureQueue.SendToService("AzureWebJobsStorage", nameof(ExchangedOrders.OutgoingEmailType.sendadmin), OutgoingQueueMessage);
    }
}
