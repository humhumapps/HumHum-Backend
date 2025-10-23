var addBranchEssalyVendors = [];
var editBranchEssalyVendors = [];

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

    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-branch-dialog').addClass('is-active');
    });

    $("#city-select").change(function () {
        this.form.submit();
    });

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    var isArabic = lang == "ar";

    $("select[name='AddBranchViewModel.EssalyVendorId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-branch-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Branches",
            data: function (params) {
                var query = {
                    handler: "EssalyVendors",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                addBranchEssalyVendors = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        addBranchEssalyVendors.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].Name
                        });
                    }
                }

                return {
                    results: addBranchEssalyVendors
                };
            }
        }
    });

    $("select[name='AddBranchViewModel.EssalyVendorId']").change(function () {
        var selectedId = $(this).val();

        for (var i = 0; i < addBranchEssalyVendors.length; i++) {
            if (selectedId === addBranchEssalyVendors[i].Id) {
                $("input[name='AddBranchViewModel.EssalyVendorName']").val(addBranchEssalyVendors[i].Name);
                $("input[name='AddBranchViewModel.EssalyVendorNameAr']").val(addBranchEssalyVendors[i].NameAr);
            }
        }
    });

    $("select[name='EditBranchViewModel.EssalyVendorId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-branch-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Branches",
            data: function (params) {
                var query = {
                    handler: "EssalyVendors",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                editBranchEssalyVendors = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        editBranchEssalyVendors.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].Name
                        });
                    }
                }

                return {
                    results: editBranchEssalyVendors
                };
            }
        }
    });

    $("select[name='EditBranchViewModel.EssalyVendorId']").change(function () {
        var selectedId = $(this).val();

        for (var i = 0; i < editBranchEssalyVendors.length; i++) {
            if (selectedId === editBranchEssalyVendors[i].Id) {
                $("input[name='EditBranchViewModel.EssalyVendorName']").val(editBranchEssalyVendors[i].Name);
                $("input[name='EditBranchViewModel.EssalyVendorNameAr']").val(editBranchEssalyVendors[i].NameAr);
            }
        }
    });

    $("#add-work-schedules").change(function () {
        var workScheduleId = $(this).val();

        if (workScheduleId === null || workScheduleId.length < 1) {
            return;
        }

        for (var i = 0; i < workScheduleCategories.length; i++) {
            var workSchedule = workScheduleCategories[i];

            if (workSchedule.Id == workScheduleId) {
                setDayWorkSchedule("AddBranchViewModel", "Saturday", workSchedule.Saturday);
                setDayWorkSchedule("AddBranchViewModel", "Sunday", workSchedule.Sunday);
                setDayWorkSchedule("AddBranchViewModel", "Monday", workSchedule.Monday);
                setDayWorkSchedule("AddBranchViewModel", "Tuesday", workSchedule.Tuesday);
                setDayWorkSchedule("AddBranchViewModel", "Wednesday", workSchedule.Wednesday);
                setDayWorkSchedule("AddBranchViewModel", "Thursday", workSchedule.Thursday);
                setDayWorkSchedule("AddBranchViewModel", "Friday", workSchedule.Friday);
            }
        }
    });

    $("#edit-work-schedules").change(function () {
        var workScheduleId = $(this).val();

        if (workScheduleId === null || workScheduleId.length < 1) {
            return;
        }

        for (var i = 0; i < workScheduleCategories.length; i++) {
            var workSchedule = workScheduleCategories[i];

            if (workSchedule.Id == workScheduleId) {
                setDayWorkSchedule("EditBranchViewModel", "Saturday", workSchedule.Saturday);
                setDayWorkSchedule("EditBranchViewModel", "Sunday", workSchedule.Sunday);
                setDayWorkSchedule("EditBranchViewModel", "Monday", workSchedule.Monday);
                setDayWorkSchedule("EditBranchViewModel", "Tuesday", workSchedule.Tuesday);
                setDayWorkSchedule("EditBranchViewModel", "Wednesday", workSchedule.Wednesday);
                setDayWorkSchedule("EditBranchViewModel", "Thursday", workSchedule.Thursday);
                setDayWorkSchedule("EditBranchViewModel", "Friday", workSchedule.Friday);
            }
        }
    });

    $("#add-branch-dialog [data-day-of-week]").change(function () {
        var dayofWeek = $(this).data("day-of-week");
        var selectedIndex = $(this).get(0).selectedIndex;

        workScheduleTypeChanged("AddBranchViewModel", dayofWeek, selectedIndex);
    });

    $("#edit-branch-dialog [data-day-of-week]").change(function () {
        var dayofWeek = $(this).data("day-of-week");
        var selectedIndex = $(this).get(0).selectedIndex;

        workScheduleTypeChanged("EditBranchViewModel", dayofWeek, selectedIndex);
    });

    $("select[name='AddBranchViewModel.OrdersReceivingPlatform']").change(function () {
        var selectedValue = $(this).val();

        ordersReceivingPlatformChanged("AddBranchViewModel", selectedValue);
    });

    $("select[name='EditBranchViewModel.OrdersReceivingPlatform']").change(function () {
        var selectedValue = $(this).val();

        ordersReceivingPlatformChanged("EditBranchViewModel", selectedValue);
    });

    $('#add-branch-location-container').locationpicker({
        location: {
            latitude: 24.7135517,
            longitude: 46.6752957
        },
        radius: 300,
        zoom: 10,
        enableAutocomplete: true,
        onchanged: function (currentLocation, radius, isMarkerDropped) {
            $('input[name="AddBranchViewModel.Latitude"]').val(currentLocation.latitude);
            $('input[name="AddBranchViewModel.Longitude"]').val(currentLocation.longitude);
        },
        scrollwheel: false,
        inputBinding: {
            latitudeInput: $("#add-branch-latitude"),
            longitudeInput: $("#add-branch-longitude"),
            locationNameInput: $("input[name='AddBranchViewModel.Address']")
        }
    });

    $(document).on("click", ".show-branch-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='ShowViewModel.Id']").val(id);
        $("input[name='ShowViewModel.Address']").val(dataDiv.data("branch-address"));
        $("input[name='ShowViewModel.IsAvailable']").prop("checked", dataDiv.data("is-available") === "True");

        $("input[name='ShowViewModel.Employee.Name']").val(dataDiv.data("employee-name"));
        $("input[name='EssalyVendorName']").val(dataDiv.data(isArabic ? "essaly-vendor-arabic-name" : "essaly-vendor-english-name"));

        var latitude = parseFloat(dataDiv.data("branch-latitude"));
        var longitude = parseFloat(dataDiv.data("branch-longitude"));

        if (!Number.isNaN(latitude) && !Number.isNaN(longitude)) {
            $('#show-branch-latitude').val(latitude);
            $('#show-branch-longitude').val(longitude)

            setShowBranchLocation(latitude, longitude);
        }

        var workSchedule = dataDiv.data("work-schedule");

        if (workSchedule !== undefined && workSchedule !== null) {
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Saturday", workSchedule.Saturday);
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Sunday", workSchedule.Sunday);
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Monday", workSchedule.Monday);
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Tuesday", workSchedule.Tuesday);
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Wednesday", workSchedule.Wednesday);
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Thursday", workSchedule.Thursday);
            setDayWorkSchedule("ShowViewModel.WorkSchedule", "Friday", workSchedule.Friday);
        }

        var ordersReceivingPlatform = dataDiv.data("orders-receiving-platform");

        $("select[name='ShowViewModel.OrdersReceivingPlatform'] option[value='" + ordersReceivingPlatform + "']").attr('selected', true);
        $("input[name='ShowViewModel.ExternalBranchId']").val(dataDiv.data("external-branch-id"));

        ordersReceivingPlatformChanged("ShowViewModel", ordersReceivingPlatform);

        $('html').addClass('is-clipped');
        $('#show-branch-dialog').addClass('is-active');
    });

    $(document).on("click", ".edit-branch-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditBranchViewModel.Id']").val(id);
        $("input[name='EditBranchViewModel.Address']").val(dataDiv.data("branch-address"));
        $("input[name='EditBranchViewModel.IsAvailable']").prop("checked", dataDiv.data("is-available") === "True");

        var employeeId = dataDiv.data("employee-id");

        if (employeeId !== undefined && employeeId !== null && employeeId.length > 0) {
            $("select[name='EditBranchViewModel.EmployeeId'] option[value='" + employeeId + "']").attr('selected', true);
        }

        var essalyVendorId = dataDiv.data("essaly-vendor-id");
        var essalyVendorEnglishName = dataDiv.data("essaly-vendor-english-name");
        var essalyVendorArabicName = dataDiv.data("essaly-vendor-arabic-name");

        $("select[name='EditBranchViewModel.EssalyVendorId']").val(essalyVendorId);
        $("input[name='EditBranchViewModel.EssalyVendorName']").val(essalyVendorEnglishName);
        $("input[name='EditBranchViewModel.EssalyVendorNameAr']").val(essalyVendorArabicName);

        if (isArabic) {
            $("select[name='EditBranchViewModel.EssalyVendorId']").text(essalyVendorArabicName);
        } else {
            $("select[name='EditBranchViewModel.EssalyVendorId']").text(essalyVendorEnglishName);
        }

        var latitude = parseFloat(dataDiv.data("branch-latitude"));
        var longitude = parseFloat(dataDiv.data("branch-longitude"));

        if (!Number.isNaN(latitude) && !Number.isNaN(longitude)) {
            setEditBranchLocation(latitude, longitude);
        }

        var workSchedule = dataDiv.data("work-schedule");

        if (workSchedule !== undefined && workSchedule !== null) {
            setDayWorkSchedule("EditBranchViewModel", "Saturday", workSchedule.Saturday);
            setDayWorkSchedule("EditBranchViewModel", "Sunday", workSchedule.Sunday);
            setDayWorkSchedule("EditBranchViewModel", "Monday", workSchedule.Monday);
            setDayWorkSchedule("EditBranchViewModel", "Tuesday", workSchedule.Tuesday);
            setDayWorkSchedule("EditBranchViewModel", "Wednesday", workSchedule.Wednesday);
            setDayWorkSchedule("EditBranchViewModel", "Thursday", workSchedule.Thursday);
            setDayWorkSchedule("EditBranchViewModel", "Friday", workSchedule.Friday);
        }

        var ordersReceivingPlatform = dataDiv.data("orders-receiving-platform");

        $("select[name='EditBranchViewModel.OrdersReceivingPlatform'] option[value='" + ordersReceivingPlatform + "']").attr('selected', true);
        $("input[name='EditBranchViewModel.ExternalBranchId']").val(dataDiv.data("external-branch-id"));

        ordersReceivingPlatformChanged("EditBranchViewModel", ordersReceivingPlatform);

        $('html').addClass('is-clipped');
        $('#edit-branch-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-branch-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var address = dataDiv.data("address");

        $("#delete-branch-dialog input[name='Id']").val(id);
        $("#deleted-branch-name").text(address);

        $('html').addClass("is-clipped");
        $('#delete-branch-dialog').addClass("is-active");
    });
});

