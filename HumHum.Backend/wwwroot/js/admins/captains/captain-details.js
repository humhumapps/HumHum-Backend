Dropzone.autoDiscover = false;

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

    $("input[name='EditCaptainViewModel.LicensePlateLetters']").on('keyup', function () {
        var separatedText = $(this).val().replace(/\s/g, "").split("").join(" ");
        $(this).val(separatedText);
    });

    $("select[name='EditCaptainViewModel.VehicleBrandId']").change(function () {
        var selectedId = $(this).children(":selected").attr("id");

        if (selectedId === "other-vehicle-brand") {
            $("input[name='EditCaptainViewModel.OtherVehicleBrandName']").closest(".field").removeClass("is-hidden");
        } else {
            $("input[name='EditCaptainViewModel.OtherVehicleBrandName']").closest(".field").addClass("is-hidden");
        }

        vehicleBrandChanged($(this).val());
    });

    $("select[name='EditCaptainViewModel.VehicleModelId']").change(function () {
        var selectedId = $(this).children(":selected").attr("id");

        if (selectedId === "other-vehicle-model") {
            $("input[name='EditCaptainViewModel.OtherVehicleModelName']").closest(".field").removeClass("is-hidden");
        } else {
            $("input[name='EditCaptainViewModel.OtherVehicleModelName']").closest(".field").addClass("is-hidden");
        }
    });

    $("input[name='EditCaptainViewModel.HasSalary']").change(function () {
        hasSalaryDidChange();
    });

    $("#captain-details-form .rateit").rateit();

    setupCitcSelect2Element("select[name='ViewModel.CITCRegionId']", "#captain-details-form", "CITCRegions", null);
    setupCitcSelect2Element("select[name='ViewModel.CITCCityId']", "#captain-details-form", "CITCCities", function () {
        return {
            regionId: $("select[name='ViewModel.CITCRegionId']").val()
        };
    });

    setupCitcSelect2Element("select[name='ViewModel.CITCIdentityTypeId']", "#captain-details-form", "CITCIdentityTypes", null);
    setupCitcSelect2Element("select[name='ViewModel.CITCCarTypeId']", "#captain-details-form", "CITCCarTypes", null);

    var dataDiv = $("#all-captain-data");

    loadShowCITCData(dataDiv);

    setupCitcSelect2Element("select[name='EditCaptainViewModel.CITCRegionId']", "#edit-captain-dialog", "CITCRegions", null);
    setupCitcSelect2Element("select[name='EditCaptainViewModel.CITCCityId']", "#edit-captain-dialog", "CITCCities", function () {
        return {
            regionId: $("select[name='EditCaptainViewModel.CITCRegionId']").val()
        };
    });

    setupCitcSelect2Element("select[name='EditCaptainViewModel.CITCIdentityTypeId']", "#edit-captain-dialog", "CITCIdentityTypes", null);
    setupCitcSelect2Element("select[name='EditCaptainViewModel.CITCCarTypeId']", "#edit-captain-dialog", "CITCCarTypes", null);

    var galleryContainer = $("#show-captain-documents-images");

    galleryContainer.empty();

    const viewer = new Viewer(document.getElementById('image'), {
        inline: true,
        viewed() {
            viewer.zoomTo(1);
        },
    });

    const gallery = new Viewer(document.getElementById('images'));

    var latitude = parseFloat(dataDiv.data("latitude"));
    var longitude = parseFloat(dataDiv.data("longitude"));

    var locationContainer = document.getElementById("show-captain-location-container");
    locationContainer.innerHTML = "";

    if (!Number.isNaN(latitude) && !Number.isNaN(longitude)) {
        locationContainer.parentElement.style.display = "block";

        const captainLocation = { lat: latitude, lng: longitude };
        const map = new google.maps.Map(locationContainer, {
            zoom: 12,
            center: captainLocation,
        });

        new google.maps.Marker({
            position: captainLocation,
            map,
        });
    } else {
        locationContainer.parentElement.style.display = "none";
    }

    $(document).on("click", "#edit-captain-button", function () {
        $("#edit-captain-form")[0].reset();

        var dataDiv = $("#all-captain-data");
        var id = dataDiv.data("id");

        $("input[name='EditCaptainViewModel.Id']").val(id);
        $("input[name='EditCaptainViewModel.Name']").val(dataDiv.data("name"));
        $("input[name='EditCaptainViewModel.Gender']").val([dataDiv.data("gender")]);
        $("input[name='EditCaptainViewModel.MobileNumber']").val(dataDiv.data("mobile-number"));
        $("input[name='EditCaptainViewModel.Email']").val(dataDiv.data("email"));
        $("input[name='EditCaptainViewModel.Password']").val("");
        $("input[name='EditCaptainViewModel.PasswordConfirmation']").val("");
        $("input[name='EditCaptainViewModel.IdNumber']").val(dataDiv.data("id-number"));
        $("input[name='EditCaptainViewModel.SequenceNumber']").val(dataDiv.data("sequence-number"));
        $("input[name='EditCaptainViewModel.LicensePlateLetters']").val(dataDiv.data("license-plate-letters"));
        $("input[name='EditCaptainViewModel.LicensePlateNumbers']").val(dataDiv.data("license-plate-numbers"));

        var birthdate = dataDiv.data("birthdate");

        if (birthdate !== null && birthdate.length > 0) {
            $("input[name='EditCaptainViewModel.Birthdate']").val(birthdate);
        } else {
            $("input[name='EditCaptainViewModel.Birthdate']").val(null);
        }

        var licenseType = dataDiv.data("captain-license-type");

        if (licenseType !== null && licenseType.length > 0) {
            $("select[name='EditCaptainViewModel.LicenseType'] option[value='" + licenseType + "']").attr('selected', true);
        }

        var vehicleLicenseType = dataDiv.data("vehicle-license-type");

        if (vehicleLicenseType !== null && vehicleLicenseType.length > 0) {
            $("select[name='EditCaptainViewModel.VehicleLicenseType'] option[value='" + vehicleLicenseType + "']").attr('selected', true);
        }

        var cityId = dataDiv.data("city-id");
        var accountStatus = dataDiv.data("account-status");
        var companyId = dataDiv.data("company-id");
        var employeeId = dataDiv.data("employee-id");
        var vehicleType = dataDiv.data("vehicle-type");

        $("select[name='EditCaptainViewModel.CityId'] option[value='" + cityId + "']").attr('selected', true);

        $("select[name='EditCaptainViewModel.AccountStatus'] option[value='" + accountStatus + "']").attr('selected', true);

        $("select[name='EditCaptainViewModel.CompanyId'] option[value='" + companyId + "']").attr('selected', true);

        $("select[name='EditCaptainViewModel.EmployeeId'] option[value='" + employeeId + "']").attr('selected', true);

        $("select[name='EditCaptainViewModel.VehicleType'] option[value='" + vehicleType + "']").attr('selected', true);

        var vehicleBrandData = dataDiv.data("vehicle-brand-data");

        if (vehicleBrandData !== null) {
            if (vehicleBrandData.BrandId === null) {
                $("#other-vehicle-brand").attr('selected', true);

                $("input[name='EditCaptainViewModel.OtherVehicleBrandName']").val(vehicleBrandData.BrandName);
                $("input[name='EditCaptainViewModel.OtherVehicleBrandName']").closest(".field").removeClass("is-hidden");
            } else {
                $("select[name='EditCaptainViewModel.VehicleBrandId'] option[value='" + vehicleBrandData.BrandId + "']").attr('selected', true);

                $("input[name='EditCaptainViewModel.OtherVehicleBrandName']").val("");
                $("input[name='EditCaptainViewModel.OtherVehicleBrandName']").closest(".field").addClass("is-hidden");
            }

            vehicleBrandChanged(vehicleBrandData.BrandId);

            if (vehicleBrandData.ModelId === null) {
                $("#other-vehicle-model").attr('selected', true);

                $("input[name='EditCaptainViewModel.OtherVehicleModelName']").val(vehicleBrandData.ModelName);
                $("input[name='EditCaptainViewModel.OtherVehicleModelName']").closest(".field").removeClass("is-hidden");
            } else {
                $("select[name='EditCaptainViewModel.VehicleModelId'] option[value='" + vehicleBrandData.ModelId + "']").attr('selected', true);

                $("input[name='EditCaptainViewModel.OtherVehicleModelName']").val("");
                $("input[name='EditCaptainViewModel.OtherVehicleModelName']").closest(".field").addClass("is-hidden");
            }
        }

        var captainPhotoUrl = dataDiv.data("profile-photo");

        $("input[name='EditCaptainViewModel.ProfilePhotoUrl']").val(captainPhotoUrl);

        if (captainPhotoUrl !== null && captainPhotoUrl !== undefined && captainPhotoUrl.length > 0) {
            $("#edit-captain-form .edit-captain-profile-photo").attr('src', captainPhotoUrl);
        }

        $("input[name='EditCaptainViewModel.HasSalary']").prop("checked", dataDiv.data("has-salary"));
        $("input[name='EditCaptainViewModel.Salary']").val(dataDiv.data("salary"));

        hasSalaryDidChange();

        var sentToTga = dataDiv.data("data-sent-to-tga");

        if (sentToTga === true) {
            $("input[name='EditCaptainViewModel.DeleteCaptainFromTga']").closest(".field").removeClass("is-hidden");
        } else {
            $("input[name='EditCaptainViewModel.DeleteCaptainFromTga']").closest(".field").addClass("is-hidden");
        }

        loadEditCITCData(dataDiv);

        $('html').addClass('is-clipped');
        $('#edit-captain-dialog').addClass('is-active');

        var documentsImages = dataDiv.data("documents");

        setupEditStoreDocumentsImages(documentsImages);
    });

    $(".edit-captain-profile-photo").click(function (e) {
        $("#edit-captain-profile-photo-input").click();
    });

    $("#edit-captain-profile-photo-input").change(function () {
        previewImage(this, ".edit-captain-profile-photo");
    });
});

