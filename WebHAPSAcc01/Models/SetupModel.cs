using System.ComponentModel.DataAnnotations;

namespace WebHAPSAcc01.Models
{

	public class MenuItem
	{
		public int Id { get; set; }
		[Required]
		public String ItemName { get; set; }
		[Required]
		public int PrId { get; set; }
		public String GrType { get; set; }
		public String Pages { get; set; }
		public String Controller { get; set; }
		public String UserName { get; set; }



	}

    public class ApprovalTask
    {

        public string StageName { get; set; }
        public string Stages { get; set; }

    }

    public class RepeatTask
    {
        public DateTime? TDate { get; set; }   
        public string ItemName { get; set; } 
        public int? PrId { get; set; }        
        public string GRType { get; set; }     
        public string Pages { get; set; }      
        public string Controller { get; set; } 
        public string UserName { get; set; }
        public string UserLevel { get; set; }
    }


    public class Business
    {
		public int BusID { get; set; }
		[Required]
		public String BusName { get; set; }
		[Required]
		public String BusAddress { get; set; }
		public String BusType { get; set; }


	}

    public class Company
    {
        public int ComID { get; set; }
        [Required]
        public String ComName { get; set; }
        [Required]
        public String Address1 { get; set; }
        public String Address2 { get; set; }
        public String Country { get; set; }
        public String Tel { get; set; }
        public String Fax { get; set; }
        public String EmailID { get; set; }
        public DateTime OpBalDate { get; set; }
        public DateTime OpDate { get; set; }
        public DateTime ClDate { get; set; }
        public String Reg { get; set; }
        public String UserName { get; set; }
        public String DBType { get; set; }
        public String BinNo { get; set; }
        public String VATReg { get; set; }
        public String AreaCode { get; set; }
        public String OwnerType { get; set; }
        public String EcoActivity { get; set; }
        public String ReturnType { get; set; }
        public String AnyActivity { get; set; }
        public DateTime SubDate { get; set; }
        public String GetRefund { get; set; }
        public String SigName { get; set; }
        public String Desg { get; set; }
        public String Mobile { get; set; }
        public String NID { get; set; }
        public String Email { get; set; }

    }

    public class Branch
    {
        public int BrID { get; set; }
        [Required]
        public int BusID { get; set; }
        [Required]
        public String BrName { get; set; }
        [Required]
        public String BrAddress { get; set; }
        public String BrContact { get; set; }


    }

	public class BranchList
	{
		public int BrID { get; set; }
		[Required]
		public int BusID { get; set; }
		[Required]
		public String BrName { get; set; }
		[Required]
		public String BrAddress { get; set; }
		public String BrContact { get; set; }
		public String BusName { get; set; }

	}


    public class BranchEdit
    {
        public int BrID { get; set; }
        [Required]
        public int BusID { get; set; }
        [Required]
        public String BrName { get; set; }
        [Required]
        public String BrAddress { get; set; }
        public String BrContact { get; set; }

        public String BusName { get; set; }
    }
    public class MultipleBranchViewModel
	{
        public List<Business> myBusiness{ get; set; }
        public BranchEdit BranchEdit { get; set; }
    }

  

}