function setDayWorkSchedule(viewModelName, dayOfWeek, workSchedule) {
    if (workSchedule !== undefined && workSchedule !== null) {
        $(`select[name='${viewModelName}.${dayOfWeek}.ScheduleType'] option`)[workSchedule.ScheduleType + 1].selected = true;

        workScheduleTypeChanged(viewModelName, dayOfWeek, workSchedule.ScheduleType + 1);

        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftStart']`).val(getDate(workSchedule.FirstShiftStart));
        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftEnd']`).val(getDate(workSchedule.FirstShiftEnd));
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftStart']`).val(getDate(workSchedule.SecondShiftStart));
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftEnd']`).val(getDate(workSchedule.SecondShiftEnd));
    } else {
        $(`select[name='${viewModelName}.${dayOfWeek}.ScheduleType']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftStart']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftEnd']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftStart']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftEnd']`).val("");
    }
}

function getDate(dateValue) {
    if (dateValue === undefined || dateValue === null || dateValue.length < 1) {
        return null;
    }

    var formattedDate = moment.utc(dateValue).format('HH:mm');

    return formattedDate;
}

function workScheduleTypeChanged(viewModelName, dayOfWeek, selectedIndex) {
    var firstShiftStartField = $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftStart']`).closest(".field");
    var firstShiftEndField = $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftEnd']`).closest(".field");
    var secondShiftStartField = $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftStart']`).closest(".field");
    var secondShiftEndField = $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftEnd']`).closest(".field");

    switch (selectedIndex) {
        case 1:
            firstShiftStartField.removeClass("is-hidden");
            firstShiftEndField.removeClass("is-hidden");

            secondShiftStartField.addClass("is-hidden");
            secondShiftEndField.addClass("is-hidden");
            break;
        case 2:
            firstShiftStartField.removeClass("is-hidden");
            firstShiftEndField.removeClass("is-hidden");

            secondShiftStartField.removeClass("is-hidden");
            secondShiftEndField.removeClass("is-hidden");
            break;
        default:
            firstShiftStartField.addClass("is-hidden");
            firstShiftEndField.addClass("is-hidden");

            secondShiftStartField.addClass("is-hidden");
            secondShiftEndField.addClass("is-hidden");
            break;
    }
}