function hasSalaryDidChange() {
    var hasSalary = $("input[name='EditCaptainViewModel.HasSalary']").prop("checked");

    if (hasSalary === true) {
        $("input[name='EditCaptainViewModel.Salary']").closest(".field").removeClass("is-hidden");
    } else {
        $("input[name='EditCaptainViewModel.Salary']").closest(".field").addClass("is-hidden");
    }
}

function setupEditStoreDocumentsImages(menuImages) {
    if ($("#edit-captain-document-images")[0].dropzone !== undefined) {
        $("#edit-captain-document-images")[0].dropzone.destroy();
    }

    $("input[name='EditCaptainViewModel.DeletedImageUrls']").remove();

    const dropzone = new Dropzone("#edit-captain-document-images", {
        init: function () {
            var dropzoneInstance = this;

            for (var i = 0; i < menuImages.length; i++) {
                var storedFile = {
                    name: "EditCaptainViewModel.CaptainDocumentsImages",
                    accepted: true,
                    status: Dropzone.ADDED,
                    kind: 'image',
                    url: menuImages[i].DocumentFileUrl,
                    crossOrigin: "anonymous"
                };

                dropzoneInstance.emit("addedfile", storedFile);
                dropzoneInstance.emit("thumbnail", storedFile, menuImages[i].DocumentFileUrl);
                dropzoneInstance.emit("complete", storedFile);

                dropzoneInstance.files.push(storedFile);
                //dropzoneInstance.displayExistingFile(storedFile, menuImages[i], null, "anonymous", false);
            }

            dropzoneInstance.on("removedfile", function (file) {
                if (this.disabled) {
                    return;
                }

                if (file.url && file.url.trim().length > 0) {
                    $("<input type='hidden'>").attr({
                        id: 'EditCaptainViewModel.DeletedImageUrls',
                        name: 'EditCaptainViewModel.DeletedImageUrls'
                    }).val(file.url).appendTo('#edit-captain-dialog form');
                }
            });

            //dropzoneInstance.options.maxFiles = dropzoneInstance.options.maxFiles - menuImages.length;
        },
        url: `/Admins/Captains/CaptainDetails`,
        paramName: "EditCaptainViewModel.CaptainDocumentsImages",
        autoProcessQueue: false,
        uploadMultiple: true,
        maxFiles: 40,
        parallelUploads: 2,
        acceptedFiles: '.png, .jpg, .jpeg',
        addRemoveLinks: true,
        errormultiple: function (files, message, xhr) {
            alert('An error occurred please try again later');
            for (var i = 0; i < files.length; i++) {
                files[i].status = Dropzone.QUEUED;
            }
        },
        successmultiple: function (files, response) {
            alert(response.Message);

            if (response.Error === false) {
                window.location.reload();
            } else {
                for (var i = 0; i < files.length; i++) {
                    files[i].status = Dropzone.QUEUED;
                }
            }
        }
    });

    document.querySelector("#edit-captain-dialog button[type=submit]").addEventListener("click", function (e) {
        e.preventDefault();
        e.stopPropagation();

        var validator = $("#edit-captain-dialog form").validate();

        if (!validator.form()) {
            var errors = validator.numberOfInvalids();
            if (errors) {
                validator.errorList[0].element.scrollIntoView(true);
            }

            return;
        }

        onBegin();

        let form = new FormData($('#edit-captain-dialog form')[0])

        var paramName = dropzone.options.paramName;

        dropzone.files.forEach((file, i) => {
            form.append(paramName, file);
        });

        $.ajax({
            url: `/Admins/Captains/CaptainDetails`,
            method: "POST",
            enctype: "multipart/form-data",
            data: form,
            processData: false,
            contentType: false,
            success: function (response) {
                onSuccess(response);
            },
            error: function (response) {
                onFailure(response);
            },
            complete: function (xhr, status) {
                onComplete();
            }
        });
    });
}

