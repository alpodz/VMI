using Core;
using DB.Admin;
using DB.Vendor;
using Microsoft.Azure.WebJobs;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

public class TTAdminReminders
{
    /// <summary>
    /// Emails via the Queue:  "sendadmin"
    /// 
    /// RequestVendorOrder      VENDOR ORDER NEEDED     -   Ask Admin For Permission to Place Order
    /// OldUnOrdered            PENDING UNORDERED       -   Pending Unordered Orders - No Order Date
    /// OldUnScheduled          PENDING UNSCHEDULED     -   Pending Unscheduled Orders - No Scheduled Date
    /// OldUnCompleted Out      PENDING UNCOMPLETED     -   Pending Uncompleted Orders - No Completed Date

    /// Prospective:
    ///-- SendAdminCustomerFail ORDER FAILURE           -   Non-Vendor Order - Order Date, Not Scheduled(Message)
    ///-- SendAdminVendorFail   ORDER FAILURE           -   Vendor Order - Order Date, Not Scheduled(Message)
    /// </summary>
    [FunctionName(nameof(TTAdminReminders))]
    public async Task Run([TimerTrigger("0 */3 * * * *")] TimerInfo myTimer, ILogger log)
    {
        log.LogInformation($"C# Timer trigger function executed at: {DateTime.Now}");

        var cosmosConfig = new CosmosDB.Config();
        var appsettings = await cosmosConfig.GetValue("AzureCosmos");
        var DBLocation = new CosmosDB.CosmoObject(appsettings);
        var adminEmailConfig = await DBLocation.GetObjectAsync<Configuration>(nameof(ExchangedOrders.RequiredConfiguration.AdminEmail));

        if (adminEmailConfig == null)
        {
            log.LogWarning("Admin email configuration not found. Exiting function.");
            return;
        }

        var adminEmail = adminEmailConfig.Value;

        var Orders = await DBLocation.PopulateCollectionAsync(typeof(Order));

        if (Orders == null)
        {
            log.LogInformation("No orders found. Exiting function.");
            return;
        }

        var multipleOrders = new Dictionary<ExchangedOrders.OutgoingMessageType, List<Order>>();

        foreach (Order objOrd in Orders.Cast<Order>())
        {
            if (objOrd.DateAdminLastNotified.HasValue && objOrd.DateAdminLastNotified.Value.Date == DateTime.Now.Date)
            {
                continue;
            }

            ExchangedOrders.OutgoingMessageType messageType = DetermineMessageType(objOrd);

            if (messageType == ExchangedOrders.OutgoingMessageType.Unknown)
            {
                continue;
            }

            if (!multipleOrders.ContainsKey(messageType))
            {
                multipleOrders.Add(messageType, new List<Order>());
            }

            multipleOrders[messageType].Add(objOrd);
        }

        foreach (var message in multipleOrders)
        {
            var body = GenerateMessageBody(message.Value);
            var subject = ExchangedOrders.SetSubject(message.Key) + " Summary";
            var toAddress = adminEmail;

            var outgoingQueueMessage = $"{toAddress}||{subject}||{body}";

            foreach (var order in message.Value)
            {
                order.DateAdminLastNotified = DateTime.Now.Date;
                await DBLocation.SaveObjectAsync(order);
            }

            CosmosDB.AzureQueue.SendToService("AzureWebJobsStorage", nameof(ExchangedOrders.OutgoingEmailType.sendadmin), outgoingQueueMessage);
        }
    }

    private ExchangedOrders.OutgoingMessageType DetermineMessageType(Order order)
    {
        if (!order.DateOrdered.HasValue)
        {
            return ExchangedOrders.OutgoingMessageType.remindadminunordered;
        }
        else if (!order.DateScheduled.HasValue)
        {
            return ExchangedOrders.OutgoingMessageType.remindadminunscheduled;
        }
        else if (order.DateScheduled < DateTime.Now.Date && !order.DateCompleted.HasValue)
        {
            return ExchangedOrders.OutgoingMessageType.remindadminuncompleted;
        }

        return ExchangedOrders.OutgoingMessageType.Unknown;
    }

    private string GenerateMessageBody(List<Order> orders)
    {
        var body = new StringBuilder("<HTML><BODY>");

        foreach (var order in orders)
        {
            var typeofOrder = order.VendorOrder ? "Vendor" : "Customer";
            var messageKey = DetermineMessageType(order);

            body.AppendLine($"{typeofOrder} Order: {order.id} ");

            switch (messageKey)
            {
                case ExchangedOrders.OutgoingMessageType.remindadminuncompleted:
                    body.AppendLine($" was scheduled to arrive or be completed for {order.DateScheduled} but has not been marked completed.");
                    break;
                case ExchangedOrders.OutgoingMessageType.remindadminunscheduled:
                    body.AppendLine($" has failed to be ordered and/or scheduled.");
                    break;
                case ExchangedOrders.OutgoingMessageType.remindadminunordered:
                default:
                    body.AppendLine($" has not been ordered yet.");
                    break;
            }

            if (!string.IsNullOrWhiteSpace(order.Message))
            {
                body.AppendLine($" Message: {order.Message}");
            }

            body.AppendLine("<BR>");
        }

        body.AppendLine("</BODY></HTML>");
        return body.ToString();
    }
}

