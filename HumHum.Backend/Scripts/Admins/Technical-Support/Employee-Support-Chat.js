var isPageFocused = true;
var messages = new Set();

window.onfocus = function () {
    isPageFocused = true;
};

window.onblur = function () {
    isPageFocused = false;
};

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

connection.on("NewEmployeeMessage", function (message) {
    if (message === undefined || message === null) {
        return;
    }

    var userId = message !== undefined && message !== null ? message.UserId : null;

    if (userId === undefined || userId === null) {
        return;
    }

    if (userId === employeeId) {
        loadMessages();
    }

    if (notificationsIsAllowed === true && (isPageFocused === false || userId !== employeeId)) {
        var notification = new Notification(newMessageTitle, {
            body: newMessageNotificationMessage,
            icon: "/images/main-logo.png"
        });

        notification.onclick = (e) => {
            if (userId !== null) {
                window.location.href = `/Admins/TechnicalSupport/EmployeesSupportChat?id=${userId}`;
            }
        };
    }
});

var notificationsIsAllowed = false;

$(document).ready(function () {
    $("#message-textarea").keypress(function (event) {
        if (event.key === 'Enter' && !event.shiftKey) {
            event.preventDefault();

            sendMessage();
        }
    });

    $("#send-button").click(function () {
        sendMessage();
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

    if (Notification.permission === "granted") {
        notificationsIsAllowed = true;

    } else if (Notification.permission !== "denied") {
        Notification.requestPermission(function (permission) {
            notificationsIsAllowed = permission === "granted";
        });
    }

    startConnection();

    $("#send-image-button").click(function (e) {
        $("#image-message-input").click();
    });

    $("#image-message-input").change(function () {
        var uploader = this;

        if (uploader.files && uploader.files[0]) {
            $('html').addClass('is-clipped');
            $('#image-message-confirmation-dialog').addClass('is-active');

            $("#preview-image-message").attr('src', window.URL.createObjectURL(uploader.files[0]));
        }
    });

    $("#send-location-button").click(function (e) {
        $('html').addClass('is-clipped');
        $('#location-message-confirmation-dialog').addClass('is-active');

        var latitude = parseFloat($("input[name='Latitude']").val());
        var longitude = parseFloat($("input[name='Longitude']").val());

        $('#location-message-latitude').val(latitude);
        $('#location-message-longitude').val(longitude);

        $('#location-message-container').locationpicker({
            location: {
                latitude: latitude,
                longitude: longitude
            },
            radius: 300,
            zoom: 12,
            enableAutocomplete: true,
            onchanged: function (currentLocation, radius, isMarkerDropped) {
                $('input[name="Latitude"]').val(currentLocation.latitude);
                $('input[name="Longitude"]').val(currentLocation.longitude);
            },
            scrollwheel: false,
            inputBinding: {
                latitudeInput: $("#location-message-latitude"),
                longitudeInput: $("#location-message-longitude")
            }
        });
    });

    $("#send-location-message-button").click(function (e) {
        changeButtonsState(false);

        var latitude = parseFloat($("input[name='Latitude']").val());
        var longitude = parseFloat($("input[name='Longitude']").val());

        var message = `${latitude},${longitude}`;

        connection.invoke("SendEmployeeMessage", employeeId, message, 2).then(function (apiResponse) {
            changeButtonsState(true);

            if (apiResponse === null) {
                alert(generalErrorMessage);

                return;
            }

            if (apiResponse.Error === true) {
                alert(apiResponse.Messages[0]);
            }

            loadMessages();
        }).catch(function (err) {
            $("#send-button").prop("disabled", false);
            $("#send-button").removeClass("is-loading");

            alert(generalErrorMessage);

            return console.error(err.toString());
        });
    });
});

function startConnection() {
    connection.start().then(function () {
    }).catch(function (err) {
        return console.error(err.toString());
    });
}

function loadMessages() {
    connection.invoke("GetEmployeeChatMessages", employeeId).then(function (apiResponse) {
        if (apiResponse === null) {
            alert(generalErrorMessage);

            return;
        }

        if (apiResponse.Error === true) {
            alert(apiResponse.Messages[0]);
        }

        var responseEmployeeId = apiResponse.Data.EmployeeId;

        if (responseEmployeeId !== employeeId) {
            return;
        }

        var responseMessages = apiResponse.Data.Messages;

        messages = new Set(responseMessages);

        var chatContainer = $("#chat-container");

        chatContainer.children("div").not("#message-textarea-field,#send-buttons-container").remove();

        messages.forEach(function (message) {
            addMessage(chatContainer, message);
        });
    }).catch(function (err) {
        return console.error(err.toString());
    });
}

function addMessage(chatContainer, message) {
    var chatBubbleClass;
    var textColorClass;
    var messageTimeClass;

    if (message.AccountType === 1) {
        chatBubbleClass = "employee-chat-bubble";
        textColorClass = "has-text-black";
        messageTimeClass = "employee-chat-bubble-message-time";
    } else {
        chatBubbleClass = "admin-chat-bubble";
        textColorClass = "has-text-white";
        messageTimeClass = "admin-chat-bubble-message-time";
    }

    var utcTime = moment(Date.parse(message.SendTime));

    var formattedLocalTime = utcTime.format("HH:mm:ss YYYY-MM-DD");

    switch (message.MessageType) {
        case 0:
            var textMessageHtml = `<div class="my-5 p-2 ${chatBubbleClass}">
							<p class="${textColorClass} has-text-weight-bold">${message.Message}</p>
							<small class="${messageTimeClass} ${textColorClass}">${formattedLocalTime}</small>
						</div>`;

            $(textMessageHtml).insertBefore("#message-textarea-field");
            break;
        case 1:
            var imageMessageHtml = `<div class="my-5 p-2 ${chatBubbleClass} image-chat-bubble">
							<a href="${message.Message}" target="_blank">
								<img src="${message.Message}" />
							</a>
							<small class="${messageTimeClass} ${textColorClass}">${formattedLocalTime}</small>
						</div>`;

            $(imageMessageHtml).insertBefore("#message-textarea-field");
            break;
        case 2:
            var locationUrl = `https://maps.googleapis.com/maps/api/staticmap?size=256x256&markers=color:red|${message.Message}&zoom=12&key=${googleMapsApiKey}`;

            var locationMessageHtml = `<div class="my-5 p-2 ${chatBubbleClass}">
							<div>
								<a href="@locationUrl" target="_blank">
									<img src="${locationUrl}" width="256" height="256" />
								</a>
							</div>
							<small class="${messageTimeClass} ${textColorClass}">${formattedLocalTime}</small>
						</div>`;

            $(locationMessageHtml).insertBefore("#message-textarea-field");
            break;
    }
}

function sendMessage() {
    var message = $("#message-textarea").val();

    if (message === undefined || message === null || message.length < 1) {
        alert(errorChatMessage);

        return;
    }

    changeButtonsState(false);

    connection.invoke("SendEmployeeMessage", employeeId, message, 0).then(function (apiResponse) {
        changeButtonsState(true);

        if (apiResponse === null) {
            alert(generalErrorMessage);

            return;
        }

        if (apiResponse.Error === true) {
            alert(apiResponse.Messages[0]);
        }

        $("#message-textarea").val("");

        var chatContainer = $("#chat-container");

        var responseMessage = apiResponse.Data;

        messages.add(responseMessage);

        addMessage(chatContainer, responseMessage);
    }).catch(function (err) {
        $("#send-button").prop("disabled", false);
        $("#send-button").removeClass("is-loading");

        alert(generalErrorMessage);

        return console.error(err.toString());
    });
}

function onBegin() {
    clearFormErrors($(this));

    $(this).find(":input").prop("disabled", true);
    $(".button[type='submit']").addClass("is-loading");

    changeButtonsState(false);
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
            $("#image-message-confirmation-dialog").removeClass('is-active');

            $('html').removeClass('is-clipped');

            loadMessages();
        }
    } else {
        var errors = [];

        var scrolledToFirstElement = false;

        Object.keys(response.Errors).forEach(function (key) {
            errors.push(response.Errors[key]);
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#image-message-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#image-message-form .validation-summary-errors').get(0).scrollIntoView(true);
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

    changeButtonsState(true);
}

function changeButtonsState(isEnabled) {
    if (isEnabled) {
        $("#send-button").prop("disabled", false);
        $("#send-button").removeClass("is-loading");

        $("#send-image-button").prop("disabled", false);
        $("#send-image-button").removeClass("is-loading");

        $("#send-location-button").prop("disabled", false);
        $("#send-location-button").removeClass("is-loading");
    } else {
        $("#send-button").prop("disabled", true);
        $("#send-button").addClass("is-loading");

        $("#send-image-button").prop("disabled", true);
        $("#send-image-button").addClass("is-loading");

        $("#send-location-button").prop("disabled", true);
        $("#send-location-button").addClass("is-loading");
    }
}