function setupCitcSelect2Element(elementSelector, dropdownParentSelector, remoteHandler, getDataCallback) {
    var selectElement = $(elementSelector);

    var isArabic = $("html").attr("dir") === "rtl";
    var lang = isArabic ? "ar" : "en";

    selectElement.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $(dropdownParentSelector),
        ajax: {
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: function (params) {
                var query = {
                    handler: remoteHandler,
                    search: params.term
                }

                if (getDataCallback !== null) {
                    var extraData = getDataCallback();

                    for (var key in extraData) {
                        query[key] = extraData[key];
                    }
                }

                return query;
            },
            processResults: function (data) {
                citcDataItems = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcDataItems.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcDataItems
                };
            }
        }
    });
}

function loadShowCITCData(dataDiv) {
    var citcRegionId = dataDiv.data("citc-region-id");
    var citcCityId = dataDiv.data("citc-city-id");
    var citcIdentityTypeId = dataDiv.data("citc-identity-type-id");
    var citcCarTypeId = dataDiv.data("citc-car-type-id");

    var isArabic = $("html").attr("dir") === "rtl";

    if (citcRegionId !== null && citcRegionId !== undefined && citcRegionId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCRegions",
                search: null,
                id: citcRegionId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcRegionSelect = $("select[name='ViewModel.CITCRegionId']");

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

                editCitcRegionSelect.val(citcRegionId);
            }
        });
    }

    if (citcCityId !== null && citcCityId !== undefined && citcCityId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCCities",
                search: null,
                regionId: citcRegionId,
                id: citcCityId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcCitySelect = $("select[name='ViewModel.CITCCityId']");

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

                editCitcCitySelect.val(citcCityId);
            }
        });
    }

    if (citcIdentityTypeId !== null && citcIdentityTypeId !== undefined && citcIdentityTypeId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCIdentityTypes",
                search: null,
                id: citcIdentityTypeId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcIdentityTypeSelect = $("select[name='ViewModel.CITCIdentityTypeId']");

                for (var i = 0; i < data.length; i++) {
                    var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                    editCitcIdentityTypeSelect.append(option).trigger("change");

                    editCitcIdentityTypeSelect.trigger({
                        type: "select2:select",
                        params: {
                            data: data[i]
                        }
                    });
                }

                editCitcIdentityTypeSelect.val(citcIdentityTypeId);
            }
        });
    }

    if (citcCarTypeId !== null && citcCarTypeId !== undefined && citcCarTypeId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCCarTypes",
                search: null,
                id: citcCarTypeId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcCarTypeSelect = $("select[name='ViewModel.CITCCarTypeId']");

                for (var i = 0; i < data.length; i++) {
                    var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                    editCitcCarTypeSelect.append(option).trigger("change");

                    editCitcCarTypeSelect.trigger({
                        type: "select2:select",
                        params: {
                            data: data[i]
                        }
                    });
                }

                editCitcCarTypeSelect.val(citcCarTypeId);
            }
        });
    }
}

