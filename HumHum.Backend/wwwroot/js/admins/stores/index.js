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

    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-store-dialog').addClass('is-active');

        setupAddMenuImages();
    });

    $("#import-products-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#import-products-dialog').addClass('is-active');
    });

    $("#export-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#export-stores-dialog').addClass('is-active');
    });

    $("#page-size-select,#contracted-stores-select,#active-stores-select,#sort-stores-select").change(function () {
        $("#page-handler-input").val("");

        this.form.submit();
    });

    $("#show-store-rating").rateit();

    $(document).on("click", ".show-store-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        var isArabic = $("html").attr("dir") === "rtl";

        var storesCategoriesElement = $("#show-stores-categories");

        var storesCategories = dataDiv.data("stores-categories");

        if (storesCategories !== null && storesCategories !== undefined && storesCategories.length > 0) {
            var categoriesValue = storesCategories.map(function (storeCategory) {
                return isArabic ? storeCategory.ArabicName : storeCategory.EnglishName;
            }).join(" - ");

            storesCategoriesElement.val(categoriesValue);
        } else {
            storesCategoriesElement.val("");
        }

        $("input[name='ShowStoreViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='ShowStoreViewModel.EnglishName']").val(dataDiv.data("english-name"));
        $("input[name='ShowStoreViewModel.MinimumOrderAmount']").val(dataDiv.data("minimum-order-amount"));
        $("input[name='ShowStoreViewModel.CommissionAmount']").val(dataDiv.data("commission-amount"));
        $("input[name='ShowStoreViewModel.IsActive']").prop("checked", dataDiv.data("is-active") === "True");
        $("input[name='ShowStoreViewModel.IsCashOnly']").prop("checked", dataDiv.data("is-cash-only") === "True");

        $("#show-store-rating").rateit("value", dataDiv.data("rating"));

        $("input[name='ShowStoreViewModel.Wallet']").val(dataDiv.data("wallet"));

        var commissionType = dataDiv.data("commission-type");

        if (commissionType !== undefined && commissionType !== null && commissionType.length > 0) {
            $("select[name='ShowStoreViewModel.CommissionType'] option[value='" + commissionType + "']").attr('selected', true);

            $("select[name='ShowStoreViewModel.CommissionType']").closest(".field.is-grouped").show();
        } else {
            $("select[name='ShowStoreViewModel.CommissionType']").closest(".field.is-grouped").hide();
        }

        $("input[name='ShowStoreViewModel.AddToTopList']").prop("checked", dataDiv.data("add-to-top-list") === "True");
        $("input[name='ShowStoreViewModel.TopListPosition']").val(dataDiv.data("top-list-position"));
        $("input[name='ShowStoreViewModel.Email']").val(dataDiv.data("email"));

        addToTopListChanged("ShowStoreViewModel");

        var storePhotoUrl = dataDiv.data("image");

        $("input[name='ShowStoreViewModel.ImageUrl']").val(storePhotoUrl);

        if (storePhotoUrl !== null && storePhotoUrl !== undefined && storePhotoUrl.length > 0) {
            $("#show-store-form .show-store-image").attr('src', storePhotoUrl);
        }

        var galleryContainer = $("#show-menu-images");

        galleryContainer.empty();

        var menuImages = dataDiv.data("menu-images");

        if (menuImages.length > 0) {
            for (var i = 0; i < menuImages.length; i++) {
                var menuImage = menuImages[i];

                var listItemTag = document.createElement("li");
                listItemTag.setAttribute("class", "tile is-parent is-3");

                var imageTag = document.createElement("img");
                imageTag.setAttribute("src", menuImage);

                listItemTag.appendChild(imageTag);
                galleryContainer.append(listItemTag);
            }

            var viewer = new Viewer(document.getElementById('image'), {
                inline: true,
                viewed() {
                    viewer.zoomTo(1);
                },
            });

            var gallery = new Viewer(document.getElementById('show-menu-images'));
        }

        $('html').addClass('is-clipped');
        $('#show-store-dialog').addClass('is-active');
    });

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    $("select[name='AddStoreViewModel.StoresCategories']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-store-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores",
            data: function (params) {
                var query = {
                    handler: "StoresCategories",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang,
                }

                return query;
            }
        }
    });

    $("select[name='AddStoreViewModel.CommissionType']").change(function () {
        commissionTypeChange("AddStoreViewModel");
    });

    commissionTypeChange("AddStoreViewModel");

    var editStoresCategories = $("select[name='EditStoreViewModel.StoresCategories']");

    editStoresCategories.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-store-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores",
            data: function (params) {
                var query = {
                    handler: "StoresCategories",
                    search: params.term,
                    page: params.page || 1,
                    pageSize: 50,
                    lang: lang
                }

                return query;
            }
        }
    });

    $("select[name='EditStoreViewModel.CommissionType']").change(function () {
        commissionTypeChange("EditStoreViewModel");
    });

    $("input[name='ShowStoreViewModel.AddToTopList']").change(function () {
        addToTopListChanged("ShowStoreViewModel");
    });

    $("input[name='AddStoreViewModel.AddToTopList']").change(function () {
        addToTopListChanged("AddStoreViewModel");
    });

    $("input[name='EditStoreViewModel.AddToTopList']").change(function () {
        addToTopListChanged("EditStoreViewModel");
    });

    $(document).on("click", ".edit-store-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditStoreViewModel.Id']").val(id);
        $("input[name='EditStoreViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='EditStoreViewModel.EnglishName']").val(dataDiv.data("english-name"));
        $("input[name='EditStoreViewModel.MinimumOrderAmount']").val(dataDiv.data("minimum-order-amount"));
        $("input[name='EditStoreViewModel.CommissionAmount']").val(dataDiv.data("commission-amount"));
        $("input[name='EditStoreViewModel.IsActive']").prop("checked", dataDiv.data("is-active") === "True");
        $("input[name='EditStoreViewModel.IsCashOnly']").prop("checked", dataDiv.data("is-cash-only") === "True");

        var commissionType = dataDiv.data("commission-type");

        if (commissionType !== undefined && commissionType !== null && commissionType.length > 0) {
            $("select[name='EditStoreViewModel.CommissionType'] option[value='" + commissionType + "']").attr('selected', true);
        }

        commissionTypeChange("EditStoreViewModel");

        $("input[name='EditStoreViewModel.AddToTopList']").prop("checked", dataDiv.data("add-to-top-list") === "True");
        $("input[name='EditStoreViewModel.TopListPosition']").val(dataDiv.data("top-list-position"));
        $("input[name='EditStoreViewModel.Email']").val(dataDiv.data("email"));

        addToTopListChanged("EditStoreViewModel");

        var storePhotoUrl = dataDiv.data("image");

        $("input[name='EditStoreViewModel.ImageUrl']").val(storePhotoUrl);

        if (storePhotoUrl !== null && storePhotoUrl !== undefined && storePhotoUrl.length > 0) {
            $("#edit-store-form .edit-store-image").attr('src', storePhotoUrl);
        }

        $('html').addClass('is-clipped');
        $('#edit-store-dialog').addClass('is-active');

        var menuImages = dataDiv.data("menu-images");

        setupEditStoreDocumentsImages(menuImages);

        editStoresCategories.val(null).trigger('change');

        var selectedStoresCategories = dataDiv.data("stores-categories").map(function (s) {
            return s.Id;
        });

        if (selectedStoresCategories !== null && selectedStoresCategories !== undefined && selectedStoresCategories.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Stores",
                data: {
                    handler: "SelectedStoresCategories",
                    selectedStoresCategories: JSON.stringify(selectedStoresCategories),
                    lang: lang
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(data[i].text, data[i].id, true, true);

                        editStoresCategories.append(option).trigger("change");

                        editStoresCategories.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }
                }
            });
        }
    });

    $(".add-store-image").click(function (e) {
        $("#add-store-image-input").click();
    });

    $("#add-store-image-input").change(function () {
        previewImage(this, ".add-store-image");
    });

    $(".edit-store-image").click(function (e) {
        $("#edit-store-image-input").click();
    });

    $("#edit-store-image-input").change(function () {
        previewImage(this, ".edit-store-image");
    });

    $(document).on("click", ".delete-store-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-store-dialog input[name='Id']").val(id);
        $("#deleted-store-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-store-dialog').addClass("is-active");
    });

    $("#import-products-dialog input[type='file']").change(function () {
        if (this.files && this.files.length > 0) {
            var fileName = $(this).siblings(".file-name").first();
            fileName.text(this.files[0].name);
        }
    });
});

