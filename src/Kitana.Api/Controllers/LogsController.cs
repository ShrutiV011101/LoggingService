using Kitana.Api.Middleware;
using Kitana.Core.Logger;
using Kitana.Core.Models;
using Kitana.Service.Model;
using Kitana.Service.Model.ResponseHandlers;
using Kitana.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net;

namespace Kitana.Api.Controllers
{
    /// <summary>
    /// This is a controller that handles all requests related to logs 
    /// </summary>
    [Route("application/")]
    [ApiController]
    public class LogsController : BaseController
    {
        private readonly LogsService _logsService;


        /// <summary>
        /// the logs controller constructor takes logs service and response handler as parameters for dependency injection
        /// </summary>
        public LogsController(LogsService logsService, CloudWatchLogger CWLogger, Serilog.Core.Logger logger) : base(CWLogger, logger)
        {
            _logsService = logsService;
        }

        /// <summary>
        /// This API Endpoint is used to post a log.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// <param name="logs">
        ///  - eventCode : A unique identifier for the event.
        ///  - objectName : It is a label or identifier specifying the name of an object.
        ///  - objectCode : It is a brief identifier or code used to represent a specific object.
        ///  - actionType : Is is a label indicating the type of action or operation to be performed.
        ///  - targets : One or more objects in your app affected by this event.
        ///  - additionalProp : One or more targettype can be passed.
        ///  - executedBy : It is a entity or user responsible for carrying out or performing a particular action.
        ///  - executedOn : It is a timestamp specifying the date and time when a particular action or operation was performed.
        ///  - channel : It refers to a communication or distribution platform.
        ///  - serverName : It  is a label or identifier assigned to a specific server within a network or system, helping to distinguish and reference it uniquely.
        ///  - serverIpAddress : It is a unique address in a network using the Internet Protocol (IP) for communication.
        ///  - logData : It is information or records systematically generated and stored by a system.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response> 

        [HttpPost("{appCode}/logs")]
        [Permissions("auditlog::create")]
        public async Task<IActionResult> InsertLogs(string appCode, [FromBody] LogsRQ logs)
        {
            try
            {
                if (logs.Targets.Count == 0)
                {
                    return BadRequest(ResponseHandler.HandleError<LogsRQ>("Targets cannot be null!", "Targets are required!"));
                }
                //string applicationCode = appCode;
                var response = await _logsService.InsertLogs(appCode, logs);
                if (response == null)
                {
                    LogError("An exception occurred as the eventCode is not present", new Exception(logs.EventCode));
                    return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<LogsRQ>(HttpStatusCode.InternalServerError.ToString(), "An exception occurred as the eventCode is not present"));

                }
                string jsonResponse = JsonConvert.SerializeObject(response);
                LogInformation($"Log Inserted Successfully: {jsonResponse}", appCode);
                return Ok(ResponseHandler.HandleSuccess<LogsRQ>("Log Inserted Successfully"));
            }
            catch (ArgumentException ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return Ok(ResponseHandler.HandleError<LogsRQ>("NotFound", ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<LogsRQ>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }


        /// <summary>
        /// This API Endpoint is used to view a log and apply filters based on filter, value and condition.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier for the application associated with the event.
        /// </param>
        /// <param name="fields">
        ///  fields : It refers to the fields or columns of Logs. 
        ///  If the field is targets, type the input in the following format: targets.field_name
        /// </param>
        /// <param name="values">
        ///  values : It refers to the value of that particular field.
        /// </param>
        /// <param name="conditions">
        ///  conditions : It refers to the condition that can be applied to filter the logs.
        /// </param>
        /// <param name="pageSize">
        ///  pageSize : It defines the number of logs that can be displayed in a page.
        /// </param>
        /// <param name="pageNumber">
        ///  pageNumber : It refers to the page number you want to view.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpGet("{appCode}/logs/filter")]
        [Permissions("auditlog::view")]
        public IActionResult FilterLogsByCondition(string appCode, [FromQuery] List<string> fields, [FromQuery] List<string> values, [FromQuery] List<string> conditions, [FromQuery] int? pageSize, [FromQuery] int pageNumber = 1)
        {
            try
            {
                if (fields.Count != values.Count || fields.Count != conditions.Count)
                {
                    return BadRequest("The number of 'fields,' 'values,' and 'conditions' values must match.");
                }

                var logsList = _logsService.FilterLogsByCondition(appCode, fields, values, conditions, pageNumber, pageSize);
                if (logsList == null)
                {
                    return Ok(ResponseHandler.HandleError<LogsRQ>(HttpStatusCode.NotFound.ToString(), $"application settings not found {appCode}"));
                }
                return Ok(ResponseHandler.HandleSuccess<List<Logs>>("Log Data filtered and fetched successfully", logsList));
            }
            catch (ArgumentException ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return Ok(ResponseHandler.HandleSuccess<List<Logs>>($"No logs found for appcode: {appCode} ", null));
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<List<Logs>>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }



        /// <summary>
        /// This API Endpoint is used to fetch logs data.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// <param name="logId">
        ///  logId : It is a unique identifier assigned to a specific log entry.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpGet("{appCode}/logs/view/{logId}")]
        [Permissions("auditlog::view")]
        public IActionResult ViewLogs(string appCode, string logId)
        {
            try
            {
                var logsComparison = _logsService.ViewLogs(appCode, logId);
                if (logsComparison == null)
                {
                    return Ok(ResponseHandler.HandleError<LogsRQ>(HttpStatusCode.NotFound.ToString(), $"application settings not found {appCode}"));
                }
                return Ok(ResponseHandler.HandleSuccess<LogsVersionRS>("Log data fetched successfully", logsComparison));
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<Logs>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }

        /// <summary>
        /// This API Endpoint is used to export the logs.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// <param name="filter">
        /// - objectType : It is an identifier indicating the category or type of an object.
        /// - startDate : It is a specific date marking the beginning of an event.
        /// - endDate : It is a specific date marking the ending of an event.
        /// </param>
        /// <param name="pageSize">
        /// pageSize : It defines the number of logs that can be displayed in a page.
        /// </param>
        /// <param name="pageNumber">
        /// pageNumber : It defines the page number of logs that can be displayed.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPost("{appCode}/logs/export")]
        [Permissions("auditlog::view")]
        public IActionResult ExportLogs(string appCode, [FromBody] FilterRQ filter, [FromQuery] int? pageSize, [FromQuery] int pageNumber = 1)
        {
            try
            {
                var fileName = _logsService.GetAllLogs(appCode, filter.ObjectType, filter.StartDate, filter.EndDate, pageNumber, pageSize);
                if (fileName == null)
                {
                    return Ok(ResponseHandler.HandleError<LogsRQ>(HttpStatusCode.NotFound.ToString(), $"No logs found for appCode: {appCode}"));
                }
                var bytes = System.IO.File.ReadAllBytes(fileName);
                var file = File(bytes, "application/octet-stream", fileName);
                return file;
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<List<Logs>>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }
    }
}