function vehicleBrandChanged(brandId) {
    $("select[name='EditCaptainViewModel.VehicleModelId'] option:first-child").prop('selected', 'selected').change();

    $("select[name='EditCaptainViewModel.VehicleModelId'] option:not(:first-child):not(:last-child)").remove();
    $("input[name='EditCaptainViewModel.OtherVehicleModelName']").closest(".field").addClass("is-hidden");

    if (brandId === null || brandId === undefined || brandId.length < 1) {
        return;
    }

    var vehicleBrandModels = null;

    for (var i = 0; i < vehiclesBrands.length; i++) {
        var vehicleBrand = vehiclesBrands[i];

        if (vehicleBrand.Id == brandId) {
            vehicleBrandModels = vehicleBrand.Models;
            break;
        }
    }

    if (vehicleBrandModels === null) {
        return;
    }

    var vehicleModelSelect = $("select[name='EditCaptainViewModel.VehicleModelId']");

    for (var i = 0; i < vehicleBrandModels.length; i++) {
        var vehicleModel = vehicleBrandModels[i];

        var vehicleModelOption = new Option(vehicleModel.Name, vehicleModel.Id, false, false);

        vehicleModelSelect.get(0).options.add(vehicleModelOption, i + 1);
    }
}

function loadEditCITCData(dataDiv) {
    var citcRegionId = dataDiv.data("citc-region-id");
    var citcCityId = dataDiv.data("citc-city-id");
    var citcIdentityTypeId = dataDiv.data("citc-identity-type-id");
    var citcCarTypeId = dataDiv.data("citc-car-type-id");

    var isArabic = $("html").attr("dir") === "rtl";

    if (citcRegionId !== null && citcRegionId !== undefined && citcRegionId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCRegions",
                search: null,
                id: citcRegionId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcRegionSelect = $("select[name='EditCaptainViewModel.CITCRegionId']");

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

                editCitcRegionSelect.val(citcRegionId);
            }
        });
    }

    if (citcCityId !== null && citcCityId !== undefined && citcCityId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCCities",
                search: null,
                regionId: citcRegionId,
                id: citcCityId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcCitySelect = $("select[name='EditCaptainViewModel.CITCCityId']");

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

                editCitcCitySelect.val(citcCityId);
            }
        });
    }

    if (citcIdentityTypeId !== null && citcIdentityTypeId !== undefined && citcIdentityTypeId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCIdentityTypes",
                search: null,
                id: citcIdentityTypeId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcIdentityTypeSelect = $("select[name='EditCaptainViewModel.CITCIdentityTypeId']");

                for (var i = 0; i < data.length; i++) {
                    var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                    editCitcIdentityTypeSelect.append(option).trigger("change");

                    editCitcIdentityTypeSelect.trigger({
                        type: "select2:select",
                        params: {
                            data: data[i]
                        }
                    });
                }

                editCitcIdentityTypeSelect.val(citcIdentityTypeId);
            }
        });
    }

    if (citcCarTypeId !== null && citcCarTypeId !== undefined && citcCarTypeId.length > 0) {
        $.ajax({
            method: "GET",
            url: "/Admins/Captains/CaptainDetails",
            data: {
                handler: "CITCCarTypes",
                search: null,
                id: citcCarTypeId
            }
        }).then(function (data) {
            if (data !== null && data !== undefined && data.length > 0) {
                var editCitcCarTypeSelect = $("select[name='EditCaptainViewModel.CITCCarTypeId']");

                for (var i = 0; i < data.length; i++) {
                    var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                    editCitcCarTypeSelect.append(option).trigger("change");

                    editCitcCarTypeSelect.trigger({
                        type: "select2:select",
                        params: {
                            data: data[i]
                        }
                    });
                }

                editCitcCarTypeSelect.val(citcCarTypeId);
            }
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

function onSuccess(response) {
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
            var element = $('span[data-valmsg-for="EditCaptainViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-captain-form .validation-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-captain-form .validation-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onFailure(response) {
    window.location.reload();
}

function onComplete() {
    $(this).find(":input").prop("disabled", false);
    $(".button[type='submit']").removeClass("is-loading");
}

function previewImage(uploader, selector) {
    if (uploader.files && uploader.files[0]) {
        $(selector).attr('src',
            window.URL.createObjectURL(uploader.files[0]));
    }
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