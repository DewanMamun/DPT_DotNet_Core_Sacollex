using Microsoft.AspNetCore.SignalR;

namespace WebSacollex.Hubs
{
    public class CallCenterHub : Hub
    {
        public async Task JoinHotline(string hotline = "09658695899")
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Hotline_{hotline}");
        }
    }
}