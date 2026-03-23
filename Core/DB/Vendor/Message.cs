using DB.Vendor;
using System;
using System.Collections.Generic;
using System.Text;

namespace DB.Vendor
{
    public class Message: Base
    {
        #region "Properties"
        [PartitionKey]
        [PrimaryKey]
        public string? id { get; set; }      
        public string? MessageText { get; set; }
        public DateTime MessageDate { get; set; }

        #endregion
    }
}
