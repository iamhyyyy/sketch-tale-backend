using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using sketch_tale.Application.DTOs;
using sketch_tale.Application.Interfaces.Services;

namespace sketch_tale.API.Controllers
{
    [ApiController]
    [Authorize(Roles = "child,Child,parent,Parent")]
    [Route("api/drawings")]
    public class DrawingController : ControllerBase
    {
        private readonly IDrawingCharacterService _workflowService;

        public DrawingController(IDrawingCharacterService workflowService)
        {
            _workflowService = workflowService;
        }

        [HttpPost("analyze")]
        public Task<IActionResult> Analyze([FromForm] AnalyzeDrawingRequest request)
            => ExecuteAsync(() => _workflowService.AnalyzeAsync(request));

        [HttpPost("generate-character")]
        public Task<IActionResult> GenerateCharacter([FromBody] GenerateCharacterRequest request)
            => ExecuteAsync(() => _workflowService.GenerateAsync(request));

        [HttpPost("generate-characters")]
        public Task<IActionResult> GenerateMultipleCharacters([FromBody] GenerateMultipleCharactersRequest request)
            => ExecuteAsync(() => _workflowService.GenerateMultipleAsync(request));

        private async Task<IActionResult> ExecuteAsync<T>(Func<Task<T>> action)
        {
            try
            {
                var result = await action();
                return Ok(result);
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
