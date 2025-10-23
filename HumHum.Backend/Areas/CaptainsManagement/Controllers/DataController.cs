using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Spa;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Areas.CaptainsManagement.Controllers
{
    [Area("CaptainsManagement")]
    [AllowAnonymous]
    //[Authorize(AuthenticationSchemes = Global.ManagersScheme, Policy = Global.ManagerPolicy)]
    public class DataController : Controller
    {
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<Captain> captainsRepository;
        private readonly IRedisStorageRepository settingsRepository;
        private readonly IStringLocalizer<SharedResource> localizer;

        public DataController(IDatabaseRepository<Order> ordersRepository,
            IDatabaseRepository<Captain> captainsRepository,
            IRedisStorageRepository settingsRepository,
            IStringLocalizer<SharedResource> localizer)
        {
            this.ordersRepository = ordersRepository;
            this.captainsRepository = captainsRepository;
            this.settingsRepository = settingsRepository;
            this.localizer = localizer;
        }

        [HttpPost]
        [ModelFilter]
        public async Task<JsonResult> GetData([FromHeader] string Id,
            [FromBody] DataFilters Model)
        {
            StackExchange.Redis.RedisKey[] keys = new StackExchange.Redis.RedisKey[]
            {
                    nameof(SettingsViewModel.DispatchingRetries),
                    nameof(SettingsViewModel.CaptainLastLocationUpdateLimit),
            };

            IDictionary<StackExchange.Redis.RedisKey, StackExchange.Redis.RedisValue> settingsValues = await settingsRepository
                .GetRedisValuesAsync(keys);

            FilterDefinition<Order> ordersFilter;

            if (Model.NotAcceptedOrders)
            {
                int dispatchingRetries = (int)settingsValues[nameof(SettingsViewModel.DispatchingRetries)].GetValueOrDefault(3);

                ordersFilter = Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.Confirmed) & Builders<Order>.Filter.Gte(o => o.OrderDispatch.DispatchCount, dispatchingRetries);
            }
            else
            {
                ordersFilter = Builders<Order>.Filter.Ne(o => o.OrderStatus, OrderStatus.Confirmed);
            }

            if (Model.AcceptedByCaptain)
            {
                ordersFilter |= Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.AcceptedByCaptain);
            }

            if (Model.CaptainPickedUp)
            {
                ordersFilter |= Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.CaptainPickedUp);
            }

            if (Model.CaptainDroppedOff)
            {
                ordersFilter |= Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.CaptainDroppedOff);
            }

            if (Model.CanceledByClient)
            {
                ordersFilter |= Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.CanceledByClient);
            }

            if (Model.CanceledByCaptain)
            {
                ordersFilter |= Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.CanceledByCaptain);
            }

            if (Model.NoCaptainsFound)
            {
                ordersFilter |= Builders<Order>.Filter.Eq(o => o.OrderStatus, OrderStatus.NoCaptainsFound);
            }

            if (Model.OrdersTimeFilter != OrderTimeFilter.All)
            {
                TimeSpan? timeToSubtract;

                switch (Model.OrdersTimeFilter)
                {
                    case OrderTimeFilter.FifteenMinutes:
                        timeToSubtract = TimeSpan.FromMinutes(15);
                        break;
                    case OrderTimeFilter.ThirteenMinutes:
                        timeToSubtract = TimeSpan.FromMinutes(30);
                        break;
                    case OrderTimeFilter.FortyFiveMinutes:
                        timeToSubtract = TimeSpan.FromMinutes(45);
                        break;
                    case OrderTimeFilter.OneHour:
                        timeToSubtract = TimeSpan.FromHours(1);
                        break;
                    case OrderTimeFilter.TwoHours:
                        timeToSubtract = TimeSpan.FromHours(2);
                        break;
                    case OrderTimeFilter.ThreeHours:
                        timeToSubtract = TimeSpan.FromHours(3);
                        break;
                    case OrderTimeFilter.SixHours:
                        timeToSubtract = TimeSpan.FromHours(6);
                        break;
                    case OrderTimeFilter.TwentyFourHours:
                        timeToSubtract = TimeSpan.FromHours(24);
                        break;
                    default:
                        timeToSubtract = null;
                        break;
                }

                if (timeToSubtract != null)
                {
                    DateTime ordersTime = DateTime.UtcNow - timeToSubtract.Value;

                    ordersFilter &= Builders<Order>.Filter.Gte(o => o.ConfirmationTime, ordersTime);
                }
            }

            var m = Request.HttpContext;

            ObjectId companyId = new ObjectId(Id);

            FilterDefinition<Order> companyOrdersFilter = Builders<Order>.Filter.Where(o => o.OrderStatus == OrderStatus.Confirmed || o.CaptainsCompanyId == companyId);

            ProjectionDefinition<Order, SpaOrderInfo> ordersProjection =
                Builders<Order>.Projection.As<SpaOrderInfo>();

            List<SpaOrderInfo> orders = await ordersRepository.GetManyAsAsync(companyOrdersFilter & ordersFilter, ordersProjection);

            FilterDefinition<Captain> captainsFilter = Builders<Captain>.Filter.Where(c => c.CompanyId == companyId && c.Availability && c.AccountStatus == AccountStatus.Active);

            switch (Model.CaptainsFilter)
            {
                case CaptainFilter.CompaniesCaptains:
                    captainsFilter &= Builders<Captain>.Filter.Exists(c => c.CompanyId);
                    captainsFilter &= Builders<Captain>.Filter.Ne(c => c.CompanyId, null);
                    break;
                case CaptainFilter.HasSalary:
                    captainsFilter &= Builders<Captain>.Filter.Eq(c => c.HasSalary, true);
                    break;
                case CaptainFilter.HasNoSalary:
                    captainsFilter &= Builders<Captain>.Filter.Eq(c => c.HasSalary, false);
                    break;
            }

            int captainLastLocationUpdateLimit = (int)settingsValues[nameof(SettingsViewModel.CaptainLastLocationUpdateLimit)].GetValueOrDefault(30);

            DateTime lastLocationTime = DateTime.UtcNow - TimeSpan.FromMinutes(captainLastLocationUpdateLimit);

            FilterDefinition<Captain> lastLocationTimeFilter = Builders<Captain>.Filter
                .Gte(c => c.LastLocationUpdate, lastLocationTime);

            captainsFilter &= lastLocationTimeFilter;

            ProjectionDefinition<Captain, SpaCaptainInfo> captainsProjection =
                Builders<Captain>.Projection.As<SpaCaptainInfo>();

            LookupStageDefinition<Captain> lookupStage = new LookupStageDefinition<Captain>()
            {
                InnerCollectionName = DatabaseDocumentUtils.GetCollectionName<Company>(),
                OuterKey = new ExpressionFieldDefinition<Captain, ObjectId?>(c => c.CompanyId).RenderField(),
                InnerKey = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id).RenderField(),
                ResultField = new ExpressionFieldDefinition<SpaCaptainInfo, SpaCompanyInfo>(c => c.Company).RenderField()
            };

            List<SpaCaptainInfo> captains = await captainsRepository.GetAllJoinedAsync<SpaCaptainInfo>(lookupStage, null, captainsFilter, null);

            SpaStatistics statistics = new SpaStatistics();

            foreach (SpaOrderInfo order in orders)
            {
                switch (order.OrderStatus)
                {
                    case OrderStatus.Confirmed:
                        statistics.ConfirmedOrders++;
                        break;
                    case OrderStatus.AcceptedByCaptain:
                        statistics.AcceptedOrders++;
                        break;
                    case OrderStatus.CaptainPickedUp:
                        statistics.PickedUpOrders++;
                        break;
                    case OrderStatus.CaptainDroppedOff:
                        statistics.DroppedOffOrders++;
                        break;
                    case OrderStatus.CanceledByCaptain:
                        statistics.CancelledOrders++;
                        break;
                    case OrderStatus.NoCaptainsFound:
                        statistics.NoCaptainFoundOrders++;
                        break;
                }
            }

            SpaDataModel model = new SpaDataModel()
            {
                Statistics = statistics,
                Orders = orders,
                Captains = captains
            };

            ApiResponse apiResponse = new ApiResponse()
            {
                Error = false,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        public async Task<JsonResult> GetCaptains([FromHeader] string Id, [FromQuery] string orderId, [FromQuery] string search)
        {
            ObjectId orderObjectId = new ObjectId(orderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.EmployeeId)
                .Include(o => o.CaptainDeliveryPrice)
                .Include(o => o.Distance)
                .Include(o => o.PickUpLocation)
                .Include(o => o.PickUpLocation)
                .Include(o => o.OrderStatus)
                .Include(o => o.OrderDispatch)
                .Include(o => o.PaymentMethod);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            ApiResponse apiResponse;

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            };

            if (order.OrderStatus != OrderStatus.Confirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.CaptainId != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer["errorOtherCaptainOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId companyId = new ObjectId(Id);

            FilterDefinition<Captain> companyFilter = Builders<Captain>.Filter.Eq(c => c.CompanyId, companyId);

            int captainsDistance = (int)await settingsRepository
                .GetRedisValueAsync(nameof(SettingsViewModel.CaptainsDispatchingDistance), 5000);

            int searchDistanceIncrease = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.CaptainsDispatchingDistanceIncrease), 0);

            int maximumCount = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.DispatchingRetries), 3);

            int totalSearchDistance = captainsDistance + (maximumCount * searchDistanceIncrease);

            bool highRiskOrder = order.EmployeeId != null && (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash);

            FilterDefinition<Captain> availableDriversFilter;

            if (highRiskOrder)
            {
                availableDriversFilter = Builders<Captain>
                    .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active && c.EnableNotifications && (c.HasSalary || c.CompanyId != null));
            }
            else
            {
                availableDriversFilter = Builders<Captain>
                    .Filter.Where(c => c.Availability && c.AccountStatus == AccountStatus.Active && c.EnableNotifications);
            }

            FilterDefinition<Captain> nearDriversFilter = Builders<Captain>.Filter
                .Near(d => d.Location, order.PickUpLocation.Location, totalSearchDistance);

            //FilterDefinition<Captain> companiesCaptainsFilter = Builders<Captain>.Filter.Ne(c => c.EmployeeId, null);

            FilterDefinition<Captain> captainsFilter = companyFilter & availableDriversFilter & nearDriversFilter;

            if (!string.IsNullOrWhiteSpace(search))
            {
                captainsFilter &= Builders<Captain>.Filter.Where(c => c.Name.Contains(search) || c.MobileNumber.Contains(search));
            }

            ProjectionDefinition<Captain, SpaCaptainInfo> projection = Builders<Captain>.Projection.As<SpaCaptainInfo>();

            List<SpaCaptainInfo> captains = await captainsRepository.GetManyAsAsync(captainsFilter, projection);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = captains
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        public async Task<JsonResult> GetChangingCaptains([FromHeader] string Id, [FromQuery] string orderId, [FromQuery] string search)
        {
            ObjectId orderObjectId = new ObjectId(orderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            ProjectionDefinition<Order> orderProjection = Builders<Order>.Projection
                .Include(o => o.ClientId)
                .Include(o => o.CaptainId)
                .Include(o => o.CaptainDeliveryPrice)
                .Include(o => o.Distance)
                .Include(o => o.PickUpLocation)
                .Include(o => o.PickUpLocation)
                .Include(o => o.OrderStatus)
                .Include(o => o.OrderDispatch);

            Order order = await ordersRepository.GetOneAsync(orderFilter, orderProjection);

            ApiResponse apiResponse;

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            };

            if (order.OrderStatus != OrderStatus.AcceptedByCaptain && order.OrderStatus != OrderStatus.CaptainPickedUp)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.CaptainId == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderHasNoCaptain,
                    Messages = new() { localizer["errorOrderHasNoCaptain"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId companyId = new ObjectId(Id);

            FilterDefinition<Captain> companyFilter = Builders<Captain>.Filter.Eq(c => c.CompanyId, companyId);

            int captainsDistance = (int)await settingsRepository
                .GetRedisValueAsync(nameof(SettingsViewModel.CaptainsDispatchingDistance), 5000);

            int searchDistanceIncrease = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.CaptainsDispatchingDistanceIncrease), 0);

            int maximumCount = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.DispatchingRetries), 3);

            int totalSearchDistance = captainsDistance + (maximumCount * searchDistanceIncrease);

            bool highRiskOrder = order.EmployeeId != null && (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash);

            FilterDefinition<Captain> availableDriversFilter;

            if (highRiskOrder)
            {
                availableDriversFilter = Builders<Captain>
                                .Filter.Where(c => c.Id != order.CaptainId && c.Availability && c.AccountStatus == AccountStatus.Active && c.EnableNotifications
                                    && (c.HasSalary || c.CompanyId != null));
            }
            else
            {
                availableDriversFilter = Builders<Captain>
                                .Filter.Where(c => c.Id != order.CaptainId && c.Availability && c.AccountStatus == AccountStatus.Active && c.EnableNotifications);
            }

            FilterDefinition<Captain> nearDriversFilter = Builders<Captain>.Filter
                .Near(d => d.Location, order.PickUpLocation.Location, totalSearchDistance);

            //FilterDefinition<Captain> companiesCaptainsFilter = Builders<Captain>.Filter.Ne(c => c.EmployeeId, null);

            FilterDefinition<Captain> captainsFilter = companyFilter & availableDriversFilter & nearDriversFilter;

            if (!string.IsNullOrWhiteSpace(search))
            {
                captainsFilter &= Builders<Captain>.Filter.Where(c => c.Name.Contains(search) || c.MobileNumber.Contains(search));
            }

            ProjectionDefinition<Captain, SpaCaptainInfo> projection = Builders<Captain>.Projection.As<SpaCaptainInfo>();

            List<SpaCaptainInfo> captains = await captainsRepository.GetManyAsAsync(captainsFilter, projection);

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                ArrayData = captains
            };

            return new JsonResult(apiResponse);
        }
    }
}
