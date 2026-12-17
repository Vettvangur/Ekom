(function () {
  "use strict";

  function controller($scope, notificationsService, resources, $location, $document, eventsService, state, chartService, $timeout, $q) {
    var managerState = state.getState();
    var unbindDocumentClick = angular.noop;
    var searchDebouncePromise = null;
    var orderRequest = null;

    $scope.orderStatusConfigLoaded = false;
    var orderStatusFireEventsByDefault;
    resources.Config().then(function (result) {
      var configuredDefault = result.data.managerOrderStatusFireEventsByDefault;
      orderStatusFireEventsByDefault = typeof configuredDefault === "boolean" ? configuredDefault : true;
      $scope.orderStatusConfigLoaded = true;
    }, function () {
      notificationsService.error("Error", "Could not load order status event settings. Reload the manager before changing order status.");
    });

    $scope.loading = true;
    $scope.loadingMostSoldProducts = true;
    $scope.result = {
      orders: [],
      totalPages: 0
    };
    $scope.filterOpen = false;
    $scope.orderCount = 0;
    $scope.grandTotal = 0;
    $scope.averageAmount = 0;
    $scope.page = 1;
    $scope.pageMostSoldProducts = 1;
    $scope.exportOptions = {
      includeOrderLines: false,
      exporting: false
    };
    $scope.visibleDropdowns = {};
    $scope.labelDropdowns = {};
    $scope.filters = managerState.filters;
    $scope.statusList = managerState.statusList;
    $scope.stores = [];
    $scope.paymentProviders = managerState.paymentProviders;
    $scope.mostsoldproducts = [];
    $scope.mostSoldProductsCount = 0;
    $scope.mostSoldProductsTotalPages = 0;
    $scope.location = getLocationFromPath();
    $scope.printingEnabled = false;
    resources.PrintingCapabilities().then(function () {
      return import("/App_Plugins/Ekom/Manager/libs/printing-section-view.element.js");
    }).then(function () {
      $scope.$evalAsync(function () { $scope.printingEnabled = true; });
    }, function () {
      $scope.$evalAsync(function () {
        if ($scope.location === "printing") $scope.navigateTo("orders");
      });
    });

      eventsService.on("filter.changed", function (_, args) {
      state.setPaymentProvider(args.paymentProvider);
      state.setProductSku(args.productSku);
      state.setGiftcardCode(args.giftcardCode);
      state.setTrackingField("trackingSource", args.trackingSource);
      state.setTrackingField("trackingMedium", args.trackingMedium);
      state.setTrackingField("trackingCampaign", args.trackingCampaign);
      state.setTrackingField("trackingTerm", args.trackingTerm);
      state.setTrackingField("trackingContent", args.trackingContent);
      state.setTrackingField("trackingClickId", args.trackingClickId);
      $scope.page = 1;
      $scope.GetData();
    });

    eventsService.on("order.changed", function () {
      $scope.GetData();
    });

    function getLocationFromPath() {
      var path = $location.path();
      var pathComponents = path.split("/");
      var lastPathComponent = pathComponents[pathComponents.length - 1];

      if (lastPathComponent !== "analytics" && lastPathComponent !== "printing" && lastPathComponent !== "customers") {
        return "orders";
      }

      return lastPathComponent;
    }

    function syncState() {
      $scope.statusList = managerState.statusList;
      $scope.paymentProviders = managerState.paymentProviders;
    }

    function closeDropdowns() {
      angular.forEach($scope.visibleDropdowns, function (_, key) {
        $scope.visibleDropdowns[key] = false;
      });
    }

    function attachDocumentClickHandler() {
      unbindDocumentClick = function (event) {
        var isClickInsideDropdown = false;
        var dropdownElements = $document[0].querySelectorAll(".dropdown-toggle");

        for (var i = 0; i < dropdownElements.length; i++) {
          if (dropdownElements[i].contains(event.target)) {
            isClickInsideDropdown = true;
            break;
          }
        }

        if (!isClickInsideDropdown) {
          $scope.$applyAsync(closeDropdowns);
        }
      };

      $document.on("click", unbindDocumentClick);
    }

    function formatDateQueryValue(value) {
      if (!angular.isDate(value)) {
        return value;
      }

      var month = ("0" + (value.getMonth() + 1)).slice(-2);
      var day = ("0" + value.getDate()).slice(-2);

      return value.getFullYear() + "-" + month + "-" + day;
    }

    function buildOrdersQuery() {
      return {
        start: formatDateQueryValue($scope.filters.dateFrom),
        end: formatDateQueryValue($scope.filters.dateTo),
        orderStatus: $scope.filters.orderStatus,
        page: $scope.page,
        pageSize: 20,
        query: $scope.filters.query,
        store: $scope.filters.store,
        paymentProvider: $scope.filters.paymentProvider,
        productSku: $scope.filters.productSku,
        giftcardCode: $scope.filters.giftcardCode,
        trackingSource: $scope.filters.trackingSource,
        trackingMedium: $scope.filters.trackingMedium,
        trackingCampaign: $scope.filters.trackingCampaign,
        trackingTerm: $scope.filters.trackingTerm,
        trackingContent: $scope.filters.trackingContent,
        trackingClickId: $scope.filters.trackingClickId
      };
    }

    function buildExportOrdersQuery() {
      var query = buildOrdersQuery();

      query.page = 1;
      query.pageSize = $scope.result.count || 0;

      return query;
    }

    function buildChartQuery() {
      return {
        start: formatDateQueryValue($scope.filters.dateFrom),
        end: formatDateQueryValue($scope.filters.dateTo),
        orderStatus: $scope.filters.orderStatus,
        store: $scope.filters.store
      };
    }

    function buildMostSoldProductsQuery() {
      return {
        start: formatDateQueryValue($scope.filters.dateFrom),
        end: formatDateQueryValue($scope.filters.dateTo),
        orderStatus: $scope.filters.orderStatus,
        store: $scope.filters.store,
        page: $scope.pageMostSoldProducts,
        pageSize: 20
      };
    }

    function cancelOrderRequest() {
      if (orderRequest) {
        orderRequest.resolve();
        orderRequest = null;
      }
    }

    function cancelSearchDebounce() {
      if (searchDebouncePromise) {
        $timeout.cancel(searchDebouncePromise);
        searchDebouncePromise = null;
      }
    }

    function refreshCurrentView() {
      if ($scope.location === "customers" || $scope.location === "analytics") return;
      if (!$scope.filters.store) {
        return;
      }

      if ($scope.location === "analytics") {
        $scope.analytics();
        return;
      }

      $scope.GetPaymentProviders(false).finally(function () {
        $scope.GetData();
      });
    }

    function renderAnalyticsCharts(result) {
      chartService.render("chartRevenue", "Sales Revenue", result.revenueChart.labels, result.revenueChart.points, "rgba(30, 64, 175, 1)");
      chartService.render("chartOrders", "Total Orders", result.ordersChart.labels, result.ordersChart.points, "rgba(8, 145, 178, 1)");
      chartService.render("chartAvarage", "Average Order Value", result.avarageChart.labels, result.avarageChart.points, "rgba(217, 119, 6, 1)");
    }

    function loadCharts() {
      return resources.Charts(buildChartQuery())
        .then(function (result) {
          $timeout(function () {
            renderAnalyticsCharts(result.data);
          }, 0, false);
        }, function () {
          notificationsService.error("Error", "Error on chart data.");
        });
    }

    function loadMostSoldProducts() {
      $scope.loadingMostSoldProducts = true;

      return resources.MostSoldProducts(buildMostSoldProductsQuery())
        .then(function (result) {
          var data = result.data || {};

          $scope.mostsoldproducts = data.products || [];
          $scope.mostSoldProductsCount = data.count || 0;
          $scope.mostSoldProductsTotalPages = data.totalPages || 0;
          $scope.pageMostSoldProducts = data.page || $scope.pageMostSoldProducts;
        }, function () {
          notificationsService.error("Error", "Error on most sold products data.");
        })
        .finally(function () {
          $scope.loadingMostSoldProducts = false;
        });
    }

    $scope.GetData = function () {
      cancelSearchDebounce();
      cancelOrderRequest();
      var request = orderRequest = $q.defer();
      $scope.loading = true;

      return resources.SearchOrders(buildOrdersQuery(), request.promise)
        .then(function (result) {
          if (request !== orderRequest) return;
          $scope.result = result.data;
          $scope.result.orders = $scope.result.orders || [];
          $scope.orderCount = $scope.result.count;
          $scope.grandTotal = $scope.result.grandTotal;
          $scope.averageAmount = $scope.result.averageAmount;
        }, function () {
          if (request !== orderRequest) return;
          notificationsService.error("Error", "Error on searching data.");
        })
        .finally(function () {
          if (request !== orderRequest) return;
          orderRequest = null;
          $scope.loading = false;
        });
    };

    $scope.GetStatusList = function () {
      return resources.StatusList()
        .then(function (result) {
          state.setStatusList(result.data);
          syncState();
        }, function () {
          notificationsService.error("Error", "Error on getting status list.");
        });
    };

    $scope.GetStores = function () {
      return resources.Stores()
        .then(function (result) {
          $scope.stores = result.data || [];

          if (!$scope.filters.store && $scope.stores.length) {
            state.setStore($scope.stores[0].alias);
          }

          $scope.labelDropdowns.dropdownStores = $scope.filters.store;

          refreshCurrentView();
        }, function () {
          notificationsService.error("Error", "Error on getting stores.");
        });
    };

    $scope.GetPaymentProviders = function (resetSelection) {
      if (!$scope.filters.store) {
        return $q.when();
      }

      return resources.PaymentProviders($scope.filters.store)
        .then(function (result) {
          state.setPaymentProviders(result.data);
          syncState();

          if (resetSelection) {
            state.clearPaymentProvider();
            delete $scope.labelDropdowns.dropdownPaymentProvider;
          }

          if ($scope.filters.paymentProvider) {
            var selectedProviderStillExists = $scope.paymentProviders.some(function (provider) {
              return provider.key === $scope.filters.paymentProvider;
            });

            if (!selectedProviderStillExists) {
              state.clearPaymentProvider();
              delete $scope.labelDropdowns.dropdownPaymentProvider;
            }
          }
        }, function () {
          notificationsService.error("Error", "Error on getting payment providers.");
        });
    };

    $scope.navigateTo = function (location) {
      if ($scope.location === location) {
        return;
      }

      $scope.location = location;
      $location.path("/ekommanager/" + location);

      if (location === "printing" || location === "customers" || location === "analytics") return;

      if (location === "analytics") {
        $scope.analytics();
      } else {
        $scope.GetPaymentProviders(false).finally(function () {
          $scope.GetData();
        });
      }
    };

    $scope.OpenFilter = function () {
      $scope.filterOpen = true;
      $scope.overlay = {
        title: "Filter",
        view: "/App_Plugins/Ekom/Manager/views/overlays/ekmFilter.html",
        show: true,
        submit: function () {
          $scope.CloseModal();
        },
        close: function () {
          $scope.CloseModal();
        }
      };
    };

    $scope.OpenExport = function () {
      $scope.exportOptions = {
        includeOrderLines: false,
        exporting: false
      };

      $scope.overlay = {
        title: "Export orders",
        view: "/App_Plugins/Ekom/Manager/views/overlays/ekmExport.html",
        editModel: {
          options: $scope.exportOptions
        },
        show: true,
        submit: function () {
          $scope.ExportCsv(null, $scope.exportOptions.includeOrderLines);
        },
        close: function () {
          $scope.CloseModal();
        }
      };
    };

    $scope.ViewOrder = function (order) {
      resources.OrderInfo(order.uniqueId)
        .then(function (result) {
          state.setCurrentOrderStatus(result.data.orderStatus);

          $scope.overlay = {
            title: "View Order",
            view: "/App_Plugins/Ekom/Manager/views/overlays/ekmOrder.html",
            editModel: {
              order: result.data,
              statusList: $scope.statusList
            },
            show: true,
            submit: function () {
              $scope.CloseModal();
            },
            close: function () {
              $scope.CloseModal();
            }
          };
        }, function () {
          notificationsService.error("Error", "Error on getting orderInfo.");
        });
    };

    $scope.CloseModal = function () {
      if ($scope.overlay) {
        $scope.overlay.show = false;
      }

      $scope.overlay = null;
      $scope.filterOpen = false;
      document.body.classList.remove("tabbing-active");
    };

    $scope.setPage = function (page) {
      $scope.page = page.toString().replace("...", "");
      $scope.GetData();
    };

    $scope.setPageMostSoldProducts = function (page) {
      $scope.pageMostSoldProducts = page.toString().replace("...", "");
      loadMostSoldProducts();
    };

    $scope.onSearchKeyDown = function (event) {
      if (event.key === "Enter" && !event.isComposing && searchDebouncePromise) {
        event.preventDefault();
        $scope.GetData();
      }
    };

    $scope.search = function () {
      cancelOrderRequest();
      $scope.page = 1;

      cancelSearchDebounce();
      searchDebouncePromise = $timeout(function () {
        searchDebouncePromise = null;
        $scope.GetData();
      }, 300);
    };

    $scope.onDateRangeChanged = function () {
      $scope.page = 1;

      if ($scope.location === "analytics") {
        $scope.pageMostSoldProducts = 1;
        $scope.analytics();
        return;
      }

      $scope.GetData();
    };

    $scope.pageRange = function () {
      var rangeSize = 5;
      var ret = [];
      var start;

      if ($scope.page <= Math.floor(rangeSize / 2)) {
        start = 1;
      } else if (parseInt($scope.page, 10) + Math.floor(rangeSize / 2) >= $scope.result.totalPages) {
        start = Math.max($scope.result.totalPages - rangeSize + 1, 1);
      } else {
        start = $scope.page - Math.floor(rangeSize / 2);
      }

      for (var i = 0; i < rangeSize; i++) {
        var pageNumber = start + i;

        if (pageNumber <= $scope.result.totalPages) {
          ret.push(pageNumber);
        }
      }

      if (ret.length && ret[ret.length - 1] < $scope.result.totalPages) {
        ret.push("..." + $scope.result.totalPages);
      }

      if (ret.length && ret[0] > 1) {
        ret.unshift("...1");
      }

      return ret;
    };

    $scope.pageRangeMostSoldProducts = function () {
      var rangeSize = 5;
      var ret = [];
      var start;
      var totalPages = Math.max($scope.mostSoldProductsTotalPages || 1, 1);
      var page = $scope.pageMostSoldProducts;

      if (page <= Math.floor(rangeSize / 2)) {
        start = 1;
      } else if (parseInt(page, 10) + Math.floor(rangeSize / 2) >= totalPages) {
        start = Math.max(totalPages - rangeSize + 1, 1);
      } else {
        start = page - Math.floor(rangeSize / 2);
      }

      for (var i = 0; i < rangeSize; i++) {
        var pageNumber = start + i;

        if (pageNumber <= totalPages) {
          ret.push(pageNumber);
        }
      }

      if (ret.length && ret[ret.length - 1] < totalPages) {
        ret.push("..." + totalPages);
      }

      if (ret.length && ret[0] > 1) {
        ret.unshift("...1");
      }

      return ret;
    };

    $scope.analytics = function () {
      loadCharts();
      loadMostSoldProducts();
    };

    $scope.toggleDropdown = function (dropdownId) {
      $scope.visibleDropdowns[dropdownId] = !$scope.visibleDropdowns[dropdownId];
    };

    $scope.isDropdownVisible = function (dropdownId) {
      return $scope.visibleDropdowns[dropdownId];
    };

    $scope.selectDropdown = function (dropdownId, value) {
      $scope.visibleDropdowns[dropdownId] = false;
      $scope.labelDropdowns[dropdownId] = value;

      if (dropdownId === "dropdownStores") {
        state.setStore(value);
        $scope.page = 1;
        $scope.pageMostSoldProducts = 1;

        if ($scope.location === "analytics") {
          $scope.analytics();
          return;
        }

        $scope.GetPaymentProviders(true).finally(function () {
          $scope.GetData();
        });
        return;
      }

      if (dropdownId === "dropdownStatusList") {
        $scope.filters.orderStatus = value;
      }

      if (dropdownId === "dropdownPaymentProvider") {
        state.setPaymentProvider(value);
      }

      if (dropdownId === "dropdownOrderStatusList") {
        $scope.orderChangeStatus = value;
        return;
      }

      $scope.page = 1;

      if ($scope.location === "analytics") {
        $scope.pageMostSoldProducts = 1;
        $scope.analytics();
      } else {
        $scope.GetData();
      }
    };

    $scope.labelDropdown = function (dropdownId, defaultText) {
      var label = $scope.labelDropdowns[dropdownId] || defaultText;

      if (dropdownId === "dropdownOrderStatusList") {
        $scope.orderChangeStatus = label;
      }

      if (dropdownId === "dropdownPaymentProvider") {
        var provider = $scope.paymentProviders.find(function (item) {
          return item.key === label;
        });

        if (provider) {
          return provider.title;
        }
      }

      return label;
    };

    $scope.getStatusLabel = function (value) {
      var item = $scope.statusList.find(function (status) {
        return status.enumValue === value;
      });

      return item ? item.label : value;
    };

    $scope.onStatusChanged = function (order) {
      if (!$scope.orderStatusConfigLoaded) {
        notificationsService.error("Error", "Order status event settings are not loaded. Reload the manager before changing order status.");
        return;
      }
      resources.ChangeOrderStatus({
        orderId: order.uniqueId,
        orderStatus: order.orderStatusCol,
        notify: orderStatusFireEventsByDefault
      })
        .then(function () {
          notificationsService.success("Success", "Order status updated.");
        }, function (response) {
          var message = response && response.status === 409 && response.data && typeof response.data.message === "string" && response.data.message.trim()
            ? response.data.message
            : "Error updating order status.";
          notificationsService.error("Error", message);
          $scope.GetData();
        });
    };

    function downloadBlob(blob, filename) {
      var url = URL.createObjectURL(blob);
      var anchor = document.createElement("a");

      anchor.href = url;
      anchor.download = filename || "orders.csv";
      document.body.appendChild(anchor);

      return $timeout(function () {
        anchor.click();
        document.body.removeChild(anchor);
        URL.revokeObjectURL(url);
      }, 0, false);
    }

    $scope.ExportCsv = function (filename, includeOrderLines) {
      if (!$scope.result.count) {
        return;
      }

      var query = buildExportOrdersQuery();
      query.includeOrderLines = !!includeOrderLines;

      $scope.exportOptions.exporting = true;

      return resources.ExportOrders(query)
        .then(function (result) {
          var exportFilename = filename || (includeOrderLines ? "orders-with-orderlines.csv" : "orders.csv");

          return downloadBlob(result.data, exportFilename);
        })
        .then(function () {
          $scope.CloseModal();
        }, function () {
          notificationsService.error("Error", "Error exporting orders.");
        })
        .finally(function () {
          $scope.exportOptions.exporting = false;
        });
    };

    $scope.$on("$destroy", function () {
      cancelSearchDebounce();
      cancelOrderRequest();
      chartService.destroyAll();
      $document.off("click", unbindDocumentClick);
    });

    attachDocumentClickHandler();

    angular.element(document).ready(function () {
      $scope.GetStatusList();
      $scope.GetStores();
    });
  }

  angular.module("umbraco").directive("ekomAnalyticsHost", function () {
    return {
      restrict: "E",
      link: function (scope, element) {
        var disposed = false;
        import("/App_Plugins/Ekom/Manager/libs/analytics-section-view.element.js").then(function () {
          if (disposed) return;
          var view = document.createElement("ekom-analytics-section-view");
          view.setAttribute("classic", "");
          ["store", "dateFrom", "dateTo"].forEach(function (key) {
            var value = scope.filters[key];
            if (value instanceof Date) value = value.getFullYear() + "-" + String(value.getMonth() + 1).padStart(2, "0") + "-" + String(value.getDate()).padStart(2, "0");
            if (value) view.setAttribute(key.toLowerCase(), value);
          });
          function applyFilters(filters) {
            Object.keys(filters).forEach(function (key) {
              scope.filters[key] = key === "dateFrom" || key === "dateTo" ? new Date(filters[key] + "T00:00:00") : filters[key];
            });
          }
          view.addEventListener("analytics-filters-changed", function (event) {
            scope.$evalAsync(function () {
              ["store", "dateFrom", "dateTo"].forEach(function (key) {
                var value = event.detail[key];
                scope.filters[key] = key === "dateFrom" || key === "dateTo" ? new Date(value + "T00:00:00") : value;
              });
            });
          });
          view.addEventListener("analytics-open-orders", function (event) {
            scope.$evalAsync(function () { applyFilters(event.detail); scope.navigateTo("orders"); });
          });
          element[0].appendChild(view);
        }).catch(function () { if (!disposed) element.text("Could not load Analytics. Please reload the manager."); });
        scope.$on("$destroy", function () { disposed = true; });
      }
    };
  });

  angular.module("umbraco").directive("ekomCustomersHost", function () {
    return {
      restrict: "E",
      link: function (scope, element) {
        var disposed = false;
        import("/App_Plugins/Ekom/Manager/libs/customers-section-view.element.js").then(function () {
          if (disposed) return;
          var view = document.createElement("ekom-customers-section-view");
          view.setAttribute("classic", "");
          ["store", "dateFrom", "dateTo"].forEach(function (key) {
            var value = scope.filters[key];
            if (value instanceof Date) {
              value = value.getFullYear() + "-" + String(value.getMonth() + 1).padStart(2, "0") + "-" + String(value.getDate()).padStart(2, "0");
            }
            if (value) view.setAttribute(key.toLowerCase(), value);
          });
          view.addEventListener("customer-filters-changed", function (event) {
            scope.$evalAsync(function () {
              scope.filters.store = event.detail.store;
              ["dateFrom", "dateTo"].forEach(function (key) { scope.filters[key] = new Date(event.detail[key] + "T00:00:00"); });
            });
          });
          view.addEventListener("customer-open-order", function (event) {
            scope.$evalAsync(function () {
              scope.navigateTo("orders");
              scope.ViewOrder({ uniqueId: event.detail.orderId });
            });
          });
          element[0].appendChild(view);
        }).catch(function () { if (!disposed) element.text("Could not load Customers. Please reload the manager."); });
        scope.$on("$destroy", function () { disposed = true; });
      }
    };
  });

  angular.module("umbraco").controller("Ekom.Manager.Dashboard", [
    "$scope",
    "notificationsService",
    "Ekom.Manager.Resources",
    "$location",
    "$document",
    "eventsService",
    "Ekom.Manager.State",
    "Ekom.Manager.ChartService",
    "$timeout",
    "$q",
    controller
  ]);
})();
