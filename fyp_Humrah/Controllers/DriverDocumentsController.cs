
using fyp_Humrah.Services.DriverDocuments;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace fyp_Humrah.Controllers;

[ApiController]
[Route("api/driver/documents")]
[Authorize(AuthenticationSchemes =
    JwtBearerDefaults.AuthenticationScheme)]
public class DriverDocumentsController : ControllerBase
{
    private readonly IDriverDocumentService _documentService;

    public DriverDocumentsController(
        IDriverDocumentService documentService)
    {
        _documentService = documentService;
    }

    // ==========================================
    // GET ALL DOCUMENTS
    // ==========================================

    [HttpGet]
    public async Task<IActionResult> GetMyDocuments()
    {
        // JWT se current user ID lo
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
            return Unauthorized();

        var documents = await _documentService
            .GetMyDocumentsAsync(userId);

        return Ok(documents);
    }

    // ==========================================
    // GET DOCUMENT BY ID
    // ==========================================

    [HttpGet("{documentId:int}")]
    public async Task<IActionResult> GetDocumentById(
        int documentId)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
            return Unauthorized();

        if (documentId <= 0)
            return BadRequest(new
            {
                Message = "Invalid document ID."
            });

        var document = await _documentService
            .GetDocumentByIdAsync(userId, documentId);

        if (document == null)
            return NotFound(new
            {
                Message = "Document not found."
            });

        return Ok(document);
    }

    // ==========================================
    // GET ACTUAL DOCUMENT IMAGE
    // ==========================================

    [HttpGet("{documentId:int}/file")]
    public async Task<IActionResult> GetDocumentFile(
        int documentId)
    {
        if (!int.TryParse(
            User.FindFirst("sub")?.Value,
            out int userId))
            return Unauthorized();

        if (documentId <= 0)
            return BadRequest(new
            {
                Message = "Invalid document ID."
            });

        var documentFile = await _documentService
            .GetDocumentFileAsync(userId, documentId);

        if (documentFile == null)
            return NotFound(new
            {
                Message = "Document file not found."
            });

        // Sensitive documents browser cache mein na rakho
        Response.Headers["Cache-Control"] = "no-store";

        // Browser ko returned content type sniff karne se roko
        Response.Headers["X-Content-Type-Options"] = "nosniff";

        // Actual JPG/PNG image return karo
        return File(
            documentFile.Value.Content,
            documentFile.Value.ContentType);
    }
}
