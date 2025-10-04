


///***** This ocde set number to zero as default value******* */
const numInputs = document.querySelectorAll('input[type=number]')

numInputs.forEach(function (input) {
    input.addEventListener('change', function (e) {
        if (e.target.value == '') {
            e.target.value = 0
        }
    })
})

//**** Formating Number with Coma* */
function formatNumber(num) {
    return num.toString().replace(/(\d)(?=(\d{3})+(?!\d))/g, "$1,")
}
