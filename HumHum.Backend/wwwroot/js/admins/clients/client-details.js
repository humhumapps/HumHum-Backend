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

    $("#client-details-form .rateit").rateit();

    if (addresses) {
        initializeAddressesMap();
    }
});

function initializeAddressesMap() {
    const addressesMap = new google.maps.Map(document.getElementById("addresses-map-container"), {
        zoom: 10,
    });

    var bounds = new google.maps.LatLngBounds();

    for (var i = 0; i < addresses.length; i++) {
        var address = addresses[i];

        var location = new google.maps.LatLng(address.Location[0], address.Location[1]);

        var title;

        switch (address.AddressType) {
            case 0:
                title = homeAddress;
                break;
            case 1:
                title = workAddress;
                break;
            case 2:
                title = address.OtherAddressType;
                break;
            default:
                title = "-";
                break;
        }

        const marker = new google.maps.Marker({
            position: location,
            label: {
                text: title,
                color: "black",
                className: "has-text-weight-bold"
            },
            map: addressesMap
        });

        const content = `<h3 class="has-text-weight-bold py-2 px-3">${title}</h3>`
            + `<h5 class="px-3">${address.Address}</h5>`
            + `<p class="py-2 px-3">${address.Description}</p>`;

        const infowindow = new google.maps.InfoWindow({
            content: content,
        });

        marker.addListener("click", () => {
            infowindow.open({
                anchor: marker,
                addressesMap,
            });
        });

        bounds.extend(location); 
    }

    addressesMap.fitBounds(bounds);
}