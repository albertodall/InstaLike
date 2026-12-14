using System.Threading.Tasks;
using InstaLike.Web.Extensions;
using Microsoft.AspNetCore.Mvc;
using Mocha.Mediator;

namespace InstaLike.Web.Membership
{
    public sealed class CurrentMemberViewComponent : ViewComponent
    {
        private readonly ISender _dispatcher;

        public CurrentMemberViewComponent(ISender dispatcher)
        {
            _dispatcher = dispatcher;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                return Content(string.Empty);
            }

            var query = new CurrentMemberQuery(UserClaimsPrincipal.GetMemberID());
            var currentMember = await _dispatcher.QueryAsync(query);

            return View(currentMember);
        }
    }
}
