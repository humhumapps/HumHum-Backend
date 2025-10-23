var addServiceZoneMap;
var addServiceZoneMarkers = [];
var addServiceZonePolygon;

var editServiceZoneMap;
var editServiceZoneMarkers = [];
var editServiceZonePolygon;

var center = { lat: 24.7135517, lng: 46.6752957 };

$(document).ready(function () {
    setupAddServiceZoneMap();

    setupEditServiceZoneMap();

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    var isArabic = lang == "ar";

    var addCitcRegionSelect = $("select[name='AddCityViewModel.CITCRegionId']");

    addCitcRegionSelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-city-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/Cities",
            data: function (params) {
                var query = {
                    handler: "CITCRegions",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                citcRegions = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcRegions.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcRegions
                };
            }
        }
    });

    $("select[name='AddCityViewModel.CITCCityId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-city-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/Cities",
            data: function (params) {
                var query = {
                    handler: "CITCCities",
                    search: params.term,
                    regionId: addCitcRegionSelect.val()
                }

                return query;
            },
            processResults: function (data) {
                citcCities = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcCities.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcCities
                };
            }
        }
    });

    $("select[name='AddCityViewModel.TargetStores']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-city-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/Cities",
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

    var editCitcRegionSelect = $("select[name='EditCityViewModel.CITCRegionId']");

    editCitcRegionSelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-city-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/Cities",
            data: function (params) {
                var query = {
                    handler: "CITCRegions",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                citcRegions = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcRegions.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcRegions
                };
            }
        }
    });

    var editCitcCitySelect = $("select[name='EditCityViewModel.CITCCityId']");

    editCitcCitySelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-city-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/Cities",
            data: function (params) {
                var query = {
                    handler: "CITCCities",
                    search: params.term,
                    regionId: editCitcRegionSelect.val()
                }

                return query;
            },
            processResults: function (data) {
                citcCities = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcCities.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcCities
                };
            }
        }
    });

    var editTargetedStores = $("select[name='EditCityViewModel.TargetStores']");

    editTargetedStores.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-city-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/Cities",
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

    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-city-dialog').addClass('is-active');
    });

    $(document).on("click", ".edit-city-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var city = dataDiv.data("city");

        $("input[name='EditCityViewModel.Id']").val(id);
        $("input[name='EditCityViewModel.ArabicName']").val(city.ArabicName);
        $("input[name='EditCityViewModel.EnglishName']").val(city.EnglishName);

        if (city.CITCRegionId !== null && city.CITCRegionId !== undefined && city.CITCRegionId.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Captains/Cities",
                data: {
                    handler: "CITCRegions",
                    search: null,
                    id: city.CITCRegionId
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                        editCitcRegionSelect.append(option).trigger("change");

                        editCitcRegionSelect.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }

                    editCitcRegionSelect.val(city.CITCRegionId);
                }
            });
        }

        if (city.CITCCityId !== null && city.CITCCityId !== undefined && city.CITCCityId.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Captains/Cities",
                data: {
                    handler: "CITCCities",
                    search: null,
                    regionId: city.CITCRegionId,
                    id: city.CITCCityId
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                        editCitcCitySelect.append(option).trigger("change");

                        editCitcCitySelect.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }

                    editCitcCitySelect.val(city.CITCCityId);
                }
            });
        }

        var serviceStatus = city.ServiceStatus;

        $("select[name='EditCityViewModel.ServiceStatus'] option[value='" + serviceStatus + "']").attr('selected', true);

        serviceStatusChanged("EditCityViewModel");

        editTargetedStores.val(null).trigger('change');

        var selectedStores = city.TargetStores;

        if (selectedStores !== null && selectedStores !== undefined && selectedStores.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Captains/Cities",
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

        editServiceZoneMarkers.length = 0;

        if (editServiceZonePolygon !== undefined && editServiceZonePolygon !== null) {
            editServiceZonePolygon.setMap(null);
        }

        if (city.ServiceZone !== undefined && city.ServiceZone !== null && city.ServiceZone.length > 0) {
            for (var i = 0; i < city.ServiceZone.length; i++) {
                var location = { lat: city.ServiceZone[i][0], lng: city.ServiceZone[i][1] }

                var marker = new google.maps.Marker({
                    position: location,
                    icon: "https://maps.google.com/mapfiles/ms/icons/blue-dot.png",
                    map: editServiceZoneMap
                });

                editServiceZoneMarkers.push(
                    marker
                );
            }
        }

        drawEditServiceZoneMapPolygon(true);

        $('html').addClass('is-clipped');
        $('#edit-city-dialog').addClass('is-active');
    });

    $("select[name='AddCityViewModel.ServiceStatus']").change(function () {
        serviceStatusChanged("AddCityViewModel");
    });

    serviceStatusChanged("AddCityViewModel");

    $("select[name='EditCityViewModel.ServiceStatus']").change(function () {
        serviceStatusChanged("EditCityViewModel");
    });

    serviceStatusChanged("EditCityViewModel");

    $("#add-city-dialog").submit(function (e) {
        var polygonPoints;

        if (addServiceZoneMarkers !== null && addServiceZoneMarkers.length > 0) {
            polygonPoints = [];

            for (var i = 0; i < addServiceZoneMarkers.length; i++) {
                polygonPoints.push(
                    [addServiceZoneMarkers[i].position.lat(), addServiceZoneMarkers[i].position.lng()]
                );
            }
        } else {
            polygonPoints = null;
        }

        $("input[name='AddCityViewModel.ServiceZone']").val(JSON.stringify(polygonPoints));

        return true;
    });

    $("#edit-city-dialog").submit(function (e) {
        var polygonPoints;

        if (editServiceZoneMarkers !== null && editServiceZoneMarkers.length > 0) {
            polygonPoints = [];

            for (var i = 0; i < editServiceZoneMarkers.length; i++) {
                polygonPoints.push(
                    [editServiceZoneMarkers[i].position.lat(), editServiceZoneMarkers[i].position.lng()]
                );
            }
        } else {
            polygonPoints = null;
        }

        $("input[name='EditCityViewModel.ServiceZone']").val(JSON.stringify(polygonPoints));

        return true;
    });

    $(document).on("click", ".delete-city-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-city-dialog input[name='Id']").val(id);
        $("#deleted-city-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-city-dialog').addClass("is-active");
    });
});

