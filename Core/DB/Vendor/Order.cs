using System;
using DB.Admin;

namespace DB.Vendor
{
    // used for both sides (vendor order id is filled in for 'customer')
    public class Order : Base
    {
        #region "Properties"
        [PartitionKey]
        [PrimaryKey]
        public string? id { get; set; }
        [Label("Vendor Order")]
        public bool VendorOrder { get; set; }
        [ForeignKey(typeof(Customer))]
        [Label("Customer")]
        public string? CustomerID { get; set; }
        [ForeignKey(typeof(Part))]
        [Label("Part")]
        public string? PartID { get; set; }

        [ForeignKey(typeof(Workcenter))]
        [Label("WorkCenter")]
        public string? WorkcenterID { get; set; }
        [Label("Total Ordered")]
        public int TotalAmountOrdered { get; set; }
        [Label("Date Ordered")]
        public DateTime? DateOrdered { 
            get => dateOrdered; 
            set {
                if (dateOrdered.GetValueOrDefault(DateTime.MinValue) == value.GetValueOrDefault(DateTime.MinValue)) return;
                dateOrdered = value;     
                if (value != null && _SendOrderService != null) _SendOrderService.SendToService(this); 
            } 
        }
        [Label("Date Scheduled")]
        public DateTime? DateScheduled { get; set; }
        [Label("Date Completed")]
        public DateTime? DateCompleted { 
            get => dateCompleted; 
            set {
                if (dateCompleted.GetValueOrDefault(DateTime.MinValue) == value.GetValueOrDefault(DateTime.MinValue)) return;               
                dateCompleted = value;                
                if (value != null && _AdjInventoryService != null) _AdjInventoryService.SendToService(this);
            } 
        }
        //[ReadOnly]
        public DateTime? RequiredBy;// { get; set; }

        [ReadOnly]
        [DisplayWidth(0)]
        public DateTime? DateAdminLastNotified { get; set; }

        [DisplayWidth(0)]
        public Message[] Messages { get; set; }

        [ReadOnly]
        public string Message { get; set; } 
        //    get
        //    {
        //        return MainDBCollections[typeof(Message)].Values.Cast<Message>().OrderBy(a => a.MessageDate).FirstOrDefault().MessageText;
        //    }
        //    set
        //    {
        //        AddMessage(value);
        //    }
        //}

        //[ReadOnly]
        public string? VendorPartName; // { get; internal set; }

        //[ReadOnly]
        //[Label("Customer Order ID")]
        public string? CustomerOrderID; // { get; set; }

        private DateTime? dateOrdered;
        private DateTime? dateCompleted;

     
        #endregion
    }
}
