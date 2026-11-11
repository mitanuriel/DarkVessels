using System.Security.Claims;
using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Web.Identity;
using DarkVessels.Web.Pages.Operations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DarkVessels.Web.IntegrationTests.Operations;

public sealed class OperationalRecordDetailsTests
{
    [Fact]
    public async Task OnGetAsync_WhenCorrelationIdIsEmpty_ReturnsNotFoundWithoutReadingAnyRecord()
    {
        var readService = new RecordingOperationalRecordReadService();
        var page = CreatePage(new ClaimsPrincipal(), readService);

        var result = await page.OnGetAsync(Guid.Empty, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(readService.Requests);
    }

    [Fact]
    public async Task OnGetAsync_WhenAuthenticatedIdentityIsMalformed_ReturnsForbidWithoutReadingAnyRecord()
    {
        var malformedIdentity = new ClaimsIdentity(authenticationType: "fixture");
        malformedIdentity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "operator-a"));
        var readService = new RecordingOperationalRecordReadService();
        var page = CreatePage(new ClaimsPrincipal(malformedIdentity), readService);

        var result = await page.OnGetAsync(
            Guid.Parse("ff2e1f3f-7e5d-422a-a24d-074a8f127d67"),
            CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Empty(readService.Requests);
    }

    private static DetailsModel CreatePage(
        ClaimsPrincipal user,
        RecordingOperationalRecordReadService readService)
    {
        var page = new DetailsModel(new RequestingUserFactory(), readService)
        {
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = user
                }
            }
        };

        return page;
    }

    private sealed class RecordingOperationalRecordReadService : IOperationalRecordReadService
    {
        private readonly List<(Guid CorrelationId, RequestingUser Requester)> _requests = [];

        public IReadOnlyList<(Guid CorrelationId, RequestingUser Requester)> Requests => _requests;

        public Task<OperationalRecordView?> FindForOperatorAsync(
            Guid correlationId,
            RequestingUser requester,
            CancellationToken cancellationToken = default)
        {
            _requests.Add((correlationId, requester));
            return Task.FromResult<OperationalRecordView?>(null);
        }
    }
}
