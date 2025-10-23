$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-offer-dialog').addClass('is-active');
    });

    $("select[name='AddOfferViewModel.AmountType']").change(function () {
        if (this.selectedIndex === 0) {
            $("input[name='AddOfferViewModel.Amount']").removeAttr("max");
        } else {
            $("input[name='AddOfferViewModel.Amount']").attr("max", 100);
        }
    });

    $("select[name='EditOfferViewModel.AmountType']").change(function () {
        if (this.selectedIndex === 0) {
            $("input[name='EditOfferViewModel.Amount']").removeAttr("max");
        } else {
            $("input[name='EditOfferViewModel.Amount']").attr("max", 100);
        }
    });

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    $("select[name='AddOfferViewModel.TargetStores']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-offer-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Offers",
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

    $("select[name='AddOfferViewModel.TargetClients']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-offer-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Offers",
            data: function (params) {
                var query = {
                    handler: "Clients",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang,
                }

                return query;
            }
        }
    });

    var editTargetedStores = $("select[name='EditOfferViewModel.TargetStores']");

    editTargetedStores.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-offer-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Offers",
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

    var editTargetedClients = $("select[name='EditOfferViewModel.TargetClients']");

    editTargetedClients.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-offer-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Offers",
            data: function (params) {
                var query = {
                    handler: "Clients",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang
                }

                return query;
            }
        }
    });

    $(document).on("click", ".edit-offer-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditOfferViewModel.Id']").val(id);
        $("input[name='EditOfferViewModel.ArabicTitle']").val(dataDiv.data("arabic-title"));
        $("input[name='EditOfferViewModel.EnglishTitle']").val(dataDiv.data("english-title"));
        $("input[name='EditOfferViewModel.ArabicDescription']").val(dataDiv.data("arabic-description"));
        $("input[name='EditOfferViewModel.EnglishDescription']").val(dataDiv.data("english-description"));
        $("input[name='EditOfferViewModel.IsActive']").prop("checked", dataDiv.data("is-active") === "True");
        $("input[name='EditOfferViewModel.PurchaseAmount']").val(dataDiv.data("purchase-amount"));
        $("input[name='EditOfferViewModel.Position']").val(dataDiv.data("position"));

        var discountType = dataDiv.data("discount-type");

        $("select[name='EditOfferViewModel.DiscountType'] option[value='" + discountType + "']").attr('selected', true);

        var amountType = dataDiv.data("amount-type");

        $("select[name='EditOfferViewModel.AmountType'] option[value='" + amountType + "']").attr('selected', true);
        $("input[name='EditOfferViewModel.Amount']").val(dataDiv.data("amount"));

        var usageLimitElement = $("input[name='EditOfferViewModel.UsageLimit']");

        var usageLimit = dataDiv.data("usage-limit");
        var remainingUsage = dataDiv.data("remaining-usage");

        if (usageLimit !== null && remainingUsage !== null) {
            var gap = usageLimit - remainingUsage;

            usageLimitElement.val(usageLimit);
            usageLimitElement.attr("min", gap);
        } else {
            usageLimitElement.val(null);
        }

        var offerStartTime = dataDiv.data("offer-start-time");

        if (offerStartTime !== null && offerStartTime.length > 0) {
            var offerStartTimeValue = Date.parse(offerStartTime);
            var offerStartTimeDate = moment(offerStartTimeValue).format('HH:mm');

            $("input[name='EditOfferViewModel.OfferStartTime']").val(offerStartTimeDate);
        } else {
            $("input[name='EditOfferViewModel.OfferStartTime']").val(null);
        }

        var offerEndTime = dataDiv.data("offer-end-time");

        if (offerEndTime !== null && offerEndTime.length > 0) {
            var offerEndTimeValue = Date.parse(offerEndTime);
            var offerEndTimeDate = moment(offerEndTimeValue).format('HH:mm');

            $("input[name='EditOfferViewModel.OfferEndTime']").val(offerEndTimeDate);
        } else {
            $("input[name='EditOfferViewModel.OfferEndTime']").val(null);
        }

        var beginningDate = dataDiv.data("beginning-date");

        if (beginningDate !== null && beginningDate.length > 0) {
            var beginningDateValue = Date.parse(beginningDate);
            var beginningFormattedDate = moment(beginningDateValue).format('YYYY-MM-DDTHH:mm:ss.SSS');

            $("input[name='EditOfferViewModel.BeginningDate']").val(beginningFormattedDate);
        } else {
            $("input[name='EditOfferViewModel.BeginningDate']").val(null);
        }

        var expirationDate = dataDiv.data("expiration-date");

        if (expirationDate !== null && expirationDate.length > 0) {
            var expirationDateValue = Date.parse(expirationDate);
            var expirationFormattedDate = moment(expirationDateValue).format('YYYY-MM-DDTHH:mm:ss.SSS');

            $("input[name='EditOfferViewModel.ExpirationDate']").val(expirationFormattedDate);
        } else {
            $("input[name='EditOfferViewModel.ExpirationDate']").val(null);
        }

        editTargetedStores.val(null).trigger('change');

        var selectedStores = dataDiv.data("target-stores");

        if (selectedStores !== null && selectedStores !== undefined && selectedStores.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Stores/Offers",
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

        editTargetedClients.val(null).trigger('change');

        var selectedClients = dataDiv.data("target-clients");

        if (selectedClients !== null && selectedClients !== undefined && selectedClients.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Stores/Offers",
                data: {
                    handler: "SelectedClients",
                    selectedClients: JSON.stringify(selectedClients),
                    lang: lang
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(data[i].text, data[i].id, true, true);

                        editTargetedClients.append(option).trigger("change");

                        editTargetedClients.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }
                }
            });
        }

        $("input[name='EditOfferViewModel.ClientDailyLimit']").val(dataDiv.data("client-daily-limit"));

        $('html').addClass('is-clipped');
        $('#edit-offer-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-offer-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-title");
        var arabicName = dataDiv.data("arabic-title");

        $("#delete-offer-dialog input[name='Id']").val(id);
        $("#deleted-offer-title").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-offer-dialog').addClass("is-active");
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
            var element = $('span[data-valmsg-for="AddOfferViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-offer-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-offer-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditOfferViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-offer-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-offer-form .validation-summary-errors').get(0).scrollIntoView(true);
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