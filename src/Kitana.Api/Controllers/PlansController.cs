using Kitana.Api.KitanaCore.Models;
using Kitana.Api.Middleware;
using Kitana.Core.Logger;
using Kitana.Service.Model;
using Kitana.Service.Model.ResponseHandlers;
using Kitana.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Net;
using System.Reflection.Emit;

namespace Kitana.Api.Controllers
{
    /// <summary>
    /// This is a controller that handles all requests related to plans 
    /// </summary>
    [Route("plans")]
    [ApiController]
    public class PlansController : BaseController
    {
        private readonly OrganizationSettingsService _orgConfigService;

        /// <summary>
        /// This is a constructor for plancontroller that takes in orgconfig service, response handler as parameters for dependency injection
        /// </summary>
        public PlansController(OrganizationSettingsService orgConfigService, CloudWatchLogger CWLogger, Serilog.Core.Logger logger) : base(CWLogger, logger)
        {
            _orgConfigService = orgConfigService;
        }

        /// <summary>
        /// This API Endpoint is used to fetch all plans.
        /// </summary>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>

        [HttpGet("list")]
        public IActionResult GetAllPlans()
        {
            try
            {
                var plan = _orgConfigService.GetAllPlans();
                if (plan == null)
                {
                    return Ok(ResponseHandler.HandleError<LogsRQ>(HttpStatusCode.NotFound.ToString(), "No Plans found"));
                }
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched plans", plan));
            }
            catch (Exception ex)
            {
                LogError($"An error occurred during fetch of plans: {ex.Message}", ex);

                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<OrgConfig>(HttpStatusCode.InternalServerError.ToString(), "Plans couldn't be fetched"));
            }
        }

        /// <summary>
        /// This API Endpoint is used to post a new plan.
        /// </summary>
        /// <param name="plan">
        ///  - loglimit : It specifies the maximum quantity of log entries or records.
        ///  - retentionPeriod : It specifies the length of time to keep all data.
        ///  - planType : It indicates the category or type of plan.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPost()]
        public async Task<IActionResult> CreatePlan([FromQuery] PlanRQ plan)
        {
            try
            {
                var newPlan = await _orgConfigService.CreatePlan(plan);
                if (newPlan == null)
                {
                    LogInformation("The plan already exists.", null);
                    return Ok(ResponseHandler.HandleError<Plan>("Plan Already Exists", null));
                }
                return Ok(ResponseHandler.HandleSuccess("Successfully Inserted plan", newPlan));
            }

            catch (ArgumentException ex)
            {
                LogInformation("The plan already exists.", ex.Message);
                return Ok(ResponseHandler.HandleError<Plan>("Plan Already Exists", ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An error occurred during plan insertion: {ex.Message}", ex);
                return NotFound(ResponseHandler.HandleError<Plan>(HttpStatusCode.NotFound.ToString(), "Plan could not be created"));
            }
        }
    }
}
