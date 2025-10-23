var center = { lat: 24.7135517, lng: 46.6752957 };

$(document).ready(function () {
    var isArabic = $("html").attr("dir") === "rtl";

    $("#send-captain-dues-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#send-captain-dues-dialog').addClass('is-active');
    });

    $("#cancel-order-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#cancel-order-dialog').addClass('is-active');
    });

    var cancellationReasonSelect = $("select[name='CancelOrderViewModel.CancellationReasonId']");

    var orderCancelltionAccountTypeSelect = $("select[name='CancelOrderViewModel.AccountType']");

    orderCancellationAccountTypeChanged(isArabic, cancellationReasonSelect, orderCancelltionAccountTypeSelect);

    orderCancelltionAccountTypeSelect.change(function () {
        orderCancellationAccountTypeChanged(isArabic, cancellationReasonSelect, orderCancelltionAccountTypeSelect);
    });

    cancellationReasonSelect.change(function () {
        var selectedType = $(this).val();

        if (selectedType === "") {
            $("textarea[name='CancelOrderViewModel.OtherCancellationReason']").closest(".field").removeClass("is-hidden");
        } else {
            $("textarea[name='CancelOrderViewModel.OtherCancellationReason']").closest(".field").addClass("is-hidden");
        }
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

    $(".rateit").rateit();

    var locationContainer = document.getElementById("order-location-container");

    const map = new google.maps.Map(locationContainer, {});

    var bounds = new google.maps.LatLngBounds();

    var pickUpMarker = new google.maps.Marker({
        position: pickUpLocation,
        map: map,
        icon: "/images/store_pin.png"
    });

    bounds.extend(pickUpMarker.position);

    var dropOffMarker = new google.maps.Marker({
        position: dropOffLocation,
        map: map,
        icon: "/images/client_pin.png"
    });

    bounds.extend(dropOffMarker.position);

    if (captainLocationLatitude !== null && captainLocationLatitude !== undefined
        && captainLocationLongitude !== null && captainLocationLongitude !== undefined) {

        var captainLocation = { lat: captainLocationLatitude, lng: captainLocationLongitude };

        var captainLocationMarker = new google.maps.Marker({
            position: captainLocation,
            map: map,
            icon: "/images/driver_pin.png"
        });

        bounds.extend(captainLocationMarker.position);
    }

    map.fitBounds(bounds);

    $(".show-order-sending-details-button").on('click', function () {
        var dataElement = $(this);

        $("#show-captain-profile-photo default-cursor").prop("src", dataElement.data("profile-photo"));

        $("input[name='CaptainDispatchInfoViewModel.Name']").val(dataElement.data("name"));
        $("input[name='CaptainDispatchInfoViewModel.MobileNumber']").val(dataElement.data("mobile-number"));
        $("input[name='CaptainDispatchInfoViewModel.CurrentDispatchCount']").val(dataElement.data("current-dispatch-count"));

        var sentTime = convertToLocalTime(dataElement.data("sent-time"));
        var lastLocationUpdateTime = convertToLocalTime(dataElement.data("last-location-update"));

        $("input[name='CaptainDispatchInfoViewModel.SentTime']").val(sentTime);
        $("input[name='CaptainDispatchInfoViewModel.LastLocationUpdate']").val(lastLocationUpdateTime);

        var latitude = parseFloat(dataElement.data("latitude"));
        var longitude = parseFloat(dataElement.data("longitude"));

        showCaptainLocation(latitude, longitude);

        $('html').addClass('is-clipped');
        $('#show-order-sending-details-dialog').addClass('is-active');
    });
});

function convertToLocalTime(utcTimeText) {
    if (utcTimeText === undefined || utcTimeText === null || utcTimeText.length < 0) {
        return "";
    }

    var utcTime = moment(Date.parse(utcTimeText));

    var formattedLocalTime = utcTime.format("HH:mm:ss YYYY-MM-DD");

    return formattedLocalTime;
}

function showCaptainLocation(latitude, longitude) {
    var addMarker;
    var mapCenter;

    if (!Number.isNaN(latitude) && !Number.isNaN(longitude)) {
        addMarker = true;
        mapCenter = { lat: latitude, lng: longitude };
    } else {
        addMarker = false;
        mapCenter = center;
    }

    const map = new google.maps.Map(document.getElementById("captain-location-container"), {
        zoom: 12,
        center: mapCenter,
    });

    if (addMarker) {
        new google.maps.Marker({
            position: mapCenter,
            map,
        });
    }
}

function orderCancellationAccountTypeChanged(isArabic, cancellationReasonSelect, orderCancelltionAccountTypeSelect) {
    cancellationReasonSelect.find('option:not(:first)').remove();

    $("textarea[name='CancelOrderViewModel.OtherCancellationReason']").closest(".field").addClass("is-hidden");

    var accountType = orderCancelltionAccountTypeSelect.val();

    if (accountType === "Client") {
        for (var clientsIndex = 0; clientsIndex < clientsCancellationReasons.length; clientsIndex++) {
            var clientCancellationReason = clientsCancellationReasons[clientsIndex];

            var clientCancellationReasonTitle = isArabic ? clientCancellationReason.ArabicName : clientCancellationReason.EnglishName;

            cancellationReasonSelect.append(`<option value="${clientCancellationReason.Id}">${clientCancellationReasonTitle}</option>`);
        }
    } else {
        for (var captainsIndex = 0; captainsIndex < captainsCancellationReasons.length; captainsIndex++) {
            var captainCancellationReason = captainsCancellationReasons[captainsIndex];

            var captainCancellationReasonTitle = isArabic ? captainCancellationReason.ArabicName : captainCancellationReason.EnglishName;

            cancellationReasonSelect.append(`<option value="${captainCancellationReason.Id}">${captainCancellationReasonTitle}</option>`);
        }
    }

    cancellationReasonSelect.append(`<option value="">${otherLabel}</option>`);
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

function onSendCaptainDuesSuccess() {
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
            errors.push(response.Errors[key]);
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#send-captain-dues-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#send-captain-dues-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onCancelOrderSuccess(response) {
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
            var element = $('span[data-valmsg-for="CancelOrderViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#cancel-order-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#cancel-order-form .validation-summary-errors').get(0).scrollIntoView(true);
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