function ordersReceivingPlatformChanged(viewModelName, selectedValue) {
    var externalBranchIdField = $(`input[name='${viewModelName}.ExternalBranchId']`).closest(".field");

    if (selectedValue === "Grubtech") {
        externalBranchIdField.removeClass("is-hidden");
    } else {
        externalBranchIdField.addClass("is-hidden");
    }
}

function setShowBranchLocation(latitude, longitude) {
    const branchLocation = { lat: latitude, lng: longitude };
    const map = new google.maps.Map(document.getElementById("show-branch-location-container"), {
        zoom: 12,
        center: branchLocation,
    });

    new google.maps.Marker({
        position: branchLocation,
        map,
    });
}

function setEditBranchLocation(latitude, longitude) {
    $('input[name="EditBranchViewModel.Latitude"]').val(latitude);
    $('input[name="EditBranchViewModel.Longitude"]').val(longitude);

    $('#edit-branch-location-container').locationpicker({
        location: {
            latitude: latitude,
            longitude: longitude
        },
        radius: 300,
        zoom: 12,
        enableAutocomplete: true,
        onchanged: function (currentLocation, radius, isMarkerDropped) {
            $('input[name="EditBranchViewModel.Latitude"]').val(currentLocation.latitude);
            $('input[name="EditBranchViewModel.Longitude"]').val(currentLocation.longitude);
        },
        scrollwheel: false,
        inputBinding: {
            latitudeInput: $("#edit-branch-latitude"),
            longitudeInput: $("#edit-branch-longitude"),
            locationNameInput: $("input[name='EditBranchViewModel.Address']")
        }
    });
}

function getDate(dateValue) {
    if (dateValue === undefined || dateValue === null || dateValue.length < 1) {
        return null;
    }

    var formattedDate = moment.utc(dateValue).format('HH:mm');

    return formattedDate;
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
            var element = $('span[data-valmsg-for="AddBranchViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-branch-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-branch-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditBranchViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-branch-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-branch-form .validation-summary-errors').get(0).scrollIntoView(true);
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