function serviceStatusChanged(modelName) {
    var serviceStatusElement = $(`select[name='${modelName}.ServiceStatus']`);
    var selectedValue = serviceStatusElement.val();

    if (selectedValue === undefined || selectedValue === null) {
        return;
    }

    var form = serviceStatusElement.closest("form");
    var targetStoresFields = form.find(".target-stores-field");
    var mapFields = form.find(".map-field");

    switch (selectedValue) {
        case "0":
            targetStoresFields.addClass("is-hidden");
            mapFields.removeClass("is-hidden");
            break;
        case "2":
            targetStoresFields.removeClass("is-hidden");
            mapFields.removeClass("is-hidden");
            break;
        case "1":
            targetStoresFields.addClass("is-hidden");
            mapFields.addClass("is-hidden");
            break;
    }
}

function setupAddServiceZoneMap() {
    addServiceZoneMap = new google.maps.Map(document.getElementById('add-service-zone-map-container'), {
        center: center,
        zoom: 10,
        disableDefaultUI: true,
        zoomControl: true,
        rotateControl: true,
        fullscreenControl: true
    });

    var marker = new google.maps.Marker({
        position: center,
        icon: "https://maps.google.com/mapfiles/ms/icons/red-dot.png",
        map: addServiceZoneMap
    });

    addServiceZoneMap.addListener('center_changed', function () {
        var center = addServiceZoneMap.getCenter();

        marker.setPosition(center);
    });

    var input = document.getElementById('search-add-service-zone-map');

    var options = {
        componentRestrictions: { country: 'sa' }
    };

    var searchBox = new google.maps.places.Autocomplete(input, options);

    searchBox.addListener('place_changed', function () {
        var place = searchBox.getPlace();

        if (place.geometry === null || place.geometry === undefined) {
            return;
        }

        var location = place.geometry.location;

        addServiceZoneMap.setCenter(location);
        marker.setPosition(location);
    });

    $(document).on("click", "#add-city-dialog .add-point", function () {
        var location = addServiceZoneMap.getCenter();

        var marker = new google.maps.Marker({
            position: location,
            icon: "https://maps.google.com/mapfiles/ms/icons/blue-dot.png",
            map: addServiceZoneMap
        });

        addServiceZoneMarkers.push(marker);

        drawAddServiceZoneMapPolygon(false);
    });

    $(document).on("click", "#add-city-dialog .undo-point", function () {
        if (addServiceZoneMarkers.length > 0) {
            addServiceZoneMarkers[addServiceZoneMarkers.length - 1].setMap(null);
            addServiceZoneMarkers.pop();
        }

        drawAddServiceZoneMapPolygon(false);
    });

    $(document).on("click", "#add-city-dialog .remove-all-points", function () {
        if (addServiceZoneMarkers.length > 0) {
            for (var i = 0; i < addServiceZoneMarkers.length; i++) {
                addServiceZoneMarkers[i].setMap(null);
            }

            addServiceZoneMarkers.length = 0;
        }

        drawAddServiceZoneMapPolygon(false);
    });
}

