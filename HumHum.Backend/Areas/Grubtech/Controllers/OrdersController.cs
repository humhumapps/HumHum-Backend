using HumHum.Backend.ApiModels.Grubtech;
using HumHum.Backend.DataModels;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Grubtech.Controllers
{
    [Area("Grubtech")]
    [Authorize(AuthenticationSchemes = Global.ApiKeysScheme, Policy = Global.ApiKeysPolicy, Roles = Global.GrubtechApiKeyRole)]
    public class OrdersController : Controller
    {
        [HttpPost]
        public async Task<IActionResult> Accept(string id,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] IOrdersGateaway ordersGateaway)
        {
            IActionResult result;

            if (!ObjectId.TryParse(id, out ObjectId orderId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid order id",
                        Code = "400",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(filter);

            if (order == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Resource not found error",
                    Code = "RESOURCE_NOT_FOUND_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Order with specified id wasn't found",
                        Code = "404",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 404
                };

                return result;
            }

            if (order.OrdersReceivingPlatform != BranchOrdersReceivingPlatform.Grubtech)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This order isn't managed by grubtech",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            if (order.BranchOrderStatus != BranchOrderStatus.NotSent && order.BranchOrderStatus != BranchOrderStatus.Sent)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Conflict in order status",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update.Set(o => o.BranchOrderStatus, BranchOrderStatus.Accepted);

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(filter, orderUpdate);

            if (!operationResult.Result)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };

                return result;
            }

            await ordersGateaway.DispatchOrderAsync(order.Id);

            return new NoContentResult();
        }

        [HttpPost]
        [ServiceFilter(typeof(LogModelFilter))]
        public async Task<IActionResult> Reject([FromRoute] string id,
            [FromBody] GrubtechApiResponse responseModel,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] IOrdersDispatcher ordersDispatcher,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServiceLocalizer)
        {
            IActionResult result;

            if (!ObjectId.TryParse(id, out ObjectId orderId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid order id",
                        Code = "400",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(filter);

            if (order == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Resource not found error",
                    Code = "RESOURCE_NOT_FOUND_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Order with specified id wasn't found",
                        Code = "404",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 404
                };

                return result;
            }

            if (order.OrdersReceivingPlatform != BranchOrdersReceivingPlatform.Grubtech)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This order isn't managed by grubtech",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            if (order.BranchOrderStatus != BranchOrderStatus.Sent)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Conflict in order status",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            string cancellationReason = $"{backgroundServiceLocalizer["storeRejectedOrderAr"]} {Environment.NewLine} {backgroundServiceLocalizer["storeRejectedOrderEn"]}";

            if (responseModel != null)
            {
                cancellationReason += $"Grubtech Api Response: {responseModel.Reason} - {responseModel.Note}";
            }

            OrderCancellation orderCancellation = new OrderCancellation()
            {
                CancellationReason = null,
                OtherCancellationReason = cancellationReason,
                CancellationTime = DateTime.UtcNow
            };

            bool isCancelled = await ordersDispatcher.CancelGrubtechOrder(order, orderCancellation, BranchOrderStatus.Rejected);

            if (!isCancelled)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };

                return result;
            }

            return new NoContentResult();
        }

        [HttpPost]
        [ServiceFilter(typeof(LogModelFilter))]
        public async Task<IActionResult> Cancel([FromRoute] string id,
            [FromBody] GrubtechApiResponse responseModel,
            [FromServices] IDatabaseRepository<Order> ordersRepository,
            [FromServices] IOrdersDispatcher ordersDispatcher,
            [FromServices] IStringLocalizer<BackgroundServicesResources> backgroundServiceLocalizer)
        {
            IActionResult result;

            if (!ObjectId.TryParse(id, out ObjectId orderId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid order id",
                        Code = "400",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(filter);

            if (order == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Resource not found error",
                    Code = "RESOURCE_NOT_FOUND_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Order with specified id wasn't found",
                        Code = "404",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 404
                };

                return result;
            }

            if (order.OrdersReceivingPlatform != BranchOrdersReceivingPlatform.Grubtech)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This order isn't managed by grubtech",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

/*            if (order.BranchOrderStatus != BranchOrderStatus.Sent)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Conflict in order status",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }*/

            string cancellationReason = $"{backgroundServiceLocalizer["storeCancelledOrderAr"]} {Environment.NewLine} {backgroundServiceLocalizer["storeCancelledOrderEn"]}";

            if (responseModel != null)
            {
                cancellationReason += $"Grubtech Api Response: {responseModel.Reason} - {responseModel.Note}";
            }

            OrderCancellation orderCancellation = new OrderCancellation()
            {
                CancellationReason = null,
                OtherCancellationReason = cancellationReason,
                CancellationTime = DateTime.UtcNow
            };

            bool isCancelled = await ordersDispatcher.CancelGrubtechOrder(order, orderCancellation, BranchOrderStatus.Cancelled);

            if (!isCancelled)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };

                return result;
            }

            return new NoContentResult();
        }

        [HttpPost]
        public async Task<IActionResult> Started(string id,
            [FromServices] IDatabaseRepository<Order> ordersRepository)
        {
            IActionResult result;

            if (!ObjectId.TryParse(id, out ObjectId orderId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid order id",
                        Code = "400",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(filter);

            if (order == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Resource not found error",
                    Code = "RESOURCE_NOT_FOUND_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Order with specified id wasn't found",
                        Code = "404",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 404
                };

                return result;
            }

            if (order.OrdersReceivingPlatform != BranchOrdersReceivingPlatform.Grubtech)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This order isn't managed by grubtech",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            if (order.BranchOrderStatus != BranchOrderStatus.Accepted)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Conflict in order status",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update.Set(o => o.BranchOrderStatus, BranchOrderStatus.Started);

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(filter, orderUpdate);

            if (!operationResult.Result)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };

                return result;
            }

            return new NoContentResult();
        }

        [HttpPost]
        public async Task<IActionResult> Prepared(string id,
            [FromServices] IDatabaseRepository<Order> ordersRepository)
        {
            IActionResult result;

            if (!ObjectId.TryParse(id, out ObjectId orderId))
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Validation error in request",
                    Code = "VALIDATION_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Invalid order id",
                        Code = "400",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 400
                };

                return result;
            }

            FilterDefinition<Order> filter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(filter);

            if (order == null)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Resource not found error",
                    Code = "RESOURCE_NOT_FOUND_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Order with specified id wasn't found",
                        Code = "404",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 404
                };

                return result;
            }

            if (order.OrdersReceivingPlatform != BranchOrdersReceivingPlatform.Grubtech)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "This order isn't managed by grubtech",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            if (order.BranchOrderStatus != BranchOrderStatus.Started)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Conflict error",
                    Code = "CONFLICT_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Conflict in order status",
                        Code = "409",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 409
                };

                return result;
            }

            UpdateDefinition<Order> orderUpdate = Builders<Order>.Update.Set(o => o.BranchOrderStatus, BranchOrderStatus.Prepared);

            DatabaseOperationResult operationResult = await ordersRepository.UpdateOneAsync(filter, orderUpdate);

            if (!operationResult.Result)
            {
                GrubtechErrorResponse response = new GrubtechErrorResponse()
                {
                    Message = "Something went wrong",
                    Code = "INTERNAL_SERVER_ERROR",
                    Error = new GrubtechError()
                    {
                        Message = "Something went wrong",
                        Code = "500",
                        Field = "id"
                    }
                };

                result = new JsonResult(response)
                {
                    StatusCode = 500
                };

                return result;
            }

            return new NoContentResult();
        }

        [HttpPost]
        public StatusCodeResult Dispatched(string id)
        {
            return new NoContentResult();
        }

        [HttpPost]
        public StatusCodeResult Completed(string id)
        {

            return new NoContentResult();
        }
    }
}
