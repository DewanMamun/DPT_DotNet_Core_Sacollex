


function printdiv(elem) {
	var header_str = '<html><head><title>' + document.title + '</title></head><body>';
	var footer_str = '</body></html>';
	var new_str = document.getElementById(elem).innerHTML;
	var old_str = document.body.innerHTML;
	document.body.innerHTML = header_str + new_str + footer_str;
	window.print();
	document.body.innerHTML = old_str;
	return false;
}


function exportTableToExcel(tableID, filename = '') {
	var downloadLink;
	var dataType = 'application/vnd.ms-excel';
	var tableSelect = document.getElementById(tableID);
	var tableHTML = tableSelect.outerHTML.replace(/ /g, '%20');

	// Specify file name
	filename = filename ? filename + '.xls' : 'excel_data.xls';

	// Create download link element
	downloadLink = document.createElement("a");

	document.body.appendChild(downloadLink);

	if (navigator.msSaveOrOpenBlob) {
		var blob = new Blob(['\ufeff', tableHTML], {
			type: dataType
		});
		navigator.msSaveOrOpenBlob(blob, filename);
	} else {
		// Create a link to the file
		downloadLink.href = 'data:' + dataType + ', ' + tableHTML;

		// Setting the file name
		downloadLink.download = filename;

		//triggering the function
		downloadLink.click();
	}

}


$(document).ready(function () {
	$("#btnCopy").on("click",
		function (e) {
			copyTable("example4", e);
		});

});

function copyTable(el, e) {
	e.preventDefault();
	var table = document.getElementById(el);

	if (navigator.clipboard) {
		var text = table.innerText.trim();
		navigator.clipboard.writeText(text).catch(function () { });
	}
}



function searchSname() {
	var input, filter, found, table, tr, td, i, j;
	input = document.getElementById("mySearch");
	filter = input.value.toUpperCase();
	table = document.getElementById("myBody");
	tr = table.getElementsByTagName("tr");
	for (i = 0; i < tr.length; i++) {
		td = tr[i].getElementsByTagName("td");
		for (j = 0; j < td.length; j++) {
			if (td[j].innerHTML.toUpperCase().indexOf(filter) > -1) {
				found = true;
			}
		}
		if (found) {
			tr[i].style.display = "";
			found = false;
		} else {
			tr[i].style.display = "none";
		}
	}
}