function drawAddServiceZoneMapPolygon(moveCamera) {
    if (addServiceZonePolygon !== undefined && addServiceZonePolygon !== null) {
        addServiceZonePolygon.setMap(null);

        addServiceZonePolygon = null;
    }

    var polygonPoints = [];

    var bounds = new google.maps.LatLngBounds();

    for (var i = 0; i < addServiceZoneMarkers.length; i++) {
        var position = { lat: addServiceZoneMarkers[i].position.lat(), lng: addServiceZoneMarkers[i].position.lng() };

        polygonPoints.push(
            position
        );

        bounds.extend(position);
    }

    addServiceZonePolygon = new google.maps.Polygon({
        paths: polygonPoints,
        strokeColor: "#FF0000",
        strokeOpacity: 0.8,
        strokeWeight: 2,
        fillColor: "#FF0000",
        fillOpacity: 0.35,
    });

    addServiceZonePolygon.setMap(addServiceZoneMap);

    if (polygonPoints.length <= 1) {
        return;
    }

    if (moveCamera) {
        var listener = google.maps.event.addListener(addServiceZoneMap, "idle", function () {
            google.maps.event.removeListener(listener);
            addServiceZoneMap.fitBounds(bounds);
        });
    }
}

function setupEditServiceZoneMap() {
    editServiceZoneMap = new google.maps.Map(document.getElementById('edit-service-zone-map-container'), {
        center: center,
        zoom: 10,
        disableDefaultUI: true,
        zoomControl: true,
        rotateControl: true,
        fullscreenControl: true
    });

    var marker = new google.maps.Marker({
        position: center,
        icon: "https://maps.google.com/mapfiles/ms/icons/red-dot.png",
        map: editServiceZoneMap
    });

    editServiceZoneMap.addListener('center_changed', function () {
        var center = editServiceZoneMap.getCenter();

        marker.setPosition(center);
    });

    var input = document.getElementById('search-edit-service-zone-map');

    var options = {
        componentRestrictions: { country: 'sa' }
    };

    var searchBox = new google.maps.places.Autocomplete(input, options);

    searchBox.addListener('place_changed', function () {
        var place = searchBox.getPlace();

        if (place.geometry === null || place.geometry === undefined) {
            return;
        }

        var location = place.geometry.location;

        editServiceZoneMap.setCenter(location);
        marker.setPosition(location);
    });

    $(document).on("click", "#edit-city-dialog .add-point", function () {
        var location = editServiceZoneMap.getCenter();

        var marker = new google.maps.Marker({
            position: location,
            icon: "https://maps.google.com/mapfiles/ms/icons/blue-dot.png",
            map: editServiceZoneMap
        });

        editServiceZoneMarkers.push(marker);

        drawEditServiceZoneMapPolygon(false);
    });

    $(document).on("click", "#edit-city-dialog .undo-point", function () {
        if (editServiceZoneMarkers.length > 0) {
            editServiceZoneMarkers[editServiceZoneMarkers.length - 1].setMap(null);
            editServiceZoneMarkers.pop();
        }

        drawEditServiceZoneMapPolygon(false);
    });

    $(document).on("click", "#edit-city-dialog .remove-all-points", function () {
        if (editServiceZoneMarkers.length > 0) {
            for (var i = 0; i < editServiceZoneMarkers.length; i++) {
                editServiceZoneMarkers[i].setMap(null);
            }

            editServiceZoneMarkers.length = 0;
        }

        drawEditServiceZoneMapPolygon(false);
    });
}

function drawEditServiceZoneMapPolygon(moveCamera) {
    if (editServiceZonePolygon !== undefined && editServiceZonePolygon !== null) {
        editServiceZonePolygon.setMap(null);

        editServiceZonePolygon = null;
    }

    var polygonPoints = [];

    var bounds = new google.maps.LatLngBounds();

    for (var i = 0; i < editServiceZoneMarkers.length; i++) {
        var position = { lat: editServiceZoneMarkers[i].position.lat(), lng: editServiceZoneMarkers[i].position.lng() };

        polygonPoints.push(
            position
        );

        bounds.extend(position);
    }

    editServiceZonePolygon = new google.maps.Polygon({
        paths: polygonPoints,
        strokeColor: "#FF0000",
        strokeOpacity: 0.8,
        strokeWeight: 2,
        fillColor: "#FF0000",
        fillOpacity: 0.35,
    });

    editServiceZonePolygon.setMap(editServiceZoneMap);

    if (polygonPoints.length <= 1) {
        return;
    }

    if (moveCamera) {
        var listener = google.maps.event.addListener(editServiceZoneMap, "idle", function () {
            google.maps.event.removeListener(listener);
            editServiceZoneMap.fitBounds(bounds);
        });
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
            var element = $('span[data-valmsg-for="AddCityViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-city-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-city-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditCityViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-city-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-city-form .validation-summary-errors').get(0).scrollIntoView(true);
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