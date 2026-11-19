using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebHAPSAcc01.Models
{



   
    public class SalesOrderPageModel
    {

        // For dropdown lists
        public List<BranchModel> Branches { get; set; } = new();
        public List<ProductModel> Product { get; set; } = new();
      
        public List<AreaZoneModel> areaZoneRef { get; set; } = new();

		public List<TransportModel> Transport { get; set; } = new();

		// For Creating SO
		public string myReferance_SO { get; set; }
        public List<SalesOrderCreateModel> Items { get; set; } = new List<SalesOrderCreateModel>();

      
        // For Editing SO

        public String myProductEdit { get; set; }
        public List<SalesOrderCreateModel> mySOVoucherDetails { get; set; }

    }


    public class RepOrderStatusPageModel
    {

        public List<SalesOrderStageModel> mySalesOrderStages { get; set; }

        public List<Company> myCompany { get; set; }

        public List<CustomerProductModel> myCustomerProduct { get; set; }

        public List<SalesPersonModel> mySalesPerson { get; set; }
        public List<PaymentDetail> myPayDetails { get; set; }

    }
    public class PaymentDetail
    {
        [StringLength(50)]
        public string? PayMode { get; set; }

        public DateTime? PayDate { get; set; }

        public double? PayAmount { get; set; } = 0;
    }

    public class CustomerProductModel
    {

        public string? CustID { get; set; }

        public string? ProductName { get; set; }

      

    }

    public class SalesPersonModel
    {

       
        public string? SrName { get; set; }

    }



    public class SalesOrderModel
    {
        // For Data Entry Purpose
        // public int BrID { get; set; }
        //public String BrName { get; set; }
        //public String ProductName { get; set; }

        public string myReferance_SO { get; set; }

        public string myRefFieldColl { get; set; }

        public string myRefTourExp { get; set; }

        public int myTourIssueNo { get; set; }

        public double myTourIDExpenses { get; set; }


        // For dropdown lists
        public List<BranchModel> Branches { get; set; } = new();
        public List<ProductModel> Product { get; set; } = new();
        public List<ControlAccModel> ControlAcc { get; set; } = new();

        public List<AreaZoneModel> areaZoneRef { get; set; } = new();

        public List<CashBankModel> cashBank{ get; set; } = new();

        public List<BussinessIDModel> bussiID { get; set; } = new();

        public List<TourAllowance> dailyAllowance { get; set; } = new();

        // For Creating SO
        public List<InvtMaster> myInvtItemList { get; set; }
        public InvtMaster InvtMaster { get; set; }
        public List<SalesOrderCreateModel> Items { get; set; } = new List<SalesOrderCreateModel>();


        // For Editing SO
        public List<SalesOrderVoucherModel> mySOVoucher { get; set; }
		public List<SalesOrderCreateModel> mySOVoucherDetails { get; set; }
        public List<FieldCollectionModel> myFCVoucherDetails { get; set; }

        public String myProductEdit { get; set; }

        public List<ProductEditModel> ProductEdit { get; set; }


        // For Reporting

        public List<Company> myCompany { get; set; }
      
        public List<SalesDetailForReport> myVoucherDetails { get; set; }
		public List<SalesOrderStageModel> mySalesOrderStages { get; set; }
        public List<FieldCollectionModel> myFieldCollVoucher { get; set; }

        public List<CustomerLedger> myCustomerLedger { get; set; }
        public List<CustomerPosition> myCustomerPosition { get; set; }

        public List<BussinessIDModel> myLineOfBusiness { get; set; }

        public List<TourExpense> myTourExpVoucher{ get; set; }

        public List<InventoryReport> myInventoryReport { get; set; }
       
       
    }



    public class InventoryReportViewModel
    {
        public List<Company> myCompany { get; set; }
        public List<string> BranchList { get; set; }
        public List<InventoryPivotViewModel> PivotInventory { get; set; }
        
        // NEW
        public Dictionary<string, decimal> ColumnTotals { get; set; }

        public decimal GrandTotal => ColumnTotals?.Values.Sum() ?? 0;
    }

    public class InventoryPivotViewModel
    {
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string ChGroup { get; set; }

        public Dictionary<string, decimal> BranchQty { get; set; } = new Dictionary<string, decimal>();

        public decimal Total => BranchQty.Values.Sum();
    }

  

    public class InventoryReport
    {

        public string? ItemCode { get; set; }

        public string? ItemName { get; set; }

        public string? ProductName { get; set; }

        public string? ChGroup { get; set; }

        public decimal Qty { get; set; }

        public string? Branch { get; set; }
    }


    public class TourAllowance
    {
       
        public string? AllType { get; set; }

        public string? UserLevel { get; set; }

        public double Allowances { get; set; } = 0;
        public double DA { get; set; } = 0;
    }

    public class TourExpensesLog
    {
        internal List<TourExpensesLog> myTourStagesList;

        public List<Company> myCompany { get; set; }
        public string? Ref { get; set; }

        public int IssNo { get; set; }

        public string? UserName { get; set; }

        public decimal Amount { get; set; }

        public string? Stages { get; set; }

        public string? Status { get; set; }

        public string? Answer { get; set; }

        public string? Remarks { get; set; }

        public DateTime? CreatedAt { get; set; }
    }

    public class TourStages
    {
        internal List<TourStages> myTourStagesList;
        public List<Company> myCompany { get; set; }

        [StringLength(50)]
        public string? Ref { get; set; }

        public DateTime TDate { get; set; }

        [StringLength(50)]
        public string? Originator { get; set; }

        [StringLength(50)]
        public string? FullName { get; set; }

        public int? IssNo { get; set; }

        [StringLength(50)]
        public string? IssTo { get; set; }

        [Required]
        [Column(TypeName = "float")]
        public double Amount { get; set; } = 0;

        [StringLength(50)]
        public string? Answar { get; set; }

        [StringLength(50)]
        public string? Notes { get; set; }

        [StringLength(6)]
        public string? Status { get; set; }
    }


    public class TourExpense
    {
        internal List<TourExpense> myTourExplList;

        internal List<TourExpense> myTourVrSL;

       

        public string? TourPerson { get; set; }

        public string? UserName{ get; set; }

        public string? ExpType { get; set; }

        public int VrSL { get; set; } = 0;

        public string? Ref { get; set; }


        public DateTime TDate { get; set; }

        public string? ModeType { get; set; }

        public string? Description { get; set; }

        public DateTime? FrmDate { get; set; }

        public DateTime? ToDate { get; set; }

        public int NoDays { get; set; } = 0;

        public double Rate { get; set; } = 0;

        public double Amount { get; set; } = 0;

        public string? Narrations { get; set; }

        public string? Stages { get; set; }
        public string? Status { get; set; }

        public string? Answer { get; set; }
        public string? Remarks { get; set; }
        public string? VchMode { get; set; }

        public string? ImgName { get; set; }
        public DateTime? CreatedAt { get; set; }

        public int? ExpID { get; set; } = 0;
        public string? ExpDetails { get; set; }
        public int? BusID { get; set; } = 0;
        public string? BusName { get; set; }

        public int? ControlAccID { get; set; } = 0;
        public string? ControlAcc { get; set; }
        public string? NewDLR { get; set; }
        public string? NewDLRAddress { get; set; }

    }


    public class CustomerLedger
    {
        public DateTime TDate { get; set; }

        public string Ref { get; set; } = string.Empty;

        public string ItemCode { get; set; } = string.Empty;

        public string ItemName { get; set; } = string.Empty;

        public decimal Qty { get; set; }

        public decimal Rate { get; set; }

        public decimal Discount { get; set; }

        public decimal Amount { get; set; }

        public decimal VAT { get; set; }

        public decimal GrossDiscount { get; set; }

        public string? Narration { get; set; }

        public string ControlAcc { get; set; } = string.Empty;

        public string CustID { get; set; } = string.Empty;

        public string CustName { get; set; } = string.Empty;
    }



    public class BussinessIDModel
    {
        public int Bus_ID { get; set; }

        public  string Bus_Name { get; set; }

    }


    public class CustomerPosition
    {

        public int Bus_ID { get; set; }
        public string Bus_Name { get; set; }
        public string SalesPerson { get; set; }
        public string SPDesignation { get; set; }
        public string ZoneName { get; set; }
        public string ControlAcc { get; set; }
        public string CustID { get; set; }
        public string CustName { get; set; }

        public float Qty { get; set; } = 0;
        public float Opening { get; set; } = 0;
        public float Sales { get; set; } = 0;
        public float Coll { get; set; } = 0;
        public float YTD { get; set; } = 0;

    }

    public class CashBankModel
    {

        public string CashBank { get; set; }
       


    }


    public class FieldCollectionModel
    {
        internal List<FieldCollectionModel> myFieldCollList;

        [Key]
        [StringLength(50)]
        public string Ref { get; set; }

        public DateTime TDate { get; set; }

        [StringLength(50)]
        public string SrName { get; set; }

        [StringLength(50)]
        public string ControlAcc { get; set; }

        [StringLength(50)]
        public string CustID { get; set; }

        [StringLength(5)]
        public string CashBank { get; set; }

        [Required]
        [Column(TypeName = "float")]
        public double Amount { get; set; } = 0;

        [StringLength(150)]
        public string ImgName { get; set; }

        [StringLength(50)]

        public string ChNo { get; set; }
        public string Status { get; set; }
        public string Remarks { get; set; }

        public string Notes { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }


    public class SalesOrderStageModel
	{
        [Key]
        public int Id { get; set; }

		public string Ref { get; set; } 


		public string Originator { get; set; }


		public string FullName { get; set; }



		public int IssNo { get; set; }


		public string IssTo { get; set; }


        public decimal Amount { get; set; }


		public string Answar { get; set; }


		public string Notes { get; set; }

		public string Status { get; set; }

        public DateTime CreateAt { get; set; } = DateTime.Now;
    }

	public class ProductEditModel
    {

        public string ItemCode { get; set; }
        public string ItemTrace { get; set; }
        public string ItemName { get; set; }
        public int Qty { get; set; }
        public decimal Rate { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalDiscount { get; set; }
        public decimal Amount { get; set; }


    }


    public class SalesOrderVoucherModel
    {

        public String Ref { get; set; }

        public DateTime TDate { get; set; }
        public String Customer { get; set; }
        public float Amount { get; set; }
		public String Status { get; set; }

		public String Answar { get; set; }
		public String Notes { get; set; }


	}


    public class BranchModel
    {
        public int BrID { get; set; }

        public String BrName { get; set; } = "";
        
        public String BrAddress { get; set; }
        public String BrContact { get; set; }


    }

	public class TransportModel
	{
		public int TrnID { get; set; }

		public String TrnName { get; set; } = "";

		public String TrnAddress { get; set; }
		public String TrnContact { get; set; }


	}

	public class ProductModel
    {
        public int Bus_ID { get; set; }

        public String ProductName { get; set; }

        public String InvType { get; set; }


    }


    public class ControlAccModel
    {
        public String AHead{ get; set; } = "";

        public String ControlAC { get; set; } = "";


    }

    public class CustomerInfoModel
    {
        public String CustID { get; set; } = "";

        public String BusinessName { get; set; } = "";

        public String CustContact { get; set; } = "";

        public String CustAddress { get; set; } = "";

        public String ControlAC { get; set; } = "";



    }


    public class SchemeModel
    {
        public String ProductName { get; set; } = "";

        public String SchemeName { get; set; } = "";


    }


    public class ProductSchemeModel
    {
        public string ProductName { get; set; }

        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public decimal Qty { get; set; }
        public decimal Rate { get; set; }
        public decimal Discount { get; set; }
        public decimal Amount { get; set; }
    }


 
    public class AreaZoneModel
    {
        public String AreaRef { get; set; } = "";


    }


    public class SalesOrderCreateModel
    {
        // INT NULL
        public int ComID { get; set; }
        public int IssNo { get; set; }
        public int? BrID { get; set; }
        public string BrName { get; set; }
        public int VrSL { get; set; }

        // NVARCHAR
        [MaxLength(50)]
        public string? VrType { get; set; }

        // DATETIME NULL
        [Column(TypeName = "datetime")]
        public DateTime TDate { get; set; }

        public string RefEdit { get; set; }

        [MaxLength(50)]
        public string? Ref { get; set; }

        [MaxLength(50)]
        public string? ItemCode { get; set; }

        [MaxLength(50)]
        public string? ItemName { get; set; }

        // FLOAT NOT NULL (use double in .NET)
        [Column(TypeName = "float")]
        public double Qty { get; set; } = 0d;

        [Column(TypeName = "float")]
        public double Rate { get; set; } = 0d;

        [Column(TypeName = "float")]
        public double Discount { get; set; } = 0d;

        [Column(TypeName = "float")]
        public double Amount { get; set; } = 0d;

        public double TotalAmount { get; set; }

        [MaxLength(200)]
        public string? RemarksDO { get; set; }

        [MaxLength(200)]
        public string? RemarksApp { get; set; }

        [MaxLength(10)]
        public string? StatusDO { get; set; }

        [MaxLength(5)]
        public string? ActiveMode { get; set; }

        [MaxLength(50)]
        public string? StatusDC { get; set; }

        [MaxLength(50)]
        public string? RefDO { get; set; }

        [MaxLength(200)]
        public string? RemarksDC { get; set; }

        [MaxLength(50)]
        public string? CustID { get; set; }

        [MaxLength(50)]
        public string? Destination { get; set; }

        [MaxLength(50)]
        public string? ContactNo { get; set; }

        [MaxLength(50)]
        public string? VechileNo { get; set; }

        [MaxLength(50)]
        public string? SrID { get; set; }

        public decimal GrossDiscount { get; set; }

        [MaxLength(50)]
        public string? PayMode { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime PayDate { get; set; }

        [Column(TypeName = "float")]
        public double PayAmount { get; set; } = 0d;

        public string? BusinessName { get; set; }
        public string? ControlAC { get; set; }

    }











































    public class SalesDetails
    {
        public int? BrID { get; set; }
        public string VrType { get; set; }
        public int? VrSL { get; set; }
        public DateTime TDate { get; set; }
        public string Ref { get; set; }
        public string ItemCode { get; set; }
        public float? Qty { get; set; } = 0;
        public float Rate { get; set; } = 0;
        public float Discount { get; set; } = 0;
        public float Amount { get; set; } = 0;
        public float COGS { get; set; } = 0;
        public string Narration { get; set; }
        public string ItemType { get; set; }
        public string TranType { get; set; }
        public string BatchRef { get; set; }
        public DateTime? BatchRefDate { get; set; }
        public string CustID { get; set; }
        public string CustName { get; set; }
        public string CustContact { get; set; }
        public string CustAddress { get; set; }
        public float GrossDiscount { get; set; } = 0;
        public int SDPer { get; set; } = 0;
        public float SD { get; set; } = 0;
        public float AIT { get; set; } = 0;
        public int VATPer { get; set; } = 0;
        public float VAT { get; set; } = 0;
        public string Narration2 { get; set; }
        public string TranSource { get; set; }
        public string RTNRef { get; set; }
        public int? SrID { get; set; }
        public string SalesType { get; set; }
        public string UserName { get; set; }
        public string Designation { get; set; }
        public float PaidAmount { get; set; } = 0;
        public float ChangeAmount { get; set; } = 0;
        public string Destination { get; set; }
        public string VechileNo { get; set; }
        public string Currency { get; set; }
        public string Unit2 { get; set; }
    }



















    public class AreaZone
    {
        public int ZnID { get; set; }
        [Required]
        public String Zone { get; set; }
        public String AreaCovered { get; set; }
        public String Remarks { get; set; }
       

    }


    public class TranLog
    {
        public String IDRef { get; set; }
        public String Details { get; set; }
        public int UsID { get; set; }
        public String TableName { get; set; }
        public DateTime ActionDate { get; set; }
        public String ActionType { get; set; }


    }


    public class Customer
    {
        public string CustID { get; set; }
        public string BusinessName { get; set; }
        public string PropietorName { get; set; }
        public string SonOF { get; set; }
        public string CustBIN { get; set; }
        public string NID { get; set; }
        public float? CreditLimit { get; set; }
        public int? CreditDays { get; set; }
        public string CustAddress { get; set; }
        public string CustContact { get; set; }
        public string CustEmail { get; set; }
        public string TradeLicense { get; set; }
        public string VATReg { get; set; }
        public string TIN { get; set; }
        public string Passport { get; set; }
        public string GuarName { get; set; }
        public string GuarAddress { get; set; }
        public string GuarCell { get; set; }
        public string GuarRelation { get; set; }
        public string CustType { get; set; }
        public string ControlAC { get; set; }
        public float? OpeningBal { get; set; }
        public string Sign { get; set; } 
        public string SalesRep { get; set; }
        public int? BusID { get; set; }
        public int? ZnID { get; set; }
        public string Remarks { get; set; }
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }



    public class SalesType
    {
        public int Id { get; set; }
        public string SType { get; set; }
    }

    public class MultipleSalesViewModel
    {
        public List<AreaZone> myAreaAll { get; set; }
        public List<AreaZone> myAreaByID { get; set; }

        public AreaZone AreaZone { get; set; }

        public Customer Customer { get; set; }

        public List<SalesDetails> myVoucherDetails_SI { get; set; }

        public string myReferance_SI { get; set; }

        public List<Customer> myCustomer { get; set; }

        public List<Business> myBusiness { get; set; }


        public List<InvtMaster> myInvtItemList { get; set; }

        public InvtMaster InvtMaster { get; set; }

    

		public List<Company> myCompany { get; set; }

        public List<SalesDetailForReport> myVoucherDetails { get; set; }

        public List<SalesType> mySalesType { get; set; }

    }


	



	public class SalesDetailForReport
    {
        public int BrID { get; set; }
        public string BrName { get; set; }
        public string VrType { get; set; }
        public int VrSL { get; set; }
        public DateTime? TDate { get; set; }
        public string Ref { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string Unit { get; set; }
        public decimal Qty { get; set; }
        public decimal Rate { get; set; }
        public decimal Discount { get; set; }
        public decimal Amount { get; set; }
        public string Narration { get; set; }

        public string CustID { get; set; }

        public string ControlAC { get; set; }
        public string CustName { get; set; }
        public string CustContact { get; set; }
        public string CustAddress { get; set; }
        public string CustBIN { get; set; }
        public double? GrossDiscount { get; set; }

        public decimal VAT { get; set; }
        public string TranSource { get; set; }
        public string RTNRef { get; set; }
        public int SrID { get; set; }
        public string UserName { get; set; }
        public string Designation { get; set; }
        public string VechileNo { get; set; }
        public string Destination { get; set; }
        public string Currency { get; set; }
        public string RemarksDC { get; set; }
        public string SORef { get; set; }
    }

    public class MultipleSalesVocherReportViewModel
    {
        public List<Company> myCompany { get; set; }
        public List<SalesDetailForReport> myVoucherDetails { get; set; }



    }


}
