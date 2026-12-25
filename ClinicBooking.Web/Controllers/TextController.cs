using Microsoft.AspNetCore.Mvc;
using ClinicBooking.Ai;

[ApiController]
[Route("api/text")]
public class TextController : ControllerBase
{
    private readonly TextAdjustService _ai;

    public TextController(TextAdjustService ai)
    {
        _ai = ai;
    }

    [HttpPost("adjust")]
    public async Task<IActionResult> Adjust([FromBody] string text)
    {
        var adjustedText = await _ai.AdjustAsync(text);
        return Ok(new { text = adjustedText });
    }
}