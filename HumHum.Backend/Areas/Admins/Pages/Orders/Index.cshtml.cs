using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Orders;
using HumHum.Backend.ViewModels.Website;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using X.PagedList;

namespace HumHum.Backend.Areas.Admins.Pages.Orders
{
    public class IndexModel : PageModel
    {
        private readonly IDatabaseRepository<Admin> adminsRepository;
        private readonly IComplexQueriesRepository complexRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        [FromQuery(Name = "search")]
        public string Search { get; set; } = "";

        [FromQuery(Name = "page")]
        public int CurrentPage { get; set; } = 1;

        [FromQuery(Name = "pageSize")]
        public int PageSize { get; set; } = 10;

        [FromQuery(Name = "ordersStatus")]
        public string OrdersStatus { get; set; } = "";

        [FromQuery(Name = "clientPaymentStatus")]
        public string ClientPaymentStatus { get; set; } = "";

        [FromQuery(Name = "captainDuesStatus")]
        public string CaptainDuesStatus { get; set; } = "";

        [FromQuery(Name = "timeFieldOrderStatus")]
        public OrderStatus? TimeFieldOrderStatus { get; set; }

        [FromQuery(Name = "from")]
        public DateTime? From { get; set; }

        [FromQuery(Name = "to")]
        public DateTime? To { get; set; }

        [FromQuery(Name = "clientId")]
        public string ClientId { get; set; } = "";

        [FromQuery(Name = "captainId")]
        public string CaptainId { get; set; } = "";

        public PagingViewModel<OrderSummaryViewModel> ViewModel { get; set; }

        public Admin LoggedInAdmin { get; set; }

        public Admin Admin { get; set; }

        public IndexModel(IDatabaseRepository<Admin> adminsRepository,
            IComplexQueriesRepository complexRepository,
            IStringLocalizer<SharedResource> localizer,
            IHttpContextAccessor httpContext)
        {
            this.adminsRepository = adminsRepository;
            this.complexRepository = complexRepository;
            this.localizer = localizer;

            var claims = httpContext.HttpContext.User;

            LoggedInAdmin = new Admin()
            {
                Id = new ObjectId(claims.FindFirst(Const.Parameters.Id).Value),
                Name = claims.FindFirst(ClaimTypes.Name).Value,
                Email = claims.FindFirst(ClaimTypes.Email).Value,
                ProfilePhoto = claims.FindFirst(Const.Parameters.PhotoUrl).Value,
            };
        }

        public async Task<IActionResult> OnGet()
        {
            FilterDefinition<Admin> adminFilter = Builders<Admin>.Filter.Eq(a => a.Id, LoggedInAdmin.Id);

            Admin = await adminsRepository.GetOneAsync(adminFilter);

            bool? isAuthorized = Admin?.IsAuthorized(Admin.OrdersPermission);

            if (isAuthorized != true)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorUnAuthorizedAccess"],
                    TargetArea = "Admins",
                    TargetPage = "/Account/Logout"
                };

                return RedirectToPage(pageName: "/Message", routeValues: messageModel);
            }

            if (From != null && To != null && From.Value >= To.Value)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorDateRange"],
                    TargetArea = "Admins",
                    TargetPage = "Orders/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            if ((From != null || To != null) && TimeFieldOrderStatus == null)
            {
                MessageViewModel messageModel = new MessageViewModel()
                {
                    Result = false,
                    Message = localizer["errorOrderTimeField"],
                    TargetArea = "Admins",
                    TargetPage = "Orders/Index"
                };

                return RedirectToPage("/Message", routeValues: messageModel);
            }

            List<FilterDefinition<Order>> orderFilters = new List<FilterDefinition<Order>>();

            if (ObjectId.TryParse(ClientId, out ObjectId clientObjectId))
            {
                orderFilters.Add(new ExpressionFilterDefinition<Order>(o => o.ClientId == clientObjectId));
            }

            if (ObjectId.TryParse(CaptainId, out ObjectId captainObjectId))
            {
                FilterDefinition<Order> captainFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainId == captainObjectId);

