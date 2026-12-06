using fyp_Humrah.Services.CostSharing.DriverFinancialSummary;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace fyp_Humrah.Controllers
{
    [ApiController]

    [Route("api/driver/rides")]

    [Authorize(AuthenticationSchemes =
        JwtBearerDefaults.AuthenticationScheme)]

    public class DriverFinancialSummaryController
        : ControllerBase
    {
        private readonly DriverFinancialSummaryService
            _financialService;

        public DriverFinancialSummaryController(
            DriverFinancialSummaryService financialService)
        {
            _financialService = financialService;
        }


        // ==========================================
        // GET DRIVER JOURNEY FINANCIAL SUMMARY
        // ==========================================

        [HttpGet("{rideId:int}/finances")]
        public async Task<IActionResult> GetFinances(
            int rideId)
        {
            // JWT se current authenticated user ID lo.
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (rideId <= 0)
            {
                return BadRequest(new
                {
                    message = "Invalid ride ID."
                });
            }

            try
            {
                // Sirf driver ki authorized summary retrieve karo.
                var result =
                    await _financialService.GetAsync(
                        userId,
                        rideId
                    );

                if (result == null)
                {
                    return NotFound(new
                    {
                        message = "Ride not found."
                    });
                }

                return Ok(result);
            }
            catch (SqlException ex)
                when (ex.Number is 1205 or 1222)
            {
                // Competing booking ya lifecycle operation
                // ki wajah se temporary database conflict.
                return Conflict(new
                {
                    message =
                        "Journey finances are being updated. " +
                        "Retrieve the summary again."
                });
            }
        }
    }
}