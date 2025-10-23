const connection = new signalR.HubConnectionBuilder()
    .withUrl("/Hub/AdminsSupportChat", {
        transport: signalR.HttpTransportType.WebSockets,
        skipNegotiation: true
    })
    .withAutomaticReconnect({
        nextRetryDelayInMilliseconds: retryContext => {
            if (retryContext.elapsedMilliseconds < 60000) {
                return Math.random() * 10000;
            } else {
                return 30000;
            }
        }
    })
    .build();

connection.on("NewClientSupportTicket", function (supportTicketId) {
    if (notificationsIsAllowed === true) {
        var notification = new Notification(newSupportTicketTitle, {
            body: newSupportTicketMessage,
            icon: "/images/main-logo.png"
        });

        supportTicketId = supportTicketId !== undefined && supportTicketId !== null ? supportTicketId : null;

        notification.onclick = (e) => {
            e.preventDefault();

            if (supportTicketId !== null) {
                window.open(`/Admins/TechnicalSupport/ClientSupportChat?id=${supportTicketId}`, '_blank')
            } else {
                window.location.reload();
            }
        };
    }

    window.location.reload();
});

connection.on("NewClientMessage", function (supportTicketId) {
    if (notificationsIsAllowed === true) {
        var notification = new Notification(newMessageTitle, {
            body: newMessageNotificationMessage,
            icon: "/images/main-logo.png"
        });

        supportTicketId = supportTicketId !== undefined && supportTicketId !== null ? supportTicketId : null;

        console.log(supportTicketId);

        notification.onclick = (e) => {
            e.preventDefault();

            if (supportTicketId !== null) {
                window.open(`/Admins/TechnicalSupport/ClientSupportChat?id=${supportTicketId}`, '_blank')
            } else {
                window.location.reload();
            }
        };
    }

    window.location.reload();
});

var notificationsIsAllowed = false;

$(document).ready(function () {
    $("#page-size-select,#tickets-status-select").change(function () {
        this.form.submit();
    });

    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-support-ticket-dialog').addClass('is-active');
    });

    var isArabic = $("html").attr("dir") === "rtl";

    var categorySelect = $("select[name='AddSupportTicketViewModel.SupportTicketCategoryId']");

    var subcategorySelect = $("select[name='AddSupportTicketViewModel.SupportTicketSubcategoryId']");

    categoryChanged(isArabic, categorySelect, subcategorySelect);

    categorySelect.change(function () {
        categoryChanged(isArabic, categorySelect, subcategorySelect);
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

    $("select[name='AddSupportTicketViewModel.UserId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-support-ticket-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/TechnicalSupport/Clients",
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

    if (Notification.permission === "granted") {
        notificationsIsAllowed = true;

    } else if (Notification.permission !== "denied") {
        Notification.requestPermission(function (permission) {
            notificationsIsAllowed = permission === "granted";
        });
    }

    startConnection();
});

function startConnection() {
    connection.start().then(function () {

    }).catch(function (err) {
        return console.error(err.toString());
    });
}

function categoryChanged(isArabic, categorySelect, subcategorySelect) {
    subcategorySelect.find('option:not(:first)').remove();

    var selectedCategoryId = categorySelect.val();

    if (selectedCategoryId === null || selectedCategoryId.length < 1) {
        return;
    }

    var subcategories;

    for (var i = 0; i < supportTicketsCategoris.length; i++) {
        if (supportTicketsCategoris[i].Id == selectedCategoryId) {
            subcategories = supportTicketsCategoris[i].Subcategories;
        }
    }

    if (subcategories === undefined || subcategories === null || subcategories.length < 1) {
        return;
    }

    for (var i = 0; i < subcategories.length; i++) {
        var subcategoryTitle = isArabic ? subcategories[i].ArabicName : subcategories[i].EnglishName;

        subcategorySelect.append(`<option value="${subcategories[i].Id}">${subcategoryTitle}</option>`);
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
            var element = $('span[data-valmsg-for="AddSupportTicketViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-support-ticket-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-support-ticket-form .validation-summary-errors').get(0).scrollIntoView(true);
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