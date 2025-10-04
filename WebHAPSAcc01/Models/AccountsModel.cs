using Microsoft.EntityFrameworkCore.Internal;
using System.ComponentModel.DataAnnotations;

namespace WebHAPSAcc01.Models
{




    public class AccConfig
    {
        public int Id { get; set; }
        public String ModuleName { get; set; }
      



    }

    public class AccType
    {
        public int TypeID { get; set; }
        [Required]
        public String TypeHead { get; set; }
        [Required]
        public String BSheetType { get; set; }
        public String PLType { get; set; }
        public String CashFlowType { get; set; }
        public String TBalanceType { get; set; }
        public String PLProfit { get; set; }
       


    }

    public class AccMaster
    {
        public int Id { get; set; }
        [Required]
        public String AHead { get; set; }
        [Required]
        public int? PrId { get; set; }
        public List<AccMaster> Children { get; set; } = new List<AccMaster>();
        public String GStatus { get; set; }
        public int TypeID { get; set; }
        public String ChGroup { get; set; }
        public String PRGroup { get; set; }
        public int AccLock { get; set; }
        public String ControlAC { get; set; }
        public String CostCenter { get; set; }
        public String AccConfig { get; set; }
        public int VATInput { get; set; }
        public String StdGroup { get; set; }
        public double OpBal { get; set; }
        public double Debit { get; set; }
        public double Credit { get; set; }


    }

    public class AccDetails
    {
        public int BrID{ get; set; }
        [Required]
        public String BrName { get; set; }
        public String VrType { get; set; }
        [Required]
        public int VrSL { get; set; }
        public String Ref { get; set; }
        public DateTime TDate { get; set; }
        public String AHead { get; set; }
        public String OpositeHead { get; set; }
        public float Amount { get; set; }
        public String ChNo { get; set; }
        public DateTime ChDate { get; set; }
        public String BName { get; set; }
        public String Narration { get; set; }
        public String Narration2 { get; set; }
        public String BRMatch { get; set; }
        public String BRMonth { get; set; }
        public String SubID { get; set; }
        public String SubHead { get; set; }

    }



    

    public class BranchListVocher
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



    public class AccGroup
    {
        public int Id { get; set; }
        [Required]
        public String AHead { get; set; }
        [Required]
        public String ChGroup { get; set; }
        public int TypeId { get; set; }
        public String TypeHead { get; set; }
		public String ControlAC { get; set; }
		public String AccConfig { get; set; }


	}

    public class MultipleAccViewModel
    {

        public List<AccType> myAccLTypeList { get; set; }
     
        public List<AccMaster> myAccMasterList { get; set; }

        public List<AccMaster> myTreeNode { get; set; }

        public AccMaster AccMaster { get; set; }


		public List<AccGroup> myAccGroupById { get; set; }

		public List<Company> myCompany { get; set; }

        public List<AccConfig> myAccConfig { get; set; }

    }


    public class MultipleVocherViewModel
    {
        public List<BranchListVocher> myBranchList { get; set; }
        public List<AccMaster> myAccHeadList { get; set; }
        public AccDetails AccDetails { get; set; }
        public string myReferance_br { get; set; }
        public string myReferance_cr { get; set; }
        public string myReferance_bp { get; set; }
        public string myReferance_cp { get; set; }
        public string myReferance_bt { get; set; }
        public string myReferance_cd { get; set; }
        public string myReferance_cw { get; set; }
        public string myReferance_jv { get; set; }
        public List<AccDetails> myVoucherDetails { get; set; }
        public List<AccMaster> myBankAccounts { get; set; }
        public List<AccMaster> myCashBankAccounts { get; set; }

    }

    public class MultipleVocherListViewModel
    {
        public List<Company> myCompany { get; set; }
		public List<AccDetails> myAccDetails { get; set; }


	}



    public class MultipleVocherReportViewModel
    {
        public List<Company> myCompany { get; set; }
        public List<AccDetails> myAccDetails { get; set; }

        public List<AccDetails> myTotalAmount { get; set; }

      
    }


	public class MultipleJournalReportViewModel
	{
		public List<Company> myCompany { get; set; }
		public List<AccDetails> myAccDetails { get; set; }

        public List<BranchListVocher> myBranchList { get; set; }

        public List<AccMaster> myAccMaster { get; set; }

		public decimal myOpeningBalance { get; set; }
		public List<AccMaster> myTreeNode { get; set; }

        public List<TrialBalAccOnly> myTBAccOnlyAssets { get; set; }

		public List<TrialBalAccOnly> myTBAccOnlyLiabilities { get; set; }
		public List<TrialBalAccOnly> myTBAccOnlyIncome { get; set; }
		public List<TrialBalAccOnly> myTBAccOnlyExpenses { get; set; }
	}


    public class TrialBalAccOnly
    {
        public int Id { get; set; }
        [Required]
        public String AHead { get; set; }
        [Required]
        public int PrId { get; set; }
        public String GStatus { get; set; }
        
        public double OpBal { get; set; }
        public double Debit { get; set; }
        public double Credit { get; set; }

        public String TBalanceType { get; set; }


    }



}
