var ordersMarkers = [];
var ordersHeatmapLocations;
var ordersHeatmap;
var ordersMarkersCluster;

$(document).ready(function () {
    $("[data-utc-time]").each(function (index, e) {
        var element = $(e);

        var utcTimeText = element.data("utc-time");

        if (utcTimeText === undefined || utcTimeText === null) {
            return;
        }

        var utcTime = moment(Date.parse(utcTimeText));

        var formattedLocalTime = utcTime.format("HH:mm:ss YYYY-MM-DD");

        if (element.is("input")) {
            element.val(formattedLocalTime);
        } else {
            element.text(formattedLocalTime);
        }
    });

    $("#orders-status-select").change(function () {
        this.form.submit();
    });

    $("#page-size-select,#captains-availability-select").change(function () {
        this.form.submit();
    });

    $("#orders-chart-select").change(function () {
        var value = this.selectedIndex;

        var lastWeekDisplay, lastMonthDisplay, lastYearDisplay;

        switch (value) {
            case 0:
                lastWeekDisplay = "block";
                lastMonthDisplay = lastYearDisplay = "none";
                break;
            case 1:
                lastMonthDisplay = "block";
                lastWeekDisplay = lastYearDisplay = "none";
                break;
            case 2:
                lastYearDisplay = "block";
                lastWeekDisplay = lastMonthDisplay = "none";
                break;
            default:
                lastWeekDisplay = lastMonthDisplay = lastYearDisplay = "none";
                break;
        }

        $("#last-week-orders-container").css("display", lastWeekDisplay);
        $("#last-month-orders-container").css("display", lastMonthDisplay);
        $("#last-year-orders-container").css("display", lastYearDisplay);
    });

    const ordersMap = new google.maps.Map(document.getElementById("orders-map"), {
        zoom: 10,
        center: { lat: 24.7135517, lng: 46.6752957 },
    });

    initializeMarkers(ordersMap);

    $("#orders-map-select").change(function () {
        var value = this.selectedIndex;

        if (value === 0) {
            ordersHeatmap.setMap(null);

            $.each(ordersMarkers, function (k, v) {
                v.setVisible(true);
            });

            ordersMarkersCluster.repaint();
        } else {
            $.each(ordersMarkers, function (k, v) {
                v.setVisible(false);
            });

            ordersMarkersCluster.repaint();

            ordersHeatmap.setMap(ordersMap);
        }
    });

    $("#orders-map-status-select").change(function () {
        var ordersMapStatusSelect = this.selectedIndex;
        var ordersMapTypeSelectValue = $("#orders-map-select").get(0).selectedIndex;
        var locationSelectionValue = $("#order-location-map-select").get(0).selectedIndex;

        ordersMapFiltersChanged(ordersMap, ordersMapTypeSelectValue, ordersMapStatusSelect, locationSelectionValue);
    });

    $("#order-location-map-select").change(function () {
        var locationSelectionValue = this.selectedIndex;
        var ordersMapTypeSelectValue = $("#orders-map-select").get(0).selectedIndex;
        var ordersMapStatusSelect = $("#orders-map-status-select").get(0).selectedIndex;

        ordersMapFiltersChanged(ordersMap, ordersMapTypeSelectValue, ordersMapStatusSelect, locationSelectionValue);
    });

    const captainsMap = new google.maps.Map(document.getElementById("captains-map"), {
        zoom: 10,
        center: { lat: 24.7135517, lng: 46.6752957 },
    });

    var captainsMarkers = captains.map((captain, i) => {
        const marker = new google.maps.Marker({
            position: { lat: captains[i].Location.Latitude, lng: captains[i].Location.Longitude },
        });

        const contentString = `<a target="_blank" href="/Admins/Captains/CaptainDetails?id=${captains[i].Id}">${captains[i].Name}</a>`;

        const infowindow = new google.maps.InfoWindow({
            content: contentString,
        });

        marker.addListener("click", () => {
            infowindow.open({
                anchor: marker,
                captainsMap,
                shouldFocus: false,
            });
        });

        return marker;
    });

    var captainsMarkersCluster = new MarkerClusterer(captainsMap, captainsMarkers, {
        imagePath: "/images/m",
    });

    captainsMarkersCluster.setIgnoreHidden(true);

    var captainsHeatmap = new google.maps.visualization.HeatmapLayer({
        data: captains.map((captain, i) => {
            return new google.maps.LatLng(captains[i].Location.Latitude, captains[i].Location.Longitude);
        })
    });

    $("#captains-map-select").change(function () {
        var value = this.selectedIndex;

        if (value === 0) {
            captainsHeatmap.setMap(null);

            $.each(captainsMarkers, function (k, v) {
                v.setVisible(true);
            });

            captainsMarkersCluster.repaint();
        } else {
            $.each(captainsMarkers, function (k, v) {
                v.setVisible(false);
            });

            captainsMarkersCluster.repaint();

            captainsHeatmap.setMap(captainsMap);
        }
    });
});

