using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Aspose.Cells.GridJs;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GridJsExample.Chat
{
    [Route("api/excel/chat")]
    [Authorize(AuthenticationSchemes = WorkbookChatAccess.Scheme)]
    public sealed class ExcelChatController : GridJsChatControllerBase
    {
        private readonly WorkbookChatModel model;
        private readonly WorkbookChatSettings settings;

        public ExcelChatController(WorkbookChatModel model,
            IOptions<WorkbookChatSettings> settings)
        {
            this.model = model;
            this.settings = settings.Value;
        }

        public override ForbidResult Forbid() => base.Forbid(WorkbookChatAccess.Scheme);

        protected override bool CanAccessWorkbook(string workbookId)
        {
            // This example grants whole-workbook access when the demo opens a file for this browser.
            // A customer host can check its own workbook, range and disclosure policies here.
            return User.HasClaim(WorkbookChatAccess.WorkbookClaim, workbookId);
        }

        protected override IGridJsChatModel ResolveChatModel(string workbookId)
        {
            return settings.HasModel ? model : null;
        }

        protected override IGridJsChatModel ResolveVisionModel(string workbookId)
        {
            return settings.HasModel && settings.EnableImageUnderstanding ? model.ForVision() : null;
        }
    }

    internal static class WorkbookChatAccess
    {
        internal const string Scheme = "GridJsWorkbook";
        internal const string WorkbookClaim = "gridjs:chat:workbook";

        internal static async Task GrantAsync(HttpContext context, string uid)
        {
            var current = await context.AuthenticateAsync(Scheme);
            var owner = current.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? Guid.NewGuid().ToString("N");
            var grants = (current.Principal?.FindAll(WorkbookClaim) ?? Enumerable.Empty<Claim>())
                .Where(claim => claim.Value != uid)
                .TakeLast(15);

            var identity = new ClaimsIdentity(Scheme);
            identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, owner));
            identity.AddClaims(grants);
            identity.AddClaim(new Claim(WorkbookClaim, uid));
            await context.SignInAsync(Scheme, new ClaimsPrincipal(identity));
        }
    }
}
