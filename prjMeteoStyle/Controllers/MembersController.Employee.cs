using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.DTOs.Members;

namespace prjMeteoStyle.Controllers;

public sealed partial class MembersController
{
    private const string EmployeeEditorRoute = "/api/backend/members/{memberId:long}/editor";

    [Authorize(AuthenticationSchemes = "AdminCookie")]
    [HttpGet(EmployeeEditorRoute)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetEmployeeMemberEditor(long memberId, CancellationToken cancellationToken)
    {
        var member = await context.Users.AsNoTracking()
            .Where(user => user.UserId == memberId)
            .Select(user => new { user.Gender, user.AvatarUrl })
            .SingleOrDefaultAsync(cancellationToken);
        if (member is null)
            return NotFound();

        var body = await ReadMemberBodyAsync(memberId, cancellationToken);
        var addresses = await ReadMemberAddressesAsync(memberId, cancellationToken);
        var posts = await context.OutfitPosts.AsNoTracking()
            .Where(post => post.AuthorUserId == memberId && post.DeletedAt == null)
            .OrderByDescending(post => post.PublishedAt ?? post.CreatedAt)
            .ThenByDescending(post => post.OutfitId)
            .Select(post => new
            {
                post.OutfitId,
                post.Title,
                PublishedAt = post.PublishedAt.HasValue
                    ? DateTime.SpecifyKind(post.PublishedAt.Value, DateTimeKind.Utc)
                    : (DateTime?)null,
                post.LikeCount,
                post.Status
            })
            .ToListAsync(cancellationToken);
        var orders = await context.Orders.AsNoTracking()
            .Where(order => order.UserId == memberId)
            .OrderByDescending(order => order.CreatedAt)
            .ThenByDescending(order => order.OrderId)
            .Select(order => new
            {
                order.OrderId,
                CreatedAt = DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
                order.TotalAmount,
                order.Currency,
                order.Status,
                Items = order.OrderItems.OrderBy(item => item.OrderItemId)
                    .Select(item => new { item.ItemName, item.Quantity }).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(new { member.Gender, member.AvatarUrl, body, addresses, posts, orders });
    }

    public sealed class EmployeeBodyRequest
    {
        [Range(100, 230, ErrorMessage = "身高要在 100–230 之間")]
        public decimal? Height { get; init; }

        [Range(25, 200, ErrorMessage = "體重要在 25–200 之間")]
        public decimal? Weight { get; init; }

        [Range(1, 5, ErrorMessage = "怕冷程度要在 1–5 之間")]
        public int? ColdSensitivity { get; init; }
    }

    [Authorize(AuthenticationSchemes = "AdminCookie")]
    [HttpPut(EmployeeEditorRoute + "/body")]
    public async Task<ActionResult<MemberBodyResponse>> SaveEmployeeMemberBody(
        long memberId, EmployeeBodyRequest request, CancellationToken cancellationToken)
    {
        if (!await context.Users.AnyAsync(user => user.UserId == memberId, cancellationToken))
            return NotFound();

        return await SaveBodyAsync(memberId, request.Height, request.Weight, request.ColdSensitivity, cancellationToken);
    }

    [Authorize(AuthenticationSchemes = "AdminCookie")]
    [HttpPost(EmployeeEditorRoute + "/addresses")]
    public async Task<ActionResult<MemberAddressResponse>> CreateEmployeeMemberAddress(
        long memberId, SaveMemberAddressRequest request, CancellationToken cancellationToken)
    {
        if (!await context.Users.AnyAsync(user => user.UserId == memberId, cancellationToken))
            return NotFound();

        return await CreateAddressAsync(memberId, request, cancellationToken);
    }

    [Authorize(AuthenticationSchemes = "AdminCookie")]
    [HttpPut(EmployeeEditorRoute + "/addresses/{addressId:long}")]
    public Task<ActionResult<MemberAddressResponse>> UpdateEmployeeMemberAddress(
        long memberId, long addressId, SaveMemberAddressRequest request, CancellationToken cancellationToken)
    {
        return UpdateAddressAsync(memberId, addressId, request, cancellationToken);
    }

    [Authorize(AuthenticationSchemes = "AdminCookie")]
    [HttpDelete(EmployeeEditorRoute + "/addresses/{addressId:long}")]
    public Task<IActionResult> DeleteEmployeeMemberAddress(
        long memberId, long addressId, CancellationToken cancellationToken)
    {
        return DeleteAddressAsync(memberId, addressId, cancellationToken);
    }

    [Authorize(AuthenticationSchemes = "AdminCookie")]
    [HttpPut(EmployeeEditorRoute + "/addresses/{addressId:long}/default")]
    public Task<IActionResult> SetEmployeeMemberDefaultAddress(
        long memberId, long addressId, CancellationToken cancellationToken)
    {
        return SetDefaultAddressAsync(memberId, addressId, cancellationToken);
    }
}
