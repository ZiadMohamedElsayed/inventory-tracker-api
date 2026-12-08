using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using InventoryTrackerApi.Models;
using InventoryTrackerApi.Dtos;
using InventoryTrackerApi.Services;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ITokenService _tokenService;

    public AuthController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, ITokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Username, Email = request.Email };
        var created = await _userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return BadRequest("Failed to create user");

        var roleResult = await _userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
            return BadRequest("Failed to assign role");
        return Ok(new { message = "User registered successfully" });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await _userManager.FindByNameAsync(request.Username);
        if (user is null)
            return Unauthorized(new { message = "Invalid username or password." });

        var result = await _signInManager.CheckPasswordSignInAsync(
            user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
            return StatusCode(StatusCodes.Status423Locked,
                new { message = "Account locked. Try again later." });

        if (result.IsNotAllowed)
            return StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Account is not confirmed." });

        if (result.RequiresTwoFactor)
            return Unauthorized(new { message = "Two-factor authentication required." });

        if (!result.Succeeded)
            return Unauthorized(new { message = "Invalid username or password." });

        var token = await _tokenService.CreateTokenAsync(user);
        return Ok(new AuthResponse { Token = token });
    }
    
}