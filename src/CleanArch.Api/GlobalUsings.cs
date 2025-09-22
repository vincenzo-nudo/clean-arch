global using Asp.Versioning;
global using CleanArch.Application;
global using CleanArch.SharedKernel.Errors;
global using CleanArch.Application.Identity;
global using static CleanArch.Api.Contracts.Identity.IdentityContracts;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.OpenApi.Models;
global using CleanArch.Api.Filters;
global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.IdentityModel.Tokens;
global using System.Security.Claims;
global using System.Text.Json.Serialization;
global using System.Threading.RateLimiting;

global using Swashbuckle.AspNetCore.SwaggerGen;
global using System.Data;
global using System.Diagnostics;
global using System.Text;
global using DAValidationException = System.ComponentModel.DataAnnotations.ValidationException;
global using FVValidationException = FluentValidation.ValidationException;
