using Amazon.Runtime;
using CsvHelper.Configuration.Attributes;
using Microsoft.Identity.Client;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Kitana.Api.Middleware
{
    /// <summary>
    /// The validation middleware takes in the jwt token and validates it based on the exp date and also fetches all the parameters
    /// </summary>
    public class ValidationMiddleware
    {
        private readonly IHttpContextAccessor _contextAccessor;

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationMiddleware"/> class with the specified <see cref="IHttpContextAccessor"/>.
        /// </summary>
        /// <param name="contextAccessor">The <see cref="IHttpContextAccessor"/> providing access to the current HTTP context.</param>
        /// <remarks>
        /// This constructor allows the <c>ValidationMiddleware</c> to be instantiated with a reference to a specific
        /// <c>IHttpContextAccessor</c>, enabling access to the current HTTP context for validation purposes.
        /// </remarks>
        public ValidationMiddleware(IHttpContextAccessor contextAccessor)
        {
            _contextAccessor = contextAccessor;
        }

        /// <summary>
        /// The function takes in token and fetches all the parameters inside and puts them inside param model to be used anywhere in the programm
        /// </summary>
        public bool IsValid(string token, string validations, string appCode, string orgCode)
        {
            var handler = new JwtSecurityTokenHandler();
            if (handler.CanReadToken(token))
            {
                try
                {
                    var tokens = handler.ReadJwtToken(token);
                    var validParams = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = Environment.GetEnvironmentVariable("Jwt_Issuer"),
                        ValidAudience = Environment.GetEnvironmentVariable("Jwt_Audience"),
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable("Jwt_Key")))

                    };
                    handler.ValidateToken(token, validParams, out var validToken);

                    if (validations.Equals("auditlog::create"))
                    {
                        if (tokens.Claims.FirstOrDefault(c => c.Type == "appcode" && c.Value.Equals(appCode)) != null)
                        {
                            var services = tokens.Claims.Where(c => c.Type == "services" && c.Value.Equals("KITANA::enabled"))?.ToList().Count > 0;
                            return services;
                        }
                        return false;
                    }

                    var claims = tokens.Claims;
                    var permissions = claims.Where(c => c.Type == "permissions")?.ToList();
                    var organizations = claims.FirstOrDefault(c => c.Type == "organizations")?.Value;
                    var applications = claims.FirstOrDefault(c => c.Type == "applications")?.Value;
                    var superEmail = claims.FirstOrDefault(c => c.Type == "email")?.Value;
                    _contextAccessor.HttpContext.Session.SetString("Email", superEmail);

                    if (permissions.Count > 0)
                    {
                        var hasRequiredPermission = claims.Where(claim => claim.Type == "permissions" && claim.Value.Equals(validations)).ToList().Count > 0;
                        return hasRequiredPermission;
                    }

                    if (organizations != null)
                    {
                        var orgData = JArray.Parse(organizations.ToString());
                        foreach (JToken item in orgData)
                        {
                            var tokenApps = JArray.Parse(item["applications"].ToString());
                            var tokenAppcode = tokenApps.SelectToken("$.[?(@.appcode=='" + appCode + "')]");
                            if ((item["orgcode"].ToString() == orgCode && tokenAppcode != null) || (tokenAppcode != null) || (appCode == null && item["orgcode"].ToString() == orgCode))
                            {
                                var orgPermissions = item["permissions"].ToObject<List<string>>();
                                if (tokenAppcode != null)
                                {
                                    var app = JObject.Parse(tokenAppcode.ToString());
                                    var email = app["applicationemail"].ToString().IsNullOrEmpty() ? null : app["applicationemail"].ToString();
                                    if (email != null)
                                    {
                                        _contextAccessor.HttpContext.Session.SetString("ApplicationEmail", email);
                                    }
                                }
                                item["organizationemail"].ToString();
                                _contextAccessor.HttpContext.Session.SetString("OrganizationEmail", item["organizationemail"].ToString());
                                return orgPermissions.Contains(validations);
                            }
                        }

                    }

                    if (applications != null && appCode != null)
                    {
                        var appData = JArray.Parse(applications.ToString());
                        foreach (JToken item in appData)
                        {
                            if (orgCode != null)
                            {
                                if (item["appcode"].ToString() == appCode && item["orgcode"].ToString() == orgCode)
                                {
                                    var appPermissions = item["permissions"].ToObject<List<string>>();
                                    var appEmail = item["applicationemail"].ToString();
                                    var orgEmail = item["organizationemail"].ToString();
                                    _contextAccessor.HttpContext.Session.SetString("ApplicationEmail", appEmail);
                                    _contextAccessor.HttpContext.Session.SetString("OrganizationEmail", orgEmail);
                                    return appPermissions.Contains(validations);
                                }
                            }
                            else if (item["appcode"].ToString() == appCode)
                            {
                                var appPermisions = item["permissions"].ToObject<List<string>>();
                                var appEmail = item["applicationemail"].ToString();
                                var orgEmail = item["organizationemail"].ToString();
                                _contextAccessor.HttpContext.Session.SetString("ApplicationEmail", appEmail);
                                _contextAccessor.HttpContext.Session.SetString("OrganizationEmail", orgEmail);
                                return appPermisions.Contains(validations);
                            }
                        }
                    }

                }

                catch (Exception ex)
                {
                    Console.WriteLine("exception occured: " + ex);
                    return false;
                }
            }
            return false;
        }
    }
}
