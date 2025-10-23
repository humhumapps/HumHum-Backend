$(document).ready(function () {
    $("#export-report-form").on("submit", function () {
        $(".validation-summary-errors").empty();
    });

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    var targetCaptain = $("select[name='ViewModel.TargetCaptain']");

    targetCaptain.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        ajax: {
            method: "GET",
            url: "/Admins/Reports",
            data: function (params) {
                var query = {
                    handler: "Captains",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang,
                }

                return query;
            }
        }
    });

    var targetStore = $("select[name='ViewModel.TargetStore']");

    targetStore.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        ajax: {
            method: "GET",
            url: "/Admins/Reports",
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

    var targetStores = $("select[name='ViewModel.TargetStores']");

    targetStores.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        ajax: {
            method: "GET",
            url: "/Admins/Reports",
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

    var targetCaptainField = targetCaptain.closest(".field");
    var targetStoreField = targetStore.closest(".field");
    var targetStoresField = targetStores.closest(".field");

    var contractedStoresReportTypeField = $("select[name='ViewModel.ContractedStoresReportTarget']");

    contractedStoresReportTypeField.change(function () {
        contractedStoresReportTypeChanged(this.selectedIndex, targetStoreField, targetStoresField);
    });

    contractedStoresReportTypeChanged(contractedStoresReportTypeField.get(0).selectedIndex, targetStoreField, targetStoresField);

    var reportTypeField = $("select[name='ViewModel.ReportType']");

    reportTypeField.change(function () {
        reportTypeChanged(this.selectedIndex, targetCaptainField, targetStoreField, targetStoresField);
    });

    reportTypeChanged(reportTypeField.get(0).selectedIndex, targetCaptainField, targetStoreField, targetStoresField);

    var hasTimeRange = $("input[name='ViewModel.HasTimeRange']");

    hasTimeRange.change(function () {
        var isChecked = $(this).is(":checked");

        hasTimeRangeChanged(isChecked);
    });

    var isHasTimeRangeChecked = hasTimeRange.is(":checked");

    hasTimeRangeChanged(isHasTimeRangeChecked);

    var emails = $("input[name='ViewModel.Emails']");

    var tagsInput = new Tagify(emails.get(0), {
        texts: {
            duplicate: errorDuplicateEmail,
        },
        autoComplete: {
            enabled: true
        },
        originalInputValueFormat: valuesArr => valuesArr.map(item => item.value).join(',')
    });

    /*    tagsInput.on('keydown', function (e) {
            var event = e.detail.event;
            if (event.key === " " || event.key === "Space" || event.key === "Spacebar" || event.keyCode === 32) {
                tagsInput.addEmptyTag();
            }
        });*/

    var emailReport = $("input[name='ViewModel.EmailReport']");

    emailReport.change(function () {
        var isChecked = $(this).is(":checked");

        emailReportChanged(isChecked, emails);
    });

    var isEmailReportChecked = emailReport.is(":checked");

    emailReportChanged(isEmailReportChecked, emails);
});

function reportTypeChanged(selectedIndex, targetCaptainField, targetStoreField, targetStoresField) {
    var contractedStoresReportTypeField = $("select[name='ViewModel.ContractedStoresReportTarget']").closest(".field");
    var orderStatusField = $("select[name='ViewModel.OrderStatus']").closest(".field");
    var paymentMethodField = $("select[name='ViewModel.PaymentMethod']").closest(".field");
    var orderTimeField = $("select[name='ViewModel.TimeFieldOrderStatus']").closest(".field");

    switch (selectedIndex) {
        case 0:
        case 2:
            contractedStoresReportTypeField.addClass("is-hidden");
            orderStatusField.removeClass("is-hidden");
            paymentMethodField.removeClass("is-hidden");
            targetCaptainField.removeClass("is-hidden");
            targetStoreField.removeClass("is-hidden");
            targetStoresField.addClass("is-hidden");

            var hasTiemRangeChecked = $("input[name='ViewModel.HasTimeRange']").is(":checked");

            if (hasTiemRangeChecked) {
                orderTimeField.removeClass("is-hidden");
            } else {
                orderTimeField.addClass("is-hidden");
            }
            break;
        case 1:
            contractedStoresReportTypeField.removeClass("is-hidden");
            orderStatusField.removeClass("is-hidden");
            paymentMethodField.removeClass("is-hidden");
            targetCaptainField.removeClass("is-hidden");

            var contractedStoresReportType = $("select[name='ViewModel.ContractedStoresReportTarget']").get(0).selectedIndex;

            contractedStoresReportTypeChanged(contractedStoresReportType, targetStoreField, targetStoresField);

            var hasTiemRangeChecked = $("input[name='ViewModel.HasTimeRange']").is(":checked");

            if (hasTiemRangeChecked) {
                orderTimeField.removeClass("is-hidden");
            } else {
                orderTimeField.addClass("is-hidden");
            }
            break;
        case 3:
        case 4:
            contractedStoresReportTypeField.addClass("is-hidden");
            orderStatusField.addClass("is-hidden");
            paymentMethodField.addClass("is-hidden");
            orderTimeField.addClass("is-hidden");
            targetCaptainField.addClass('is-hidden');
            targetStoreField.addClass('is-hidden');
            targetStoresField.addClass('is-hidden');
            break;
        case 5:
            contractedStoresReportTypeField.addClass("is-hidden");
            orderStatusField.addClass("is-hidden");
            paymentMethodField.addClass("is-hidden");
            orderTimeField.addClass("is-hidden");
            targetCaptainField.removeClass('is-hidden');
            targetStoreField.addClass('is-hidden');
            targetStoresField.addClass('is-hidden');
            break;
        case 6:
            contractedStoresReportTypeField.addClass("is-hidden");
            orderStatusField.addClass("is-hidden");
            paymentMethodField.addClass("is-hidden");
            orderTimeField.addClass("is-hidden");
            targetCaptainField.addClass('is-hidden');
            targetStoreField.removeClass('is-hidden');
            targetStoresField.addClass('is-hidden');
            break;
    }
}

function contractedStoresReportTypeChanged(selectedIndex, targetStoreField, targetStoresField) {
    switch (selectedIndex) {
        case 2:
            targetStoreField.addClass('is-hidden');
            targetStoresField.removeClass('is-hidden');
            break;
        case 3:
            targetStoreField.removeClass('is-hidden');
            targetStoresField.addClass('is-hidden');
            break;
        default:
            targetStoreField.addClass('is-hidden');
            targetStoresField.addClass('is-hidden');
            break;
    }
}

function hasTimeRangeChanged(isChecked) {
    var fromField = $("input[name='ViewModel.From']").closest(".field");
    var toField = $("input[name='ViewModel.To']").closest(".field");
    var orderTimeField = $("select[name='ViewModel.TimeFieldOrderStatus']").closest(".field");

    if (isChecked) {
        fromField.removeClass("is-hidden");
        toField.removeClass("is-hidden");
        orderTimeField.removeClass("is-hidden");
    } else {
        fromField.addClass("is-hidden");
        toField.addClass("is-hidden");
        orderTimeField.addClass("is-hidden");
    }
}

function emailReportChanged(isChecked, emails) {
    var emailsField = emails.closest(".field");

    if (isChecked) {
        emailsField.removeClass("is-hidden");
    } else {
        emailsField.addClass("is-hidden");
    }
}