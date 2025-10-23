$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-coupon-dialog').addClass('is-active');
    });

    $("select[name='AddCouponViewModel.AmountType']").change(function () {
        if (this.selectedIndex === 0) {
            $("input[name='AddCouponViewModel.Amount']").removeAttr("max");
        } else {
            $("input[name='AddCouponViewModel.Amount']").attr("max", 100);
        }
    });

    $("select[name='EditCouponViewModel.AmountType']").change(function () {
        if (this.selectedIndex === 0) {
            $("input[name='EditCouponViewModel.Amount']").removeAttr("max");
        } else {
            $("input[name='EditCouponViewModel.Amount']").attr("max", 100);
        }
    });

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    $("select[name='AddCouponViewModel.TargetStores']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-coupon-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Coupons",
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

    var editTargetedStores = $("select[name='EditCouponViewModel.TargetStores']");

    editTargetedStores.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-coupon-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Coupons",
            data: function (params) {
                var query = {
                    handler: "Stores",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang
                }

                return query;
            }
        }
    });

    $(document).on("click", ".edit-coupon-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditCouponViewModel.Id']").val(id);
        $("input[name='EditCouponViewModel.SerialNumber']").val(dataDiv.data("serial-number"));

        var discountType = dataDiv.data("discount-type");

        $("select[name='EditCouponViewModel.DiscountType'] option[value='" + discountType + "']").attr('selected', true);

        var amountType = dataDiv.data("amount-type");

        $("select[name='EditCouponViewModel.AmountType'] option[value='" + amountType + "']").attr('selected', true);
        $("input[name='EditCouponViewModel.Amount']").val(dataDiv.data("amount"));

        var usageLimitElement = $("input[name='EditCouponViewModel.UsageLimit']");

        var usageLimit = dataDiv.data("usage-limit");
        var remainingUsage = dataDiv.data("remaining-usage");

        if (usageLimit !== null && remainingUsage !== null) {
            var gap = usageLimit - remainingUsage;

            usageLimitElement.val(usageLimit);
            usageLimitElement.attr("min", gap);
        } else {
            usageLimitElement.val(null);
        }

        $("input[name='EditCouponViewModel.IsCashback']").prop("checked", dataDiv.data("is-cashback"));
        $("input[name='EditCouponViewModel.IsForNewClients']").prop("checked", dataDiv.data("is-for-new-clients"));

        var beginningDate = dataDiv.data("beginning-date");

        if (beginningDate !== null && beginningDate.length > 0) {
            var beginningDateValue = Date.parse(beginningDate);
            var beginningFormattedDate = moment(beginningDateValue).format('YYYY-MM-DDTHH:mm:ss.SSS');

            $("input[name='EditCouponViewModel.BeginningDate']").val(beginningFormattedDate);
        } else {
            $("input[name='EditCouponViewModel.BeginningDate']").val(null);
        }

        var expirationDate = dataDiv.data("expiration-date");

        if (expirationDate !== null && expirationDate.length > 0) {
            var expirationDateValue = Date.parse(expirationDate);
            var expirationFormattedDate = moment(expirationDateValue).format('YYYY-MM-DDTHH:mm:ss.SSS');

            $("input[name='EditCouponViewModel.ExpirationDate']").val(expirationFormattedDate);
        } else {
            $("input[name='EditCouponViewModel.ExpirationDate']").val(null);
        }

        editTargetedStores.val(null).trigger('change');

        var selectedStores = dataDiv.data("target-stores");

        if (selectedStores !== null && selectedStores !== undefined && selectedStores.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Coupons",
                data: {
                    handler: "SelectedStores",
                    selectedStores: JSON.stringify(selectedStores),
                    lang: lang
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(data[i].text, data[i].id, true, true);

                        editTargetedStores.append(option).trigger("change");

                        editTargetedStores.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }
                }
            });
        }

        $("input[name='EditCouponViewModel.IsActive']").prop("checked", dataDiv.data("is-active") === "True");

        $('html').addClass('is-clipped');
        $('#edit-coupon-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-coupon-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var serialNumber = dataDiv.data("serial-number");

        $("#delete-coupon-dialog input[name='Id']").val(id);
        $("#deleted-coupon-serial-number").text(serialNumber);

        $('html').addClass("is-clipped");
        $('#delete-coupon-dialog').addClass("is-active");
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

function onAddSuccess(response) {
    if (response.Result === true) {
        if (response.Url) {
            window.location.href = response.Url;
        } else {
            window.location.reload();
        }
    } else {
        var errors = [];

        var scrolledToFirstElement = false;

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="AddCouponViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-coupon-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-coupon-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onEditSuccess(response) {
    if (response.Result === true) {
        if (response.Url) {
            window.location.href = response.Url;
        } else {
            window.location.reload();
        }
    } else {
        var errors = [];

        var scrolledToFirstElement = false;

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="EditCouponViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-coupon-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-coupon-form .validation-summary-errors').get(0).scrollIntoView(true);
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