using System.ComponentModel.DataAnnotations;

namespace WebHAPSAcc01.Models
{

    public class InvtMaster
    {
        public int Id { get; set; }
        [Required]
        public String ItemCode { get; set; }
        [Required]
        public String ItemName { get; set; }
        public int? PrId { get; set; }
        public List<InvtMaster> Children { get; set; } = new List<InvtMaster>();
        public String GStatus { get; set; }
        public int TypeID { get; set; }
        public String ChGroup { get; set; }
        public String Unit { get; set; }
        public String ItemDes { get; set; }
        public String BinNo { get; set; }
        public int MinLevel { get; set; }
        public int MaxLevel { get; set; }
        public int ROLevel { get; set; }
        public int SDPer { get; set; }
        public int AITper { get; set; }
        public int VATPer { get; set; }
        public String BarCode { get; set; }


    }

    public class MultipleInvtViewModel
    {
        public List<InvtMaster> myInvtMaster{ get; set; }

        public List<InvtMaster> myTreeNode { get; set; }

        public InvtMaster InvtMaster { get; set; }

		public List<InvtMaster> myInvtGroupByID { get; set; }

	}

}
