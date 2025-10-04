namespace WebHAPSAcc01.Models
{

    public class Supplier
    {
        public string SupID { get; set; }
        public string BusinessName { get; set; }
        public string PropietorName { get; set; }
        public string SonOF { get; set; }
        public string SupBIN { get; set; }
        public string NID { get; set; }
        public double? CreditLimit { get; set; }
        public int? CreditDays { get; set; }
        public string SupAddress { get; set; }
        public string SupContact { get; set; }
        public string TradeLicense { get; set; }
        public string SupEmail { get; set; }
        public string VATReg { get; set; }
        public string TIN { get; set; }
        public string Passport { get; set; }
        public string ControlAC { get; set; }
        public double? OpeningBal { get; set; }
        public string Sign { get; set; }
        public string SupType { get; set; }
        public string Remarks { get; set; }
    }
    public class InvtDetail
    {
        public int BrID { get; set; }
        public string VrType { get; set; }
        public int VrSL { get; set; }
        public DateTime TDate { get; set; }
        public string Ref { get; set; }
        public string ItemCode { get; set; }
        public string Unit { get; set; }
        public float Qty { get; set; } = 0;
        public float Rate { get; set; } = 0;
        public float Amount { get; set; } = 0;
        public float VAT { get; set; } = 0;
        public float AIT { get; set; } = 0;
        public float SD { get; set; } = 0;
        public float Discount { get; set; } = 0;
        public string Narration { get; set; }
        public string ItemType { get; set; }
        public string TranType { get; set; }
        public string BatchRef { get; set; }
        public DateTime? BatchRefDate { get; set; }
        public string SupID { get; set; }
        public string SupName { get; set; }
        public string SupContact { get; set; }
        public string SupAddress { get; set; }
        public float GrossDiscount { get; set; } = 0;
        public float TDS { get; set; } = 0;
        public float VDS { get; set; } = 0;
        public string Narration2 { get; set; }
        public string TranSource { get; set; }
        public string PRORef { get; set; }
        public string RTNRef { get; set; }
        public string PurType { get; set; }
    }




    public class MultiplePurchasesViewModel
    {
        public Supplier Supplier { get; set; }

        public List<InvtDetail> myVoucherDetails_PI { get; set; }
        public List<InvtMaster> myInvtItemList { get; set; }
        public List<BranchListVocher> Branch_Details { get; set; }

        public List<Supplier> Supplier_Details { get; set; }

        public List<InvtDetail> Purchases_Voucher_Details { get; set; }

        public List<BranchListVocher> myBranchList { get; set; }
        public string myReferance_PI { get; set; }

		public List<Supplier> mySupplier { get; set; }

		public InvtMaster Invt_Master { get; set; }

        public List<AccMaster> myPurchasesAcc { get; set; }

        public List<AccMaster> myCreditAcc { get; set; }

        public List<AccMaster> myTDSAcc { get; set; }
        public List<AccMaster> myVDSAcc { get; set; }
        public List<AccMaster> myAITAcc { get; set; }

        public List<AccMaster> myATAcc { get; set; }

        public List<AccMaster> myVATAcc { get; set; }
        public List<InvtMaster> Item_Details { get; set; }

		public List<Company> myCompany { get; set; }

		public List<AccMaster> myControlAcc { get; set; }

        public List<InvtDetailForReport> myVoucherDetails { get; set; }


    }

    public class InvtDetailForReport
    {
        public int BrID { get; set; }
        public string BrName { get; set; }
        public string VrType { get; set; }
        public int VrSL { get; set; }
        public DateTime TDate { get; set; }
        public string Ref { get; set; }
        public string ItemCode { get; set; }
        public string ItemName { get; set; }
        public string Unit { get; set; }
        public float Qty { get; set; } = 0;
        public float Rate { get; set; } = 0;
        public float Amount { get; set; } = 0;
        public float VAT { get; set; } = 0;
        public float TDS { get; set; } = 0;
        public float VDS { get; set; } = 0;
        public float AIT { get; set; } = 0;
        public float SD { get; set; } = 0;
        public float Discount { get; set; } = 0;
        public string Narration { get; set; }
        public string ItemType { get; set; }
        public string TranType { get; set; }
        public string BatchRef { get; set; }
        public DateTime? BatchRefDate { get; set; }
        public string SupID { get; set; }
        public string SupName { get; set; }
        public string SupContact { get; set; }
        public string SupAddress { get; set; }
        public float GrossDiscount { get; set; } = 0;
    
        public string Narration2 { get; set; }
        public string TranSource { get; set; }
        public string PRORef { get; set; }
        public string RTNRef { get; set; }
        public string PurType { get; set; }
    }


    public class MultiplePurchasesVocherReportViewModel
	{
		public List<Company> myCompany { get; set; }
		public List<InvtDetailForReport> myVoucherDetails { get; set; }



	}

}