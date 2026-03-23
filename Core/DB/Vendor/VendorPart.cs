namespace DB.Vendor
{
    // This makes a Customer a Vendor of a Part
    public class VendorPart : Base, IBase
    {
        [PrimaryKey]
        
        public string? id { get; set; }
        [PartitionKey]
        [ForeignKey(typeof(Part))]
        [Label("Part")]
        public string? PartID { get; set; }
        [ForeignKey(typeof(Customer))]
        [Label("Vendor")]
        public string? CustomerID { get; set; }
        [Label("Vendor Part Name")]
        public string? VendorPartName { get; set; }
        [Label("Designated Vendor")]
        public bool DesignatedInd { get; set; }
        [Label("Lead in Days")]
        public int LeadDays { get; set; }
        [Label("Buffer in Days")]
        public int BufferDays { get; set; }
        [Label("Parts Per Case")]
        public int PartsPerCase { get; set; }   
        //void IBase.PopulateDerivedFields(IDBObject DBLoc, ref Dictionary<Type, Dictionary<String,IBase> >MainDB)
        //{
        //    if (MainDB == null || PartID == null) return;
        //    if (!MainDB[typeof(Part)].ContainsKey(PartID)) return;
        //    Part objpart = (Part)MainDB[typeof(Part)][PartID];
        //    objpart.PopulateDerivedFields(DBLoc, ref MainDB);
        //    InStock = objpart.InStock;
        //    PullQuantity = objpart.PullQuantity;
        //    DateRequiredBy = objpart.DateRequiredBy;
        //}
    }
}
