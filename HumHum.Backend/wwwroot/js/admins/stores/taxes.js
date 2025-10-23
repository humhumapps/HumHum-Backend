$(document).ready(function () {
    $("#new-tax-income-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-tax-income-dialog').addClass('is-active');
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

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    var storeSelect = $("#store-select");

    storeSelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Taxes",
            data: function (params) {
                var query = {
                    handler: "Stores",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang,
                }

                return query;
            }
        }
    });

    var selectedStores = storeSelect.val();

    if (selectedStores !== null && selectedStores !== undefined && selectedStores.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Stores/Taxes",
            data: {
                handler: "SelectedStores",
                selectedStores: JSON.stringify(selectedStores),
                lang: lang
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                for (var i = 0; i < data.length; i++) {
                    var option = new Option(data[i].text, data[i].id, true, true);

                    storeSelect.append(option).trigger("change");

                    storeSelect.trigger({
                        type: "select2:select",
                        params: {
                            data: data[i]
                        }
                    });
                }
            }
        });
    }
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

function onAddTaxIncomeSuccess(response) {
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
            var element = $('span[data-valmsg-for="AddTaxIncomeViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-tax-income-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-tax-income-form .validation-summary-errors').get(0).scrollIntoView(true);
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