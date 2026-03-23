using Core;
using Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace VendorTest
{
    public partial class Program
    {

        public static IDBObject DBLocation { get; set; }

        public static IConfiguration Configuration;

        public static Dictionary<String, Type> Types;
        public static List<Type> NoSelectTypes;

        public static Dictionary<Type, Dictionary<String, IBase>> MainDBCollections;

        public static IQueueService SendOrderService;
        public static IQueueService AdjInventoryService;

        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        private static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder =>
            {
                webBuilder.CaptureStartupErrors(true); // the default
                webBuilder.UseSetting("detailedErrors", "true");
                webBuilder.UseStartup<Startup>();
            });

        public void Init(IConfiguration configfromstartup)
        {
            Configuration = configfromstartup;
            //DBLocation = new FileObject(Configuration["DBLocation"]);
            DBLocation = new CosmosDB.CosmoObject(Configuration["ConnectionStrings:AzureCosmos"]);
            Types = new Dictionary<String, Type>
            {
                { typeof(DB.Admin.Configuration).FullName, typeof(DB.Admin.Configuration) },
                { typeof(DB.Admin.Recipe).FullName, typeof(DB.Admin.Recipe) },
                { typeof(DB.Admin.Workcenter).FullName, typeof(DB.Admin.Workcenter) },
                { typeof(DB.Admin.Availability).FullName, typeof(DB.Admin.Availability) },
                { typeof(DB.Vendor.Customer).FullName, typeof(DB.Vendor.Customer) },
                { typeof(DB.Vendor.Order).FullName, typeof(DB.Vendor.Order) },
                { typeof(DB.Vendor.ArchivedOrders).FullName, typeof(DB.Vendor.ArchivedOrders) },
                { typeof(DB.Vendor.Part).FullName, typeof(DB.Vendor.Part) },
                { typeof(DB.Vendor.VendorPart).FullName, typeof(DB.Vendor.VendorPart) },
                { typeof(DB.Vendor.WorkcenterPart).FullName, typeof(DB.Vendor.WorkcenterPart) },
                { typeof(DB.Vendor.Message).FullName, typeof(DB.Vendor.Message) }
            };

            NoSelectTypes = new List<Type>
            {
                typeof(DB.Admin.Availability),
                typeof(DB.Vendor.WorkcenterPart),
                typeof(DB.Vendor.VendorPart),
                typeof(DB.Vendor.Message),
                typeof(DB.Admin.Recipe)
            };
                        
            MainDBCollections = BaseDictionary.CreateDictionary(Types);
            SendOrderService = new CosmosDB.AzureQueue(Configuration["AzureWebJobsStorage"], nameof(ExchangedOrders.OutgoingMessageType.generateorder));
            AdjInventoryService = new CosmosDB.AzureQueue(Configuration["AzureWebJobsStorage"], nameof(ExchangedOrders.InternalServices.adjinventory));
        }
               
    }
}


