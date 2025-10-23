$(document).ready(function () {
    $("#page-size-select,#captains-availability-select,#id-type-select,#captain-type-select").change(function () {
        this.form.submit();
    });
});