function commissionTypeChange(viewModelName) {
    var selectedIndex = $(`select[name='${viewModelName}.CommissionType']`).get().selectedIndex;

    if (selectedIndex === undefined || selectedIndex === null) {
        return;
    } else if (selectedIndex === 0) {
        $(`input[name=${viewModelName}.CommissionAmount']`).removeAttr("max");
    } else {
        $(`input[name='${viewModelName}.CommissionAmount']`).attr("max", 100);
    }
}

function addToTopListChanged(viewModelName) {
    var addToTopList = $(`input[name='${viewModelName}.AddToTopList']`).prop("checked");

    if (addToTopList === true) {
        $(`input[name='${viewModelName}.TopListPosition']`).closest(".field").removeClass("is-hidden");
    } else {
        $(`input[name='${viewModelName}.TopListPosition']`).closest(".field").addClass("is-hidden");
    }
}

function setupAddMenuImages() {
    if ($("#add-menu-images")[0].dropzone !== undefined) {
        $("#add-menu-images")[0].dropzone.destroy();
    }

    const dropzone = new Dropzone("#add-menu-images", {
        url: "/Admins/Stores/Index?handler=add",
        paramName: "AddStoreViewModel.MenuImages",
        autoProcessQueue: false,
        uploadMultiple: true,
        maxFiles: 100,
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

    document.querySelector("#add-store-dialog button[type=submit]").addEventListener("click", function (e) {
        e.preventDefault();
        e.stopPropagation();

        var validator = $("#add-store-dialog form").validate();

        if (!validator.form()) {
            var errors = validator.numberOfInvalids();
            if (errors) {
                validator.errorList[0].element.scrollIntoView(true);
            }

            return;
        }

        onBegin();

        let form = new FormData($('#add-store-dialog form')[0])

        var paramName = dropzone.options.paramName;

        dropzone.files.forEach((file, i) => {
            form.append(paramName, file);
        });

        $.ajax({
            url: "/Admins/Stores/Index?handler=add",
            method: "POST",
            enctype: "multipart/form-data",
            data: form,
            processData: false,
            contentType: false,
            success: function (response) {
                onAddSuccess(response);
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

function setupEditStoreDocumentsImages(menuImages) {
    if ($("#edit-menu-images")[0].dropzone !== undefined) {
        $("#edit-menu-images")[0].dropzone.destroy();
    }

    $("input[name='EditStoreViewModel.DeletedImageUrls']").remove();

    const dropzone = new Dropzone("#edit-menu-images", {
        init: function () {
            var dropzoneInstance = this;

            for (var i = 0; i < menuImages.length; i++) {
                var storedFile = {
                    name: "EditStoreViewModel.MenuImages",
                    accepted: true,
                    status: Dropzone.ADDED,
                    kind: 'image',
                    url: menuImages[i],
                    crossOrigin: "anonymous"
                };

                dropzoneInstance.emit("addedfile", storedFile);
                dropzoneInstance.emit("thumbnail", storedFile, menuImages[i]);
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
                        id: 'EditStoreViewModel.DeletedImageUrls',
                        name: 'EditStoreViewModel.DeletedImageUrls'
                    }).val(file.url).appendTo('#edit-store-dialog form');
                }
            });

            //dropzoneInstance.options.maxFiles = dropzoneInstance.options.maxFiles - menuImages.length;
        },
        url: "/Admins/Stores/Index?handler=edit",
        paramName: "EditStoreViewModel.MenuImages",
        autoProcessQueue: false,
        uploadMultiple: true,
        maxFiles: 100,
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

    document.querySelector("#edit-store-dialog button[type=submit]").addEventListener("click", function (e) {
        e.preventDefault();
        e.stopPropagation();

        var validator = $("#edit-store-dialog form").validate();

        if (!validator.form()) {
            var errors = validator.numberOfInvalids();
            if (errors) {
                validator.errorList[0].element.scrollIntoView(true);
            }

            return;
        }

        onBegin();

        let form = new FormData($('#edit-store-dialog form')[0])

        var paramName = dropzone.options.paramName;

        dropzone.files.forEach((file, i) => {
            form.append(paramName, file);
        });

        $.ajax({
            url: "/Admins/Stores/Index?handler=edit",
            method: "POST",
            enctype: "multipart/form-data",
            data: form,
            processData: false,
            contentType: false,
            success: function (response) {
                onEditSuccess(response);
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
            var element = $('span[data-valmsg-for="AddStoreViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-store-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-store-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditStoreViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-store-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-store-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onImportProductsSuccess(response) {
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
            var element = $('span[data-valmsg-for="ImportProductsViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#import-products-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#import-products-form .validation-summary-errors').get(0).scrollIntoView(true);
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