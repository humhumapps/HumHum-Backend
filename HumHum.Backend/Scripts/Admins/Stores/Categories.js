$(document).ready(function () {
    var lang = $("html").attr("dir") === "rtl" ? "ar" : "en";

    var isArabic = lang == "ar";

    var addCitcAuthoritySelect = $("select[name='AddStoreCategoryViewModel.CITCAuthorityId']");

    addCitcAuthoritySelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-store-category-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Categories",
            data: function (params) {
                var query = {
                    handler: "CITCAuthorities",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                citcAuthorities = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcAuthorities.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcAuthorities
                };
            }
        }
    });

    $("select[name='AddStoreCategoryViewModel.CITCCategoryId']").select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#add-store-category-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Categories",
            data: function (params) {
                var query = {
                    handler: "CITCCategories",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                citcCategories = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcCategories.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcCategories
                };
            }
        }
    });

    var editCitcAuthoritySelect = $("select[name='EditStoreCategoryViewModel.CITCAuthorityId']");

    editCitcAuthoritySelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-store-category-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Categories",
            data: function (params) {
                var query = {
                    handler: "CITCAuthorities",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                citcAuthorities = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcAuthorities.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcAuthorities
                };
            }
        }
    });

    var editCitcCategorySelect = $("select[name='EditStoreCategoryViewModel.CITCCategoryId']");

    editCitcCategorySelect.select2({
        dropdownAutoWidth: true,
        allowClear: true,
        dir: $("html").attr("dir"),
        language: lang,
        dropdownParent: $("#edit-store-category-dialog"),
        ajax: {
            method: "GET",
            url: "/Admins/Stores/Categories",
            data: function (params) {
                var query = {
                    handler: "CITCCategories",
                    search: params.term
                }

                return query;
            },
            processResults: function (data) {
                citcCategories = [];

                if (data != null && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        citcCategories.push({
                            id: data[i].Id,
                            text: isArabic ? data[i].NameAr : data[i].NameEn
                        });
                    }
                }

                return {
                    results: citcCategories
                };
            }
        }
    });

    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-store-category-dialog').addClass('is-active');
    });

    $(document).on("click", ".edit-store-category-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditStoreCategoryViewModel.Id']").val(id);
        $("input[name='EditStoreCategoryViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='EditStoreCategoryViewModel.EnglishName']").val(dataDiv.data("english-name"));
        $("input[name='EditStoreCategoryViewModel.Position']").val(dataDiv.data("position"));
        $("input[name='EditStoreCategoryViewModel.IsActive']").prop("checked", dataDiv.data("is-active") === "True");

        var storeCategoryPhotoUrl = dataDiv.data("image");

        $("input[name='EditStoreCategoryViewModel.ImageUrl']").val(storeCategoryPhotoUrl);

        if (storeCategoryPhotoUrl !== null && storeCategoryPhotoUrl !== undefined && storeCategoryPhotoUrl.length > 0) {
            $("#edit-store-category-form .edit-store-category-image").attr('src', storeCategoryPhotoUrl);
        }

        var citcAuthorityId = dataDiv.data("citc-authority-id");
        var citcCategoryId = dataDiv.data("citc-category-id");

        if (citcAuthorityId !== null && citcAuthorityId !== undefined && citcAuthorityId.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Stores/Categories",
                data: {
                    handler: "CITCAuthorities",
                    search: null,
                    id: citcAuthorityId
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                        editCitcAuthoritySelect.append(option).trigger("change");

                        editCitcAuthoritySelect.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }

                    editCitcAuthoritySelect.val(citcAuthorityId);
                }
            });
        }

        if (citcCategoryId !== null && citcCategoryId !== undefined && citcCategoryId.length > 0) {
            $.ajax({
                method: "GET",
                url: "/Admins/Stores/Categories",
                data: {
                    handler: "CITCCategories",
                    search: null,
                    id: citcCategoryId
                }
            }).then(function (data) {
                if (data !== null && data !== undefined && data.length > 0) {
                    for (var i = 0; i < data.length; i++) {
                        var option = new Option(isArabic ? data[i].NameAr : data[i].NameEn, data[i].Id, true, true);

                        editCitcCategorySelect.append(option).trigger("change");

                        editCitcCategorySelect.trigger({
                            type: "select2:select",
                            params: {
                                data: data[i]
                            }
                        });
                    }

                    editCitcCategorySelect.val(citcCategoryId);
                }
            });
        }

        $('html').addClass('is-clipped');
        $('#edit-store-category-dialog').addClass('is-active');
    });

    $(".add-store-category-image").click(function (e) {
        $("#add-store-category-image-input").click();
    });

    $("#add-store-category-image-input").change(function () {
        previewImage(this, ".add-store-category-image");
    });

    $(".edit-store-category-image").click(function (e) {
        $("#edit-store-category-image-input").click();
    });

    $("#edit-store-category-image-input").change(function () {
        previewImage(this, ".edit-store-category-image");
    });

    $(document).on("click", ".delete-store-category-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-store-category-dialog input[name='Id']").val(id);
        $("#deleted-store-category-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-store-category-dialog').addClass("is-active");
    });
});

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
            var element = $('span[data-valmsg-for="AddStoreCategoryViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-store-category-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-store-category-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditStoreCategoryViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-store-category-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-store-category-form .validation-summary-errors').get(0).scrollIntoView(true);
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