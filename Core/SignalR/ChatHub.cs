using REAL_ESTATE_CLEAN.Core.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using REAL_ESTATE_CLEAN.Core.Application.Services;

[Authorize]
public class ChatHub : Hub
{
    private readonly ChatService _chatService;
    private readonly AppDbContext _db;

    public ChatHub(ChatService chatService, AppDbContext db)
    {
        _chatService = chatService;
        _db = db;
    }

    public async Task SendMessage(int propertyId, string message)
    {
        var userIdClaim = Context.User?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdClaim, out var senderId)
            || senderId <= 0)
        {
            throw new HubException(
                "Kullanıcı kimliği doğrulanamadı.");
        }

        if (propertyId <= 0)
            throw new HubException("Geçersiz ilan.");

        var receiverId = await _db.Properties
            .AsNoTracking()
            .Where(p => p.Id == propertyId && p.IsActive)
            .Select(p => p.AppUserId)
            .FirstOrDefaultAsync();

        if (receiverId <= 0 || senderId == receiverId)
            throw new HubException("Geçersiz ilan sahibi.");

        if (string.IsNullOrWhiteSpace(message))
            return;

        message = message.Trim();

        if (message.Length > 4000)
            throw new HubException(
                "Mesaj en fazla 4000 karakter olabilir.");

        await _chatService.SendMessage(
            senderId,
            receiverId,
            message,
            propertyId);

        await Clients.User(receiverId.ToString())
            .SendAsync("ReceiveMessage", senderId, message);

        await Clients.User(receiverId.ToString())
            .SendAsync("ReceivePropertyMessage",
                propertyId, senderId, receiverId, message);

        await Clients.Caller
            .SendAsync("ReceivePropertyMessage",
                propertyId, senderId, receiverId, message);

        await Clients.Caller
            .SendAsync("ReceiveMessage", senderId, message);
    }

    public async Task ReplyToBuyer(
        int propertyId,
        int buyerId,
        string message)
    {
        var claim = Context.User?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(claim, out var sellerId) || sellerId <= 0)
            throw new HubException("Oturum doğrulanamadı.");

        if (propertyId <= 0 || buyerId <= 0 || buyerId == sellerId)
            throw new HubException("Geçersiz konuşma.");

        var ownsProperty = await _db.Properties
            .AsNoTracking()
            .AnyAsync(p => p.Id == propertyId && p.AppUserId == sellerId);

        if (!ownsProperty)
            throw new HubException("Bu ilana cevap verme yetkiniz yok.");

        var existingConversation = await _db.ChatMessages
            .AsNoTracking()
            .AnyAsync(m => m.SenderId == buyerId && m.ReceiverId == sellerId && m.PropertyId == propertyId);

        if (!existingConversation)
            throw new HubException("Alıcıyla mevcut konuşma bulunamadı.");

        if (string.IsNullOrWhiteSpace(message))
            return;

        message = message.Trim();

        if (message.Length > 4000)
            throw new HubException(
                "Mesaj en fazla 4000 karakter olabilir.");

        await _chatService.SendMessage(sellerId, buyerId, message, propertyId);

        await Clients.User(buyerId.ToString())
            .SendAsync("ReceiveMessage", sellerId, message);

        await Clients.User(buyerId.ToString())
            .SendAsync("ReceivePropertyMessage",
                propertyId, sellerId, buyerId, message);

        await Clients.Caller
            .SendAsync("ReceivePropertyMessage",
                propertyId, sellerId, buyerId, message);

        await Clients.Caller
            .SendAsync("ReceiveMessage", sellerId, message);
    }


    public async Task SendDirectMessage(int receiverId, string message)
    {
        var claim = Context.User?
            .FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(claim, out var senderId) || senderId <= 0)
            throw new HubException("Oturum doğrulanamadı.");

        if (receiverId <= 0 || receiverId == senderId)
            throw new HubException("Geçersiz alıcı.");

        if (string.IsNullOrWhiteSpace(message))
            throw new HubException("Mesaj boş olamaz.");

        message = message.Trim();

        if (message.Length > 4000)
            throw new HubException("Mesaj en fazla 4000 karakter olabilir.");

        var existingConversation = await _db.ChatMessages
            .AsNoTracking()
            .AnyAsync(m =>
                (m.SenderId == senderId && m.ReceiverId == receiverId) ||
                (m.SenderId == receiverId && m.ReceiverId == senderId));

        if (!existingConversation)
            throw new HubException(
                "Bu kullanıcıyla mevcut bir konuşmanız bulunmuyor.");

        await _chatService.SendMessage(senderId, receiverId, message);

        await Clients.User(receiverId.ToString())
            .SendAsync("ReceiveMessage", senderId, message);

        await Clients.Caller
            .SendAsync("ReceiveMessage", senderId, message);
    }

}
