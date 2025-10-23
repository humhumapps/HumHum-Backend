$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-advertisement-dialog').addClass('is-active');
    });

    $("select[name='AddAdvertisementViewModel.AdvertisementType']").change(function () {
        advertisementTypeChanged(this.selectedIndex, "AddAdvertisementViewModel");
    });

    $("select[name='EditAdvertisementViewModel.AdvertisementType']").change(function () {
        advertisementTypeChanged(this.selectedIndex, "EditAdvertisementViewModel");
    });

    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    $("select[name='AddAdvertisementViewModel.StoreId']").select2({
        dropdownAutoWidth: true,
        placeholder: placeholderString,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-advertisement-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Advertisements",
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

    var editTargetedStores = $("select[name='EditAdvertisementViewModel.StoreId']");

    editTargetedStores.select2({
        dropdownAutoWidth: true,
        placeholder: placeholderString,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-advertisement-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Advertisements",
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

    $(document).on("click", ".edit-advertisement-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditAdvertisementViewModel.Id']").val(id);
        $("input[name='EditAdvertisementViewModel.Position']").val(dataDiv.data("position"));
        $("input[name='EditAdvertisementViewModel.Link']").val(dataDiv.data("link"));

        var advertisementType = dataDiv.data("advertisement-type");

        $("select[name='EditAdvertisementViewModel.AdvertisementType'] option[value='" + advertisementType + "']").attr('selected', true);

        if (advertisementType === "Store") {
            var storeIdInput = $(`select[name='EditAdvertisementViewModel.StoreId']`);

            storeIdInput.val(null).trigger('change');

            var selectedStore = dataDiv.data("store-id");

            if (selectedStore !== null && selectedStore !== undefined && selectedStore.length > 0) {
                $.ajax({
                    method: "GET",
                    url: "/Admins/Advertisements",
                    data: {
                        handler: "SelectedStore",
                        selectedStore: selectedStore,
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
        }

        advertisementTypeChanged($("select[name='EditAdvertisementViewModel.AdvertisementType']").get(0).selectedIndex, "EditAdvertisementViewModel");

        var advertisementImageUrl = dataDiv.data("image");

        $("input[name='EditAdvertisementViewModel.ImageUrl']").val(advertisementImageUrl);

        if (advertisementImageUrl !== null && advertisementImageUrl !== undefined && advertisementImageUrl.length > 0) {
            $("#edit-advertisement-form .edit-advertisement-image").attr('src', advertisementImageUrl);
        }

        $('html').addClass('is-clipped');
        $('#edit-advertisement-dialog').addClass('is-active');
    });

    $(".add-advertisement-image").click(function (e) {
        $("#add-advertisement-image-input").click();
    });

    $("#add-advertisement-image-input").change(function () {
        previewImage(this, ".add-advertisement-image");
    });

    $(".edit-advertisement-image").click(function (e) {
        $("#edit-advertisement-image-input").click();
    });

    $("#edit-advertisement-image-input").change(function () {
        previewImage(this, ".edit-advertisement-image");
    });

    $(document).on("click", ".delete-advertisement-button", function () {
        var id = $(this).data("id");

        $("#delete-advertisement-dialog input[name='Id']").val(id);

        $('html').addClass("is-clipped");
        $('#delete-advertisement-dialog').addClass("is-active");
    });
});

function advertisementTypeChanged(selectedIndex, modelName) {
    var linkField = $(`input[name='${modelName}.Link']`).closest(".field");
    var storeIdField = $(`select[name='${modelName}.StoreId']`).closest(".field");

    switch (selectedIndex) {
        case 0:
            linkField.removeClass("is-hidden");
            storeIdField.addClass("is-hidden");
            break;
        case 1:
            linkField.addClass("is-hidden");
            storeIdField.removeClass("is-hidden");
            break;
        default:
            linkField.addClass("is-hidden");
            storeIdField.addClass("is-hidden");
            break;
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
        var scrolledToFirstElement = false;

        var errors = [];

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="AddAdvertisementViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-advertisement-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-advertisement-form .validation-summary-errors').get(0).scrollIntoView(true);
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
        var scrolledToFirstElement = false;

        var errors = [];

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="EditAdvertisementViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-advertisement-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-advertisement-form .validation-summary-errors').get(0).scrollIntoView(true);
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