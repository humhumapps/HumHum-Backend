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
    if (notificationsIsAllowed === true) {
        var notification = new Notification(newMessageTitle, {
            body: newMessageNotificationMessage,
            icon: "/images/main-logo.png"
        });

        var userId = message !== undefined && message !== null ? message.UserId : null;

        notification.onclick = (e) => {
            if (userId !== null) {
                window.location.href = `/Admins/TechnicalSupport/EmployeeSupportChat?id=${userId}`;
            } else {
                window.location.reload();
            }
        };
    }

    window.location.reload();
});

var notificationsIsAllowed = false;

$(document).ready(function () {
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