                orderFilters.Add(captainFilter);
            }

            FilterDefinition<Order> clientPaymentStatusFilter;

            switch (ClientPaymentStatus)
            {
                case "didNotPay":
                    clientPaymentStatusFilter = new ExpressionFilterDefinition<Order>(o => o.ClientOrderPaymentStatus == ClientOrderPaymentStatus.DidNotPay);
                    break;
                case "cashPayment":
                    clientPaymentStatusFilter = new ExpressionFilterDefinition<Order>(o => o.ClientOrderPaymentStatus == ClientOrderPaymentStatus.CashPayment);
                    break;
                case "electronicPayment":
                    clientPaymentStatusFilter = new ExpressionFilterDefinition<Order>(o => o.ClientOrderPaymentStatus == ClientOrderPaymentStatus.ElectronicPayment);
                    break;
                case "startedRefunding":
                    clientPaymentStatusFilter = new ExpressionFilterDefinition<Order>(o => o.ClientOrderPaymentStatus == ClientOrderPaymentStatus.StartedRefunding);
                    break;
                case "refundedSuccessfully":
                    clientPaymentStatusFilter = new ExpressionFilterDefinition<Order>(o => o.ClientOrderPaymentStatus == ClientOrderPaymentStatus.RefundedSuccessfully);
                    break;
                case "refundFailed":
                    clientPaymentStatusFilter = new ExpressionFilterDefinition<Order>(o => o.ClientOrderPaymentStatus == ClientOrderPaymentStatus.RefundFailed);
                    break;
                default:
                    clientPaymentStatusFilter = null;
                    break;
            }

            if (clientPaymentStatusFilter != null)
            {
                orderFilters.Add(clientPaymentStatusFilter);
            }

            FilterDefinition<Order> captainDuesStatusFilter;

            switch (CaptainDuesStatus)
            {
                case "noDues":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.NoDues);
                    break;
                case "hasDues":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.HasDues);
                    break;
                case "sending":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.Sending);
                    break;
                case "sentSuccessfully":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.SentSuccessfully);
                    break;
                case "cancelling":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.Cancelling);
                    break;
                case "cancelled":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.Cancelled);
                    break;
                case "errorOccurred":
                    captainDuesStatusFilter = new ExpressionFilterDefinition<Order>(o => o.CaptainDuesStatus == CaptainOrderDuesStatus.ErrorOccurred);
                    break;
                default:
                    captainDuesStatusFilter = null;
                    break;
            }

            if (captainDuesStatusFilter != null)
            {
                orderFilters.Add(captainDuesStatusFilter);
            }

            FilterDefinition<Order> orderStatusFilter;

            switch (OrdersStatus)
            {
                case "notAcceptedOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.Confirmed || o.OrderStatus == OrderStatus.NoCaptainsFound);
                    break;
                case "pendingOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.AcceptedByCaptain || o.OrderStatus == OrderStatus.CaptainPickedUp);
                    break;
                case "completedOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.CaptainDroppedOff);
                    break;
                case "cancelledOrders":
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus == OrderStatus.CanceledByClient || o.OrderStatus == OrderStatus.CanceledByCaptain);
                    break;
                default:
                    orderStatusFilter = new ExpressionFilterDefinition<Order>(o => o.OrderStatus != OrderStatus.UnConfirmed);
                    break;
            }

            orderFilters.Add(orderStatusFilter);

            if (TimeFieldOrderStatus != null)
            {
                ExpressionFieldDefinition<Order, DateTime?> timeField;

                switch (TimeFieldOrderStatus)
                {
                    case OrderStatus.UnConfirmed:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.StartTime);
                        break;
                    case OrderStatus.Confirmed:
                    case OrderStatus.NoCaptainsFound:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.ConfirmationTime);
                        break;
                    case OrderStatus.AcceptedByCaptain:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.AcceptanceTime);
                        break;
                    case OrderStatus.CaptainPickedUp:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.PickUpTime);
                        break;
                    case OrderStatus.CaptainDroppedOff:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.DropOffTime);
                        break;
                    case OrderStatus.CanceledByClient:
                    case OrderStatus.CanceledByCaptain:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.OrderCancellation.CancellationTime);
                        break;
                    default:
                        timeField = null;
                        break;
                };

                if (timeField != null)
                {
                    if (From != null)
                    {
                        DateTime fromUtc = From.Value.ConvertTimeToUtc(Const.Application.LocalTimeZoneIdentifier);

                        orderFilters.Add(Builders<Order>.Filter.Gte(timeField, fromUtc));
                    }

                    if (To != null)
                    {
                        DateTime toUtc = To.Value.ConvertTimeToUtc(Const.Application.LocalTimeZoneIdentifier);

                        orderFilters.Add(Builders<Order>.Filter.Lte(timeField, toUtc));
                    }
                }
            }

            (long count, IReadOnlyList<OrderSummaryViewModel> orders) results = await complexRepository.GetOrdersSummaries(CurrentPage, PageSize, Search, orderFilters);

            ViewModel = new PagingViewModel<OrderSummaryViewModel>()
            {
                Items = results.orders,
                PagedItems = new StaticPagedList<OrderSummaryViewModel>(results.orders, CurrentPage, PageSize, (int)results.count),
                Count = (int)results.count
            };

            return Page();
        }
    }
}
