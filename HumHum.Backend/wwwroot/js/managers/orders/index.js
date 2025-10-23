$(document).ready(function () {
    $("#page-size-select,#orders-status-select,#client-payments-status-select,#captain-dues-status-select").change(function () {
        this.form.submit();
    });

    $("[data-utc-time]").each(function (index, e) {
        var element = $(e);

        var utcTimeText = element.data("utc-time");

        if (utcTimeText === undefined || utcTimeText === null) {
            return;
        }

        var utcTime = moment(Date.parse(utcTimeText));

        var formattedLocalTime = utcTime.format("HH:mm:ss YYYY-MM-DD");

        if (element.is("input")) {
            element.val(formattedLocalTime);
        } else {
            element.text(formattedLocalTime);
        }
    });
});