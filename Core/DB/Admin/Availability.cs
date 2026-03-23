using System;
namespace DB.Admin
{
    // WorkCenter Related -- Schedule Exception
    public class Availability : Base, IBase
    {
        [PartitionKey]
        [PrimaryKey]
        public string? id { get; set; }

        //[PartitionKey]
        //[ForeignKey(typeof(Workcenter))]
        //public string? WorkcenterID { get; set; }

        public DateTime ExceptionDate { get; set; }
        public decimal HoursAvailable { get; set; }
    }
}