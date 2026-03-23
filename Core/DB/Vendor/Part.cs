using DB.Admin;
using Interfaces;
using System.Text.Json.Serialization;

namespace DB.Vendor
{
    public class Part : Base, IBase
    {
        // Used for both Customer and Vendor
        [PartitionKey]
        [PrimaryKey]
        public string? id { get; set; }
        public string? Name { get; set; } // Used in placing Orders (VendorPartName) AND Receiving Orders (CustomerPartName)
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public decimal Cost { get; set; }
        public int InStock { get; set; }

        #region "Derived Properties"
        [ReadOnly]
        public int OrderedAmt { get; set; }
        [ReadOnly]
        [Label("Avg Daily")]
        public int Daily { get; set; }
        [ReadOnly]
        public int Last15Days { get; set; }

        [ReadOnly]
        [Label("Days Inventory")]
        public int DaysLeft { get; set; }

        [ReadOnly]
        [Label("Pull Quantity")]
        public int PullQuantity { get; private set; }
        [ReadOnly]
        [Label("Pull Required By")]
        #endregion

        public System.DateTime? DateRequiredBy { get; private set; }

        [DisplayWidth(0)]
        public VendorPart[] AssignedVendorPart { get; set; }

        [DisplayWidth(0)]
        public WorkcenterPart[] AssignedWorkCenters { get; set; }

        [DisplayWidth(0)]
        public Recipe[] PartRecipe { get; set; }

        public bool Populated = false;

        [DisplayWidth(0)]
        public Order[] PartsOnOrder { get; set; }

        [DisplayWidth(0)]
        public Order[] ScheduledParts { get; set; }


        //void IBase.PopulateDerivedFields(IDBObject DBLocation, ref Dictionary<Type, Dictionary<String, IBase>> MainDB)
        //{
        //    CalculateFields(DBLocation, ref MainDB);
        //}

        public void CalculateFields(ref Dictionary<String, IBase> Parts)
        {
            if (Parts == null) return;
            double NumberOfDaysForEstimation = 0;
            double MaxNumberOfDaysForEstimation = 15;
            
            OrderedAmt = 0;
            foreach (Order OrderedPart in PartsOnOrder.Where(a => a.VendorOrder == true && a.DateOrdered.HasValue && !a.DateScheduled.HasValue && !a.DateCompleted.HasValue))
                OrderedAmt += OrderedPart.TotalAmountOrdered;

            var AssignedVendorP = AssignedVendorPart.FirstOrDefault(a => a.PartID == id && a.DesignatedInd == true);
            if (AssignedVendorP == null) return;

            if (!Populated) 
            {
                foreach (Order objOrder in ScheduledParts.Where(a => a.VendorOrder == false && a.DateScheduled.HasValue))
                {
                    NumberOfDaysForEstimation++;
                    Last15Days += objOrder.TotalAmountOrdered;                   
                    foreach (Recipe objAssociatedPart in PartRecipe)
                    {
                        if (objAssociatedPart.PartID == null) continue;
                        Part objPart = (Part)Parts[objAssociatedPart.PartID];
                        objPart.Last15Days += objOrder.TotalAmountOrdered * objAssociatedPart.NumberOfParts;
                    }
                    if (NumberOfDaysForEstimation >= MaxNumberOfDaysForEstimation) break;
                }
            }

            if (NumberOfDaysForEstimation == 0) return;
            Daily = (int)(Last15Days / NumberOfDaysForEstimation);
            if (Daily > 0 && InStock > 0)
                DaysLeft = InStock / Daily;

            PullQuantity = (int)Math.Ceiling((double)(Daily * AssignedVendorP.LeadDays / AssignedVendorP.PartsPerCase)) * AssignedVendorP.PartsPerCase;
            DateRequiredBy = DateTime.Now.AddDays(DaysLeft - AssignedVendorP.BufferDays).Date;
            AssignedVendorPart = new[] { AssignedVendorP };
            Populated = true;
        }   
        
    }
}