using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Features.Public;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace KooliProjekt.WebAPI.Controllers
{
    public class PublicController : ApiControllerBase
    {
        private readonly IMediator _mediator;
        public PublicController(IMediator mediator) { _mediator = mediator; }

        [HttpGet("my-profile")]
        public async Task<IActionResult> MyProfile(CancellationToken token = default)
            => Result(await _mediator.Send(new MyProfileQuery(), token));

        [HttpPut("my-profile")]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateMyProfileCommand command, CancellationToken token = default)
            => Result(await _mediator.Send(command, token));

        [HttpGet("available-cars")]
        public async Task<IActionResult> AvailableCars([FromQuery] AvailableCarsQuery query, CancellationToken token = default)
            => Result(await _mediator.Send(query, token));

        [HttpPost("rentals")]
        public async Task<IActionResult> RentCar([FromBody] RentCarCommand command, CancellationToken token = default)
            => Result(await _mediator.Send(command, token));

        [HttpPost("my-rentals/finish")]
        public async Task<IActionResult> FinishMyRental([FromBody] FinishMyRentalCommand command, CancellationToken token = default)
            => Result(await _mediator.Send(command, token));

        [HttpGet("my-rentals")]
        public async Task<IActionResult> MyRentals([FromQuery] MyBookingsQuery query, CancellationToken token = default)
            => Result(await _mediator.Send(query, token));

        [HttpGet("my-invoices")]
        public async Task<IActionResult> MyInvoices([FromQuery] MyInvoicesQuery query, CancellationToken token = default)
            => Result(await _mediator.Send(query, token));
    }
}
