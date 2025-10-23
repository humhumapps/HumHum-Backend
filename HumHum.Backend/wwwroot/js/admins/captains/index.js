$(document).ready(function () {
    $("#page-size-select,#captains-availability-select,#id-type-select,#captain-type-select,#account-status-select").change(function () {
        this.form.submit();
    });

    $("[data-utc-time]").each(function (index, e) {
        var element = $(e);

        var utcTime = moment(Date.parse(element.data("utc-time")));

        var formattedLocalTime = utcTime.format("HH:mm:ss YYYY-MM-DD");

        if (element.is("input")) {
            element.val(formattedLocalTime);
        } else {
            element.text(formattedLocalTime);
        }
    });
});