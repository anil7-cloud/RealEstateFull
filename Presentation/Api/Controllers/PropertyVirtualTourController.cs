using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using REAL_ESTATE_CLEAN.Core.Application.Subscriptions;
using Microsoft.AspNetCore.Mvc;
using REAL_ESTATE_CLEAN.Services.Ai;

namespace REAL_ESTATE_CLEAN.Presentation.Api.Controllers
{
    [ApiController]
    [Route("api/properties")]
    public class PropertyVirtualTourController :
        ControllerBase
    {
        private readonly VirtualTourAccessService _access;

        private readonly PropertyVirtualTourService
            _service;

        private readonly PropertyVirtualTourViewerService
            _viewerService;

        private readonly PropertyVirtualTourUploadService
            _uploadService;

        public PropertyVirtualTourController(
            PropertyVirtualTourService service,
            PropertyVirtualTourViewerService viewerService,
            PropertyVirtualTourUploadService uploadService,
            VirtualTourAccessService access)
        {
            _service = service;
            _viewerService = viewerService;
            _uploadService = uploadService;
            _access = access;
        }

        [HttpPost("{propertyId:int}/virtual-tours/panorama")]
        [RequestSizeLimit(31457280)]
        [Authorize]
        public async Task<IActionResult>
            CreatePanoramaTour(
                int propertyId,
                [FromForm] IFormFile file,
                [FromForm] string? title,
                [FromForm] string? sceneName,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManagePropertyAsync(
                userId, propertyId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                if (propertyId <= 0)
                {
                    return BadRequest(new
                    {
                        message = "PropertyId geçersiz."
                    });
                }

                if (file == null || file.Length == 0)
                {
                    return BadRequest(new
                    {
                        message = "Panorama dosyası zorunludur."
                    });
                }

                // 1. Panorama dosyasını kaydet.
                var upload =
                    await _uploadService
                        .UploadPanoramaAsync(
                            propertyId,
                            file,
                            cancellationToken);

                // 2. Virtual tour oluştur.
                var tour =
                    await _service.CreateAsync(
                        propertyId,
                        new CreatePropertyVirtualTourRequest
                        {
                            Title =
                                string.IsNullOrWhiteSpace(title)
                                    ? "360° Sanal Tur"
                                    : title.Trim(),

                            TourType =
                                "Panorama360",

                            ThumbnailUrl =
                                upload.Url,

                            DisplayOrder =
                                0
                        },
                        cancellationToken);

                // 3. İlk panorama sahnesini oluştur.
                var scene =
                    await _service.AddSceneAsync(
                        tour.Id,
                        new CreatePropertyVirtualTourSceneRequest
                        {
                            Name =
                                string.IsNullOrWhiteSpace(sceneName)
                                    ? "Başlangıç"
                                    : sceneName.Trim(),

                            PanoramaUrl =
                                upload.Url,

                            ThumbnailUrl =
                                upload.Url,

                            InitialYaw =
                                0m,

                            InitialPitch =
                                0m,

                            InitialFov =
                                90m,

                            DisplayOrder =
                                0,

                            IsStartScene =
                                true
                        },
                        cancellationToken);

                return Ok(new
                {
                    message =
                        "360° sanal tur başarıyla oluşturuldu.",

                    propertyId,

                    upload,

                    tourId =
                        tour.Id,

                    sceneId =
                        scene.Id,

                    panoramaUrl =
                        upload.Url
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
        }



        [HttpPost("{propertyId:int}/virtual-tour-files/panorama")]
        [RequestSizeLimit(31457280)]
        [Authorize]
        public async Task<IActionResult>
            UploadPanorama(
                int propertyId,
                IFormFile file,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManagePropertyAsync(
                userId, propertyId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result =
                    await _uploadService
                        .UploadPanoramaAsync(
                            propertyId,
                            file,
                            cancellationToken);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }


        [HttpPost("{propertyId:int}/virtual-tour-files/model")]
        [RequestSizeLimit(157286400)]
        [Authorize]
        public async Task<IActionResult>
            Upload3DModel(
                int propertyId,
                IFormFile file,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManagePropertyAsync(
                userId, propertyId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result =
                    await _uploadService
                        .UploadModelAsync(
                            propertyId,
                            file,
                            cancellationToken);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }


        [HttpPost("{propertyId:int}/virtual-tours")]
        [Authorize]
        public async Task<IActionResult>
            CreateTour(
                int propertyId,
                [FromBody]
                    CreatePropertyVirtualTourRequest request,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManagePropertyAsync(
                userId, propertyId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result =
                    await _service.CreateAsync(
                        propertyId,
                        request,
                        cancellationToken);

                return CreatedAtAction(
                    nameof(GetTour),
                    new
                    {
                        tourId = result.Id
                    },
                    result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }


        private async Task<int?> GetViewerUserIdAsync()
        {
            Response.Headers["Cache-Control"] = "private, no-store";

            var jwt = await HttpContext.AuthenticateAsync("Bearer");

            var authentication = jwt.Succeeded
                ? jwt
                : await HttpContext.AuthenticateAsync("EstarelqMedia");

            if (!authentication.Succeeded)
                return null;

            var userId = authentication.Principal?
                .FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(userId, out var id) && id > 0
                ? id
                : null;
        }

        [HttpGet("{propertyId:int}/virtual-tours")]
        public async Task<IActionResult>
            GetPropertyTours(
                int propertyId,
                CancellationToken cancellationToken)
        {

            var viewerUserId = await GetViewerUserIdAsync();

            if (!await _access.CanViewPropertyAsync(
                viewerUserId, propertyId))
            {
                return NotFound(new
                {
                    message = "İlan bulunamadı."
                });
            }


            var result =
                await _service
                    .GetPropertyToursAsync(
                        propertyId,
                        cancellationToken);

            var visibleTours = new List<object>();

            foreach (var tour in result)
            {
                if (await _access.CanViewTourAsync(
                    viewerUserId, tour.Id))
                {
                    visibleTours.Add(tour);
                }
            }

            return Ok(visibleTours);

        }



        [Authorize]
        [HttpPut("virtual-tours/{tourId:guid}/publish")]
        public async Task<IActionResult> PublishTour(
            Guid tourId,
            CancellationToken cancellationToken)
        {
            return await ChangePublicationAsync(
                tourId,
                true,
                cancellationToken);
        }

        [Authorize]
        [HttpPut("virtual-tours/{tourId:guid}/unpublish")]
        public async Task<IActionResult> UnpublishTour(
            Guid tourId,
            CancellationToken cancellationToken)
        {
            return await ChangePublicationAsync(
                tourId,
                false,
                cancellationToken);
        }

        private async Task<IActionResult> ChangePublicationAsync(
            Guid tourId,
            bool isPublished,
            CancellationToken cancellationToken)
        {
            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(
                        ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManageTourAsync(
                userId, tourId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                await _service.SetPublicationAsync(
                    tourId,
                    isPublished,
                    cancellationToken);

                return Ok(new
                {
                    tourId,
                    isPublished,
                    message = isPublished
                        ? "Sanal tur yayınlandı."
                        : "Sanal tur yayından kaldırıldı."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpGet("virtual-tours/{tourId:guid}/viewer")]
        public async Task<IActionResult>
            GetViewer(
                Guid tourId,
                CancellationToken cancellationToken)
        {

            var viewerUserId = await GetViewerUserIdAsync();

            if (!await _access.CanViewTourAsync(
                viewerUserId, tourId))
            {
                return NotFound(new
                {
                    message = "Sanal tur bulunamadı."
                });
            }


            var viewer =
                await _viewerService.GetViewerAsync(
                    tourId,
                    cancellationToken,
                    allowInactive:
                        await _access.IsTourOwnerAsync(
                            viewerUserId, tourId));

            if (viewer == null)
            {
                return NotFound(new
                {
                    message =
                        "360 derece virtual tour bulunamadı."
                });
            }

            return Ok(viewer);
        }

        [HttpGet("virtual-tours/{tourId:guid}")]
        public async Task<IActionResult>
            GetTour(
                Guid tourId,
                CancellationToken cancellationToken)
        {

            var viewerUserId = await GetViewerUserIdAsync();

            if (!await _access.CanViewTourAsync(
                viewerUserId, tourId))
            {
                return NotFound(new
                {
                    message = "Sanal tur bulunamadı."
                });
            }


            var result =
                await _service.GetAsync(
                    tourId,
                    cancellationToken);

            if (result == null)
            {
                return NotFound(new
                {
                    message =
                        "Virtual tour bulunamadı."
                });
            }

            return Ok(result);
        }

        [HttpPost("virtual-tours/{tourId:guid}/scenes")]
        [Authorize]
        public async Task<IActionResult>
            AddScene(
                Guid tourId,
                [FromBody]
                    CreatePropertyVirtualTourSceneRequest request,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManageTourAsync(
                userId, tourId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result =
                    await _service.AddSceneAsync(
                        tourId,
                        request,
                        cancellationToken);

                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpPost("virtual-tour-scenes/{sceneId:guid}/hotspots")]
        [Authorize]
        public async Task<IActionResult>
            AddHotspot(
                Guid sceneId,
                [FromBody]
                    CreatePropertyVirtualTourHotspotRequest request,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManageSceneAsync(
                userId, sceneId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result = await _service.AddHotspotAsync(
                    sceneId,
                    request,
                    cancellationToken);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpDelete("virtual-tour-hotspots/{hotspotId:guid}")]
        [Authorize]
        public async Task<IActionResult>
            DeleteHotspot(
                Guid hotspotId,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManageHotspotAsync(
                userId, hotspotId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                await _service
                    .DeleteHotspotAsync(
                        hotspotId,
                        cancellationToken);

                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
        }

        [HttpPut("virtual-tour-hotspots/{hotspotId:guid}")]
        [Authorize]
        public async Task<IActionResult>
            UpdateHotspot(
                Guid hotspotId,
                [FromBody]
                    CreatePropertyVirtualTourHotspotRequest request,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManageHotspotAsync(
                userId, hotspotId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result =
                    await _service
                        .UpdateHotspotAsync(
                            hotspotId,
                            request,
                            cancellationToken);

                return Ok(result);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new
                {
                    message = ex.Message
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }



        [HttpPost("virtual-tours/{tourId:guid}/models")]
        [Authorize]
        public async Task<IActionResult>
            Add3DModel(
                Guid tourId,
                [FromBody]
                    CreateProperty3DModelRequest request,
                CancellationToken cancellationToken)
        {

            if (User.Identity?.IsAuthenticated != true ||
                !int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var userId) ||
                userId <= 0)
            {
                return Unauthorized();
            }

            if (!await _access.CanManageTourAsync(
                userId, tourId))
            {
                return StatusCode(403, new
                {
                    message =
                        "Bu işlem için Premium paket ve ilan sahipliği gereklidir."
                });
            }

            try
            {
                var result =
                    await _service.AddModelAsync(
                        tourId,
                        request,
                        cancellationToken);

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }
    }
}
