using Amazon.Runtime;
using Azure;
using Kitana.Api.KitanaCore.Models;
using Kitana.Api.Middleware;
using Kitana.Core.Logger;
using Kitana.Core.Models;
using Kitana.Infrastructure;
using Kitana.Service.Model;
using Kitana.Service.Model.ResponseHandlers;
using Kitana.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Newtonsoft.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;

namespace Kitana.Api.Controllers
{
    /// <summary>
    /// This is a controller that handles all requests related to application settings 
    /// </summary>
    [Route("application")]
    [ApiController]
    public class ApplicationSettingsController : BaseController
    {
        private readonly ApplicationSettingsService service;
        private readonly IMongoDbConnection connection;

        /// <summary>
        /// This is a constructor for app settings taking appsettingsservices, mongo connection, configuration and response handler as parameters for dependency injection
        /// </summary>
        public ApplicationSettingsController(ApplicationSettingsService settingsServices, IMongoDbConnection dbConnection, CloudWatchLogger CWLogger, Serilog.Core.Logger logger) : base(CWLogger, logger)
        {
            service = settingsServices;
            connection = dbConnection;
            connection.GetCollection<Event>("EventsModel");
        }

        /// <summary>
        /// This API Endpoint is used to fetch all application settings based on orgCode.
        /// </summary>
        /// <param name="orgCode">
        ///  orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpGet("settings/{orgCode}")]
        [Permissions("app-auditlog-setting::view")]
        public async Task<IActionResult> GetSettingsByOrgCode(string orgCode)
        {
            try
            {
                var response = await service.GetSettingsByOrgCode(orgCode);
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched application settings", response));
            }
            catch (ArgumentException ex)
            {
                LogError($"An argument exception occurred : {ex.Message}", ex);
                return Ok(ResponseHandler.HandleError<List<ApplicationSettingsRS>>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException<IEnumerable<ApplicationSettingsRS>>(ex, "Exception", ex.Message);
            }
        }


        /// <summary>
        /// This API Endpoint is used to fetch the application setting by Id.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpGet("{appCode}/settings")]
        [Permissions("app-auditlog-setting::view")]
        public async Task<IActionResult> GetSettingsById(string appCode)
        {
            try
            {
                var response = await service.GetSettingsById(appCode);
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched application settings", response));
            }
            catch (ArgumentException ex)
            {
                return Ok(ResponseHandler.HandleError<ApplicationSettingsRS>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException<IEnumerable<ApplicationSettingsRS>>(ex, "Exception", ex.Message);
            }
        }
        /// <summary>
        /// This API Endpoint is used to post a new application setting.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// <param name="orgCode">
        ///  orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// <param name="request">
        ///  - retentionPeriod : It specifies the length of time to store the logs.
        ///  - paginationConfiguration : It defines the number of logs that can be displayed in a page.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPost("{orgCode}/{appCode}/settings")]
        [Permissions("app-auditlog-setting::create")]
        public async Task<IActionResult> InsertAppSettings([FromBody] ApplicationSettingsRQ request, string appCode, string orgCode)
        {
            try
            {
                var response = await service.InsertAppSettings(request, appCode, orgCode);
                if (response != null)
                {
                    return Ok(ResponseHandler.HandleSuccess<AppSettingsRS>("New Application Configuration setting added", response));
                }
                else
                {
                    return HandleException<IEnumerable<ApplicationSettingsRS>>(new Exception("Could not insert application settings"), HttpStatusCode.InternalServerError.ToString(), "Application configuration settings not inserted");
                }
            }
            catch (InvalidOperationException ex)
            {
                return Ok(ResponseHandler.HandleError<ApplicationSettingsRS>("UnableToLog", ex.Message));
            }
            catch (ArgumentException ex)
            {
                return Ok(ResponseHandler.HandleError<ApplicationSettingsRS>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException<IEnumerable<ApplicationSettingsRS>>(ex, HttpStatusCode.InternalServerError.ToString(), ex.Message);
            }
        }

        /// <summary>
        /// This API Endpoint is used to update a application setting.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// <param name="orgCode">
        ///  orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// <param name="request">
        ///  - retentionPeriod : It specifies the length of time to store the logs.
        ///  - paginationConfiguration : It defines the number of logs that can be displayed in a page.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPut("{orgCode}/{appCode}/settings")]
        [Permissions("app-auditlog-setting::edit")]
        public async Task<IActionResult> UpdateSetting(string appCode, string orgCode, [FromBody] AppSettingsRQ request)
        {
            try
            {
                var response = await service.UpdateSettingAsync(appCode, request, orgCode);
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched application settings", response));
            }
            catch (ArgumentException ex)
            {
                return Ok(ResponseHandler.HandleError<ApplicationSettingsRS>(ex.Message,ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                return Ok(ResponseHandler.HandleError<ApplicationSettingsRS>("UnableToLog", ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException<IEnumerable<ApplicationSettingsRS>>(ex, HttpStatusCode.InternalServerError.ToString(), ex.Message);
            }
        }

        /// <summary>
        /// This API Endpoint is used to deactivate an application setting.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpDelete("{appCode}/settings")]
        [Permissions("app-auditlog-setting::delete")]
        public async Task<IActionResult> DeleteSetting(string appCode)
        {
            try
            {
                var result = await service.DeleteSettingAsync(appCode);
                    return Ok(ResponseHandler.HandleSuccess("Successfully Deactivated the application setting", result));
            }
            catch (InvalidOperationException ex)
            {
                return Ok(ResponseHandler.HandleError<Application>("InvalidOperationException", ex.Message));
            }
            catch (ArgumentException ex)
            {
                return Ok(ResponseHandler.HandleError<Application>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException<IEnumerable<ApplicationSettingsRS>>(ex, HttpStatusCode.InternalServerError.ToString(), ex.Message);
            }
        }

        /// <summary>
        /// This API Endpoint is used to activate/deactivate application settings.
        /// </summary>
        /// <param name="appCode">
        ///  appCode : A unique identifier or code used to represent a specific application.
        /// </param>
        /// <param name="isActive">
        ///   isActive : It specifies if you want to activate or deactivate the settings
        /// </param>
        /// 200 OK - Success.
        /// <response code="400">Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>
        
        [HttpPut("{appCode}/toggle")]
        [Permissions("app-auditlog-setting::edit")]
        public async Task<IActionResult> ToggleAppSettings(string appCode, [FromQuery] bool isActive)
        {

            try
            {
                await service.ToggleAppSettings(appCode, isActive);
                return Ok(ResponseHandler.HandleSuccess<Application>("Toggle Successfull"));

            }
            catch(ArgumentException ex){
                return Ok(ResponseHandler.HandleError<ApplicationSettingsRS>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return HandleException<IEnumerable<ApplicationSettingsRS>>(ex, HttpStatusCode.InternalServerError.ToString(), ex.Message);
            }
        }
        private IActionResult HandleException<T>(Exception ex, string statusCode, string errorMessage) where T : class
        {
            LogError($"An exception occurred: {ex.Message}", ex);
            return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<T>(statusCode, errorMessage));
        }
    }
}
