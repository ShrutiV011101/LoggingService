using Kitana.Api.KitanaCore.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using Kitana.Core.Models;
using Kitana.Service.Services;
using Kitana.Service.Model;
using Microsoft.AspNetCore.Authorization;
using Kitana.Api.Middleware;
using Microsoft.Net.Http.Headers;
using Microsoft.IdentityModel.Tokens;
using System.Net;
using Kitana.Service.Model.ResponseHandlers;
using Azure;
using System.Runtime.InteropServices;
using Kitana.Api.Controllers;
using System.Linq.Expressions;
using Kitana.Core.Logger;
using System.ComponentModel.DataAnnotations;

namespace Kitana.Api.Controllers
{
    /// <summary>
    /// This is a controller that handles all requests related to organization settings 
    /// </summary>
    [ApiController]
    [Route("organization")]
    public class OrganizationSettingsController : BaseController
    {
        private readonly OrganizationSettingsService _orgConfigService;

        /// <summary>
        /// This is the constructor for organization settings that takes in orgsetting service and response handler as parameters for dependency injection
        /// </summary>
        public OrganizationSettingsController(OrganizationSettingsService orgConfigService, CloudWatchLogger CWLogger, Serilog.Core.Logger logger) : base(CWLogger, logger)
        {
            _orgConfigService = orgConfigService;
        }

        /// <summary>
        /// This API Endpoint is used to fetch all organization settings (This is accessible only by super admins).
        /// </summary>
        /// 200 OK - Success.
        /// <response code="500"> Internal Server Error </response>

        [HttpGet("settings")]
        [Permissions("org-auditlog-setting::view")]
        public async Task<IActionResult> GetAllOrgConfigs()
        {
            try
            {
                IEnumerable<OrgConfigRS> orgConfigs = await _orgConfigService.GetAllOrgConfigs();
                LogInformation("Successfully fetched organization configuration settings", null);
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched organization configuration settings", orgConfigs));
            }
            catch (Exception ex)
            {
                LogError($"Failed to fetch orgConfigs : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<OrgConfig>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }

        /// <summary>
        /// This API Endpoint is used to fetch an organization setting by Id.
        /// </summary>
        /// <param name="orgCode">
        /// orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpGet("{orgCode}/settings")]
        [Permissions("org-auditlog-setting::view")]

        public async Task<IActionResult> GetOrgConfigById(string orgCode)
        {
            try
            {
                OrgConfigRS orgConfig = await _orgConfigService.GetOrgConfigById(orgCode);
                return Ok(ResponseHandler.HandleSuccess("Successfully fetched organization configuration settings", orgConfig));
            }
            catch (ArgumentException ex)
            {
                return Ok(ResponseHandler.HandleError<OrgConfig>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<OrgConfig>("Exception", ex.Message));
            }
        }

        /// <summary>
        /// This API Endpoint is used to add a new organization setting.
        /// </summary>
        /// <param name="orgCode">
        ///  orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// <param name="planType">
        /// planType : It indicates the category or type of plan.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPost("{orgCode}/settings")]
        [Permissions("org-auditlog-setting::create")]

        public async Task<IActionResult> CreateOrgConfig(string orgCode, [FromQuery] [Required]string planType)
        {
            try
            {
                var orgConfigResponse = await _orgConfigService.CreateOrgConfigService(orgCode, planType);
                return Ok(ResponseHandler.HandleSuccess("Successfully Inserted organization configuration settings", orgConfigResponse));
            }
            catch(InvalidOperationException ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return Ok(ResponseHandler.HandleError<OrgConfig>("UnableToLog", ex.Message));
            }
            catch(ArgumentException ex){
                return Ok(ResponseHandler.HandleError<OrgConfig>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<OrgConfig>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }


        /// <summary>
        /// This API Endpoint is used to update a organization setting.
        /// </summary>
        /// <param name="orgCode">
        ///  orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// <param name="planType">
        ///  planType : It indicates the category or type of plan.
        /// </param>
        /// 200 OK - Success.
        /// <response code="400"> Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>

        [HttpPut("{orgCode}/settings")]
        [Permissions("org-auditlog-setting::edit")]

        public async Task<IActionResult> UpdateOrgConfig(string orgCode, [FromQuery][Required] string planType)
        {
            try
            {
                OrgConfigRQ orgConfig = new()
                {
                    OrgConfigCode = orgCode,
                    planType = planType
                };
                var updatedOrgConfig = await _orgConfigService.UpdateOrgConfig(orgConfig);
                if (updatedOrgConfig == null)
                {
                    return Ok(ResponseHandler.HandleError<OrgConfig>(HttpStatusCode.NotFound.ToString(), $"organization setting not found for {orgCode}"));
                }
                return Ok(ResponseHandler.HandleSuccess("Successfully Inserted organization configuration settings",updatedOrgConfig));
            }
            catch (InvalidOperationException ex)
            {
                return Ok(ResponseHandler.HandleError<OrgConfig>("UnableToLog", ex.Message));
            }
            catch(ArgumentException ex){
                return Ok(ResponseHandler.HandleError<OrgConfig>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<OrgConfig>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }


        /// <summary>
        /// This API Endpoint is used to deactivate an organization setting.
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

        [HttpDelete("{orgCode}/settings")]
        [Permissions("org-auditlog-setting::delete")]
        public async Task<IActionResult> DeleteOrgConfig(string orgCode)
        {
            try
            {
                var check = await _orgConfigService.DeleteOrgConfig(orgCode);
               
                return Ok(ResponseHandler.HandleSuccess<IActionResult>("Organization configuration setting successfully deleted"));
            }
            catch (InvalidOperationException ex)
            {
                return Ok(ResponseHandler.HandleError<OrgConfig>("UnableToLog", ex.Message));
            }
            catch(ArgumentException ex){
                return Ok(ResponseHandler.HandleError<OrgConfig>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                LogError($"An exception occurred : {ex.Message}", ex);
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<OrgConfig>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }

        /// <summary>
        /// This API Endpoint is used to activate/deactivate a organization setting.
        /// </summary>
        /// <param name="orgCode">
        ///  orgCode : A unique identifier or code used to represent a specific organization.
        /// </param>
        /// <param name="isActive">
        ///  isActive :It states the status of the org setting and works as a toggle.
        ///  /// </param>
        /// 200 OK - Success.
        /// <response code="400">Bad Request </response> 
        /// <response code="500"> Internal Server Error </response>
        /// <response code="401"> Unauthorized </response>
        /// <response code="403"> Forbidden </response>
        /// <response code="404"> Not Found </response>
        [HttpPut("{orgCode}/toggle")]
        [Permissions("org-auditlog-setting::edit")]
        public async Task<IActionResult> ToggleOrgSettings(string orgCode, [FromQuery] bool isActive)
        {

            try
            {
                await _orgConfigService.ToggleOrgSettings(orgCode, isActive);
                return Ok(ResponseHandler.HandleSuccess<Organization>("Toggle Successfull"));

            }
            catch(ArgumentException ex){
                return Ok(ResponseHandler.HandleError<Organization>(ex.Message,ex.Message));
            }
            catch (Exception ex)
            {
                return StatusCode((int)HttpStatusCode.InternalServerError, ResponseHandler.HandleError<Application>(HttpStatusCode.InternalServerError.ToString(), ex.Message));
            }
        }
    }
}