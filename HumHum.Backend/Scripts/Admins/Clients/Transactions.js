$(document).ready(function () {
    $("#new-payment-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-payment-dialog').addClass('is-active');
    });

    $("#new-due-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-due-dialog').addClass('is-active');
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

    var clientId = $("input[name='AddClientPaymentViewModel.ClientId']").val();

    $("select[name='AddClientPaymentViewModel.OrderId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        dropdownParent: $("#add-payment-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Clients/Transactions",
            data: function (params) {
                var query = {
                    handler: "Orders",
                    id: clientId,
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                }

                return query;
            },
            processResults: function (data) {
                // Transforms the top-level key of the response object from 'items' to 'results'
                return {
                    results: data.items
                };
            }
        }
    });

    $("select[name='AddClientPaymentViewModel.PaymentType']").change(function () {
        var selectedType = $(this).val();

        if (selectedType === "Other") {
            $("textarea[name='AddClientPaymentViewModel.OtherPaymentType']").closest(".field").removeClass("is-hidden");
        } else {
            $("textarea[name='AddClientPaymentViewModel.OtherPaymentType']").closest(".field").addClass("is-hidden");
        }
    });

    $("select[name='AddClientDueViewModel.OrderId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        dropdownParent: $("#add-due-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Clients/Transactions",
            data: function (params) {
                var query = {
                    handler: "Orders",
                    id: clientId,
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                }

                return query;
            }
        }
    });

    $("select[name='AddClientDueViewModel.DueType']").change(function () {
        var selectedType = $(this).val();

        if (selectedType === "Other") {
            $("textarea[name='AddClientDueViewModel.OtherDueType']").closest(".field").removeClass("is-hidden");
        } else {
            $("textarea[name='AddClientDueViewModel.OtherDueType']").closest(".field").addClass("is-hidden");
        }
    });
});

function onBegin() {
    clearFormErrors($(this));

    $(this).find(":input").prop("disabled", true);
    $(".button[type='submit']").addClass("is-loading");
}

function clearFormErrors(form) {
    var validator = form.validate();

    var errors = form.find("span.is-danger");

    errors.each(function () {
        validator.settings.success($(this));

        $(this).removeClass("field-validation-no-valid");
        $(this).addClass("field-validation-valid");
        $(this).empty();
    });
}

function onAddPaymentSuccess(response) {
    if (response.Result === true) {
        if (response.Url) {
            window.location.href = response.Url;
        } else {
            window.location.reload();
        }
    } else {
        var scrolledToFirstElement = false;

        var errors = [];

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="AddClientPaymentViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

            if (element.length > 0) {
                setError(element, response.Errors[key]);

                if (!scrolledToFirstElement) {
                    scrolledToFirstElement = true;

                    element.parent().get(0).scrollIntoView(true);
                }
            } else {
                errors.push(response.Errors[key]);
            }
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#add-payment-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-payment-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onAddDueSuccess(response) {
    if (response.Result === true) {
        if (response.Url) {
            window.location.href = response.Url;
        } else {
            window.location.reload();
        }
    } else {
        var scrolledToFirstElement = false;

        var errors = [];

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="AddClientDueViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

            if (element.length > 0) {
                setError(element, response.Errors[key]);

                if (!scrolledToFirstElement) {
                    scrolledToFirstElement = true;

                    element.parent().get(0).scrollIntoView(true);
                }
            } else {
                errors.push(response.Errors[key]);
            }
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#add-due-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-due-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onFailure(response) {
    console.log("On Failure");
    window.location.reload();
}

function onComplete() {
    $(this).find(":input").prop("disabled", false);
    $(".button[type='submit']").removeClass("is-loading");
}

function setError(span, message) {
    if (span && span.length > 0) {
        $(span).html(message);
        if (message && message != "") {
            $(span).removeClass("field-validation-valid");
            $(span).addClass("field-validation-no-valid");
        } else {
            $(span).removeClass("field-validation-no-valid");
            $(span).addClass("field-validation-valid");
        }
    }
}