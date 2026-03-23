using DB.Vendor;

namespace DB.Admin
{
    // WorkCenter Related -- Schedule
    public class Workcenter : Base, IBase
    {
        [PrimaryKey]
        [PartitionKey]
        public string? id { get; set; }

        public string? Name { get; set; }

        [Label("Sunday Hours")]
        public int SunWorkHours { get; set; }
        [Label("Monday Hours")]

        public int MonWorkHours { get; set; }
        [Label("Tuesday Hours")]

        public int TueWorkHours { get; set; }
        [Label("Wednesday Hours")]

        public int WedWorkHours { get; set; }
        [Label("Thursday Hours")]

        public int ThuWorkHours { get; set; }
        [Label("Friday Hours")]

        public int FriWorkHours { get; set; }
        [Label("Saturday Hours")]

        public int SatWorkHours { get; set; }

        [DisplayWidth(0)]
        public Availability[] workcenterAvailability { get; set; }

        [DisplayWidth(0)]
        public Order[] assignedOrder { get; set; }
    }

}