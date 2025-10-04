






////function UpdateRow() {

////    var index = document.getElementById("myRowIndex").value;

////    //alert (index);

////    document.getElementsByName("accHead[]")[index].value = document.getElementById("My_accHead").value;
////    document.getElementsByName("accDebit[]")[index].value = document.getElementById("My_accDebit").value;
////    document.getElementsByName("accCredit[]")[index].value = document.getElementById("My_accCredit").value;
////    document.getElementsByName("accRemarks[]")[index].value = document.getElementById("My_accRemarks").value;

////    document.getElementsByName("accChNo[]")[index].value = document.getElementById("My_accChNo").value;
////    document.getElementsByName("accChDate[]")[index].value = document.getElementById("My_accChDate").value;
////    document.getElementsByName("accBank[]")[index].value = document.getElementById("My_accBank").value;


////    document.getElementsByName("accHead[]")[index].style.backgroundColor = "#E8E8E8";
////    document.getElementsByName("accDebit[]")[index].style.backgroundColor = "#E8E8E8";
////    document.getElementsByName("accCredit[]")[index].style.backgroundColor = "#E8E8E8";
////    document.getElementsByName("accRemarks[]")[index].style.backgroundColor = "#E8E8E8";
////    document.getElementsByName("accChNo[]")[index].style.backgroundColor = "#E8E8E8";
////    document.getElementsByName("accChDate[]")[index].style.backgroundColor = "#E8E8E8";
////    document.getElementsByName("accBank[]")[index].style.backgroundColor = "#E8E8E8";


////    document.getElementById("myRowIndex").value = -1;

////}







function focusInput() {

    document.getElementById("My_accHead").focus();
    //document.getElementById("My_accDebit").value = 0;
    //document.getElementById("My_accCredit").value = 0;
}

function makeReverseValue() {

    if ($('#My_accDebit').val() > 0) {
        $('#My_accCredit').val($('#t_Debit').val());
        $('#My_accDebit').val(0);
    }

} 


function makeZeroCredit() {
    //alert('working');
    if ($('#My_accDebit').val() > 0) {
        $('#My_accCredit').val(0);
    }

    if ($('#My_accDebit').val() == "") {
        $('#My_accDebit').val(0);
    }


}

function makeZeroDebit() {

    if ($('#My_accCredit').val() > 0) {
        $('#My_accDebit').val(0);
    }

    if ($('#My_accCredit').val() == "") {
        $('#My_accCredit').val(0);
    }

}


function getTotalDebit() {

    var sum = 0;
    var amts = document.getElementsByName("accDebit[]");

    for (let index = 0; index < amts.length; index++) {

        var t_dr = amts[index].value;

        sum = + (sum) + +(t_dr);

        //alert(sum);

    }

    document.getElementById("t_Debit").value = sum;
    document.getElementById("out_of_bal").value = sum - document.getElementById("t_Credit").value;

}


function getTotalCredit() {

    var sum = 0;
    var amts = document.getElementsByName("accCredit[]");

    for (let index = 0; index < amts.length; index++) {

        var t_dr = amts[index].value;

        sum = + (sum) + +(t_dr);

        //alert(sum);

    }

    document.getElementById("t_Credit").value = sum;
    document.getElementById("out_of_bal").value = sum - document.getElementById("t_Debit").value;

}






