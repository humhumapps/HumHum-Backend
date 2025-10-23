jQuery.validator.setDefaults({
    ignore: ":hidden, [contenteditable='true']:not([name])"
});

var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-notification-dialog').addClass('is-active');
    });

    var showTargetedCaptains = $("select[name='ShowViewModel.TargetedCaptains']");

    showTargetedCaptains.select2({
        disabled: true,
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#show-notification-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Notifications",
            data: function (params) {
                var query = {
                    handler: "Captains",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                }

                return query;
            }
        }
    });

    var showTargetedClients = $("select[name='ShowViewModel.TargetedClients']");

    showTargetedClients.select2({
        disabled: true,
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#show-notification-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Notifications",
            data: function (params) {
                var query = {
                    handler: "Clients",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                }

                return query;
            }
        }
    });

    $("select[name='ViewModel.TargetedCaptains']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-notification-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Notifications",
            data: function (params) {
                var query = {
                    handler: "Captains",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                }

                return query;
            }
        }
    });

    $("select[name='ViewModel.TargetedClients']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-notification-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Notifications",
            data: function (params) {
                var query = {
                    handler: "Clients",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                }

                return query;
            }
        }
    });

    $(document).on("click", ".show-notification-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        var notification = dataDiv.data("notification");

        $("input[name='ShowViewModel.ArabicTitle']").val(notification.ArabicTitle);
        $("input[name='ShowViewModel.EnglishTitle']").val(notification.EnglishTitle);
        $("textarea[name='ShowViewModel.ArabicMessage']").val(notification.ArabicMessage);
        $("textarea[name='ShowViewModel.EnglishMessage']").val(notification.EnglishMessage);
        $("input[name='ShowViewModel.Link']").val(notification.Link);

        $("select[name='ShowViewModel.NotificationType'] option:eq('" + notification.NotificationType + "')").attr('selected', true);

        notificationTypeChanged($("select[name='ShowViewModel.NotificationType']").get(0).selectedIndex, "ShowViewModel");

        $("#show-arabic-html-content-editor").html(notification.ArabicHtmlContent);
        $("#show-english-html-content-editor").html(notification.EnglishHtmlContent);

        showTargetedCaptains.val(null).trigger('change');

        var selectedCaptains = notification.TargetedCaptains;

        if (selectedCaptains !== null && selectedCaptains !== undefined && selectedCaptains.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Notifications",
                data: {
                    handler: "SelectedCaptains",
                    selectedCaptains: JSON.stringify(selectedCaptains),
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(data[i].text, data[i].id, true, true);

                        showTargetedCaptains.append(option).trigger("change");

                        showTargetedCaptains.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }
                }
            });
        }

        showTargetedClients.val(null).trigger('change');

        var selectedClients = notification.TargetedClients;

        if (selectedClients !== null && selectedClients !== undefined && selectedClients.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Notifications",
                data: {
                    handler: "SelectedClients",
                    selectedClients: JSON.stringify(selectedClients),
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(data[i].text, data[i].id, true, true);

                        showTargetedClients.append(option).trigger("change");

                        showTargetedClients.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }
                }
            });
        }

        $('html').addClass('is-clipped');
        $('#show-notification-dialog').addClass('is-active');
    });

    $("#add-notification-form").submit(function () {
        var arabicHtmlContent = $("#add-arabic-html-content-editor").html();
        var isArabicContentEmpty = isQuillEmpty(arabicHtmlContent);
        $("textarea[name='ViewModel.ArabicHtmlContent']").val(isArabicContentEmpty ? null : arabicHtmlContent);

        var englishHtmlContent = $("#add-english-html-content-editor").html();
        var isEnglishContentEmpty = isQuillEmpty(englishHtmlContent);
        $("textarea[name='ViewModel.EnglishHtmlContent']").val(isEnglishContentEmpty ? null : englishHtmlContent);
    });

    $("select[name='ShowViewModel.NotificationType']").on("change", function () {
        notificationTypeChanged(this.selectedIndex, "ShowViewModel");
    });

    $("select[name='ViewModel.NotificationType']").on("change", function () {
        notificationTypeChanged(this.selectedIndex, "ViewModel");
    });
});

function notificationTypeChanged(selectedIndex, viewModelName) {
    var targetedCaptainsField = $(`select[name='${viewModelName}.TargetedCaptains']`).closest(".field");
    var targetedClientsField = $(`select[name='${viewModelName}.TargetedClients']`).closest(".field");

    if (selectedIndex === 3) {
        targetedCaptainsField.removeClass("is-hidden");
        targetedClientsField.addClass("is-hidden");
    } else if (selectedIndex === 4) {
        targetedCaptainsField.addClass("is-hidden");
        targetedClientsField.removeClass("is-hidden");
    } else {
        targetedCaptainsField.addClass("is-hidden");
        targetedClientsField.addClass("is-hidden");
    }
}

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

function onSuccess(response) {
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
            var element = $('span[data-valmsg-for="ViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#notifications-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#notifications-form .validation-summary-errors').get(0).scrollIntoView(true);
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

function isQuillEmpty(value) {
  if (value.replace(/<(.|\n)*?>/g, '').trim().length === 0 && !value.includes("<img")) {
      return true;
    } else {
      return false;
    }
}