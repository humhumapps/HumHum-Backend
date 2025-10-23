using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Employees;
using HumHum.Backend.ApiModels.Shared;
using HumHum.Backend.Attributes;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Partners.Controllers
{
    [Area("Partners")]
    [Authorize(AuthenticationSchemes = Global.PartnersEmployeesScheme, Policy = Global.PartnerEmployeePolicy, Roles = Global.PartnerEmployeeRole)]
    public class OrdersController : Controller
    {
        private readonly IDatabaseRepository<Employee> employeesRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public OrdersController(IDatabaseRepository<Employee> employeesRepository, IDatabaseRepository<Order> ordersRepository,
            IAccountService accountService, IStringLocalizer<SharedResource> localizer)
        {
            this.employeesRepository = employeesRepository;
            this.ordersRepository = ordersRepository;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetOngoingOrders([FromHeader(Name = Application.UidHeader)] string Uid, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Order, bool>> orderFilter = o => o.EmployeeId == employee.Id
                && o.OrderStatus == OrderStatus.AcceptedByCaptain;

            ProjectionDefinition<Order, EmployeeOrderSummary> projection = Builders<Order>.Projection.As<EmployeeOrderSummary>();

            (long count, IReadOnlyList<EmployeeOrderSummary> documents) orders = await ordersRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, orderFilter, projection);

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<EmployeeOrderSummary> model = new PaginationModel<EmployeeOrderSummary>(currentPage,
                Application.DefaultApiPageSize, orders.count, orders.documents);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetPreviousOrder([FromHeader(Name = Application.UidHeader)] string Uid, int page = 1)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = c => c.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            Expression<Func<Order, bool>> orderFilter = o => o.EmployeeId == employee.Id && o.CaptainId != null && (o.OrderStatus == OrderStatus.CaptainPickedUp || o.OrderStatus == OrderStatus.CaptainDroppedOff
                || o.OrderStatus == OrderStatus.CanceledByClient || o.OrderStatus == OrderStatus.CanceledByCaptain);

            ProjectionDefinition<Order, EmployeeOrderSummary> projection = Builders<Order>.Projection.As<EmployeeOrderSummary>();

            (long count, IReadOnlyList<EmployeeOrderSummary> documents) orders = await ordersRepository
                .GetManyAsync(page, Application.DefaultApiPageSize, orderFilter, projection);

            int pages = (int)(((orders.count - 1) / Application.DefaultApiPageSize) + 1);

            int currentPage = page > pages ? pages : page;

            PaginationModel<EmployeeOrderSummary> model = new PaginationModel<EmployeeOrderSummary>(currentPage,
                Application.DefaultApiPageSize, orders.count, orders.documents);

            apiResponse = new ApiResponse()
            {
                Code = ApiCodes.Success,
                Data = model
            };

            return new JsonResult(apiResponse);
        }

        [HttpGet]
        [AccountFilter]
        public async Task<JsonResult> GetOrderDetails([FromHeader(Name = Application.UidHeader)] string Uid,
            [DatabaseObjectId(true)] string orderId)
        {
            ApiResponse apiResponse;

            if (!ModelState.IsValid)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Employee, bool>> filter = e => e.Uid == uid;

            Employee employee = await employeesRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckEmployeeAccount(employee);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderObjectId = new ObjectId(orderId);

            Expression<Func<Order, bool>> orderFilter = o => o.Id == orderObjectId;

            var captainLookupStage = new LookupStageDefinition<Order>()
            {
                InnerCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>(),
                OuterKey = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainId).RenderField(),
                InnerKey = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id).RenderField(),
                ResultField = new ExpressionFieldDefinition<EmployeeOrderDetails, UserDetails>(c => c.Captain).RenderField(),
            };

            EmployeeOrderDetails orderDetails = await ordersRepository
                .GetOneJoinedAsync<EmployeeOrderDetails>(captainLookupStage, null, orderFilter, null);

            if (orderDetails == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new List<string>() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (orderDetails.EmployeeId != employee.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherEmployeeOrder,
                    Messages = new List<string>() { localizer["errorOtherEmployeeOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            apiResponse = new ApiResponse()
            {
                Error = false,
                Code = ApiCodes.Success,
                Data = orderDetails
            };

            return new JsonResult(apiResponse);
        }
    }
}
