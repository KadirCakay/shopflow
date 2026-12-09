using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopFlow.Application.Addresses;

namespace ShopFlow.Api.Controllers;

[ApiController]
[Route("api/addresses")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class AddressesController(AddressService addresses) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AddressDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<AddressDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await addresses.GetAllAsync(cancellationToken);

    [HttpGet("{id:guid}", Name = "GetAddress")]
    [ProducesResponseType<AddressDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<AddressDto> GetAsync(Guid id, CancellationToken cancellationToken) =>
        await addresses.GetAsync(id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<AddressDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AddressDto>> CreateAsync(SaveAddressRequest request, CancellationToken cancellationToken)
    {
        var address = await addresses.CreateAsync(request, cancellationToken);
        return CreatedAtRoute("GetAddress", new { id = address.Id }, address);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<AddressDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<AddressDto> UpdateAsync(Guid id, SaveAddressRequest request, CancellationToken cancellationToken) =>
        await addresses.UpdateAsync(id, request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await addresses.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