function initializeMarkers(ordersMap) {
    var locationsData = [];

    ordersMarkers = notAcceptedOrders.map((order, i) => {
        var location = new google.maps.LatLng(order.PickUpLocation.Latitude, order.PickUpLocation.Longitude);

        locationsData.push(location);

        return new google.maps.Marker({
            position: location,
            label: order.Name,
        });
    });

    ordersMarkersCluster = new MarkerClusterer(ordersMap, ordersMarkers, {
        imagePath: "/images/m",
    });

    ordersMarkersCluster.setIgnoreHidden(true);

    ordersHeatmap = new google.maps.visualization.HeatmapLayer({
        data: locationsData
    });
}

function ordersMapFiltersChanged(ordersMap, ordersMapTypeSelectValue, ordersMapStatusSelect, locationSelectionValue) {
    ordersMarkersCluster.clearMarkers();

    if (ordersHeatmap.getMap() !== null) {
        ordersHeatmap.setMap(null);
    }

    $.each(ordersMarkers, function (k, v) {
        v.setMap(null);
    });

    ordersMarkers = [];

    setUpMarkers(ordersMap, ordersMapTypeSelectValue, ordersMapStatusSelect, locationSelectionValue);
}

function setUpMarkers(ordersMap, ordersMapTypeSelectValue, ordersMapStatusSelect, locationSelectionValue) {
    var locationsData = [];

    var ordersData;

    switch (ordersMapStatusSelect) {
        case 0:
            ordersData = notAcceptedOrders;
            break;
        case 1:
            ordersData = pendingOrders;
            break;
        case 2:
            ordersData = completedOrders;
            break;
        case 3:
            ordersData = cancelledOrders;
            break;
    }

    ordersMarkers = ordersData.map((order, i) => {
        var location = locationSelectionValue === 0 ? new google.maps.LatLng(order.PickUpLocation.Latitude, order.PickUpLocation.Longitude)
            : new google.maps.LatLng(order.DropOffLocation.Latitude, order.DropOffLocation.Longitude);

        locationsData.push(location);

        return new google.maps.Marker({
            position: location,
            label: order.Name,
            visible: ordersMapTypeSelectValue === 0
        });
    });

    ordersMarkersCluster.clearMarkers();
    ordersMarkersCluster.addMarkers(ordersMarkers, true);

    ordersHeatmap.setData(locationsData);

    if (ordersMapTypeSelectValue === 0) {
        ordersHeatmap.setMap(null);

        $.each(ordersMarkers, function (k, v) {
            v.setVisible(true);
        });

        ordersMarkersCluster.repaint();
    } else {
        $.each(ordersMarkers, function (k, v) {
            v.setVisible(false);
        });

        ordersMarkersCluster.repaint();

        ordersHeatmap.setMap(ordersMap);
    }
}