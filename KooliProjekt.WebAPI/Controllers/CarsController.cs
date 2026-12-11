using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Features.Cars;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.IO;

namespace KooliProjekt.WebAPI.Controllers
{
    public class CarsController : AdminApiBaseController
    {
        private readonly IMediator _mediator;

        public CarsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet("get/{id?}")]
        public async Task<IActionResult> Get(int? id, CancellationToken cancellationToken = default)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return NotFound();
            }

            var query = new GetCarQuery { Id = id.Value };
            var result = await _mediator.Send(query, cancellationToken);

            return Result(result);
        }

        [HttpGet("list/{page:int}/{pageSize:int}")]
        [HttpGet("list")]
        public async Task<IActionResult> List(int page = 1, int pageSize = 10, CancellationToken cancellationToken = default)
        {
            var query = new ListCarsQuery { Page = page, PageSize = pageSize };
            var result = await _mediator.Send(query, cancellationToken);

            return Result(result);
        }

        [HttpPost("save")]
        public async Task<IActionResult> Save([FromBody] SaveCarCommand command, CancellationToken cancellationToken = default)
            => Result(await _mediator.Send(command, cancellationToken));

        [HttpDelete("delete")]
        public async Task<IActionResult> Delete([FromBody] DeleteCarCommand command, CancellationToken cancellationToken = default)
            => Result(await _mediator.Send(command, cancellationToken));

        [HttpPost("{id:int}/files")]
        public async Task<IActionResult> AddFile(int id, IFormFile file, CancellationToken cancellationToken = default)
        {
            if (file == null) return BadRequest();
            await using var stream = file.OpenReadStream();
            return Result(await _mediator.Send(new AddFileCommand { Id = id, FileName = Path.GetFileName(file.FileName), InputStream = stream }, cancellationToken));
        }

        [HttpGet("{id:int}/files")]
        public async Task<IActionResult> ListFiles(int id, CancellationToken cancellationToken = default)
            => Result(await _mediator.Send(new ListFilesQuery { Id = id }, cancellationToken));

        [HttpGet("{id:int}/files/{fileName}")]
        public async Task<IActionResult> GetFile(int id, string fileName, CancellationToken cancellationToken = default)
        {
            var result = await _mediator.Send(new GetFileQuery { Id = id, FileName = fileName }, cancellationToken);
            if (result?.Value == null) return NotFound();
            return File(result.Value, "application/octet-stream", fileName);
        }

        [HttpDelete("{id:int}/files/{fileName}")]
        public async Task<IActionResult> DeleteFile(int id, string fileName, CancellationToken cancellationToken = default)
            => Result(await _mediator.Send(new DeleteFileCommand { Id = id, FileName = fileName }, cancellationToken));
    }
}
