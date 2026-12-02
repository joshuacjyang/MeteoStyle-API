using System.Linq.Expressions;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Members;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Controllers;

[ApiController]
[Route("api/members")]
[DevelopmentOnly]
public sealed class MembersController(MeteoStyleContext context) : ControllerBase
{
    private static readonly Expression<Func<User, MemberResponse>> MemberProjection = user =>
        new MemberResponse(user.UserId, user.DisplayName, user.Email, user.Phone ?? "",
            user.Gender ?? "unsaid", user.AvatarUrl, DateTime.SpecifyKind(user.CreatedAt, DateTimeKind.Utc));

    private static readonly Func<User, MemberResponse> ToMemberResponse = MemberProjection.Compile();

    [HttpGet]
    public async Task<ActionResult<List<MemberResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return await context.Users
            .AsNoTracking()
            .OrderBy(user => user.UserId)
            .Select(MemberProjection)
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<MemberResponse>> GetById(long id, CancellationToken cancellationToken)
    {
        var member = await context.Users
            .AsNoTracking()
            .Where(user => user.UserId == id)
            .Select(MemberProjection)
            .SingleOrDefaultAsync(cancellationToken);

        return member is null ? MemberNotFound() : Ok(member);
    }

    [HttpPost]
    public async Task<ActionResult<MemberResponse>> Create(
        CreateMemberRequest request, CancellationToken cancellationToken)
    {
        var user = new User
        {
            DisplayName = request.Name.Trim(),
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = request.Password,
        };
        context.Users.Add(user);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is SqlException { Number: 2601 or 2627 } sql &&
            sql.Message.Contains("UQ_USERS_email", StringComparison.OrdinalIgnoreCase))
        {
            return Conflict(new { error = new { code = "EMAIL_TAKEN", message = "這個電子郵件已經註冊過了", field = "email" } });
        }

        return CreatedAtAction(nameof(GetById), new { id = user.UserId }, ToMemberResponse(user));
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<MemberResponse>> Update(
        long id, UpdateMemberRequest request, CancellationToken cancellationToken)
    {
        var phone = Regex.Replace(request.Phone ?? "", @"[\s-]", "");
        if (phone.Length > 0 && !Regex.IsMatch(phone, @"\A09[0-9]{8}\z"))
        {
            return BadRequest(new
            {
                error = new { code = "VALIDATION", message = "手機號碼要是 09 開頭的 10 位數字", field = "phone" }
            });
        }

        var user = await context.Users.SingleOrDefaultAsync(user => user.UserId == id, cancellationToken);
        if (user is null)
        {
            return MemberNotFound();
        }

        user.DisplayName = request.Name.Trim();
        user.Phone = phone.Length == 0 ? null : phone;
        user.Gender = request.Gender is null or "" or "unsaid" ? null : request.Gender;

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MemberNotFound();
        }

        return Ok(ToMemberResponse(user));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var user = await context.Users.SingleOrDefaultAsync(user => user.UserId == id, cancellationToken);
        if (user is null)
        {
            return MemberNotFound();
        }

        context.Users.Remove(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MemberNotFound();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return Conflict(new { error = new { code = "MEMBER_IN_USE", message = "此會員已有關聯資料，無法直接刪除" } });
        }

        return NoContent();
    }

    private NotFoundObjectResult MemberNotFound()
    {
        return NotFound(new { error = new { code = "NOT_FOUND", message = "找不到會員" } });
    }
}

[AttributeUsage(AttributeTargets.Class)]
internal sealed class DevelopmentOnlyAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var environment = context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        if (!environment.IsDevelopment())
        {
            context.Result = new NotFoundResult();
        }
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
