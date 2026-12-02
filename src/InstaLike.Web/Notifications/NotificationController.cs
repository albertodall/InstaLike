using System;
using System.Threading.Tasks;
using InstaLike.Web.Extensions;
using Microsoft.AspNetCore.Mvc;
using Mocha.Mediator;

namespace InstaLike.Web.Notifications
{
    public sealed class NotificationController : Controller
    {
        private readonly ISender _dispatcher;

        public NotificationController(ISender dispatcher)
        {
            _dispatcher = dispatcher;
        }

        public async Task<IActionResult> Index()
        {
            var query = new NotificationsQuery(User.GetMemberID(), false);
            var notifications = await _dispatcher.QueryAsync(query);

            return View(notifications);
        }

        [HttpPost]
        public async Task<IActionResult> MarkRead(Guid[] notificationIDs)
        {
            var command = new MarkNotificationsReadCommand(User.GetMemberID(), notificationIDs);
            await _dispatcher.SendAsync(command);

            return RedirectToAction(nameof(Index));
        }
    }
}
