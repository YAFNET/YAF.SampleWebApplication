/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.SampleApp.SingleSignOn;

using System.Security.Claims;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Identity;

using YAF.Types.Interfaces.Identity;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// Single sign-on with an OpenID Connect provider (Keycloak, Entra ID, Auth0, Duende IdentityServer, ...).
/// The application signs the users in, the forum only uses the accounts:
/// <list type="number">
/// <item>the application sets up ASP.NET Core Identity on the forum user and role types (the accounts stay in the
/// forum database) and the OpenID Connect handler, the forum is added with <c>useHostIdentity: true</c> and
/// <see cref="BoardConfiguration.HostManagesAccounts"/> (no own login box, password and registration pages),</item>
/// <item>the login and register links of the forum go to its Account/Login and Account/Register pages, they are
/// redirected to <see cref="SignInPath"/>, which starts the login at the provider,</item>
/// <item>the provider returns to <see cref="CallbackPath"/>: the first login of a provider account creates the
/// account (or links an account with the same verified e-mail address) and the forum user, then the user is signed
/// in with the Identity cookie, which the forum reads.</item>
/// </list>
/// </summary>
public static class SingleSignOnExtensions
{
    /// <summary>
    /// The authentication scheme of the OpenID Connect handler.
    /// </summary>
    public const string Scheme = OpenIdConnectDefaults.AuthenticationScheme;

    /// <summary>
    /// The page of the application that starts the login at the provider.
    /// </summary>
    public const string SignInPath = "/Account/SignIn";

    /// <summary>
    /// The page of the application where the login at the provider ends.
    /// </summary>
    public const string CallbackPath = "/Account/SignInCallback";

    /// <param name="builder">The web application builder.</param>
    extension(WebApplicationBuilder builder)
    {
        /// <summary>
        /// Adds the single sign-on if it is enabled in the configuration section "OpenIdConnect".
        /// </summary>
        /// <returns>True if the single sign-on is used (the forum is then added with <c>useHostIdentity: true</c>).</returns>
        public bool AddSingleSignOn()
        {
            var settings = builder.Configuration.GetSection(OpenIdConnectSettings.SectionName)
                .Get<OpenIdConnectSettings>();

            if (settings is not { Enabled: true })
            {
                return false;
            }

            builder.Services.Configure<OpenIdConnectSettings>(
                builder.Configuration.GetSection(OpenIdConnectSettings.SectionName));

            // the forum has no own login, registration and password pages
            builder.Services.PostConfigure<BoardConfiguration>(config => config.HostManagesAccounts = true);

            // the identity of the application on the forum types, the stores of the forum keep the accounts
            builder.Services.AddIdentity<AspNetUsers, AspNetRoles>(
                    options =>
                    {
                        options.User.RequireUniqueEmail = true;

                        // the user names come from the provider (e.g. "Alice Smith")
                        options.User.AllowedUserNameCharacters = null;
                    })
                .AddDefaultTokenProviders();

            // the forum store with the external logins (up to YAF.NET 4.1.1, see LoginUserStore)
            builder.Services.AddScoped<IUserStore<AspNetUsers>, LoginUserStore>();

            builder.Services.ConfigureApplicationCookie(
                options =>
                {
                    options.LoginPath = SignInPath;
                    options.AccessDeniedPath = "/Forums/Info";
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;
                });

            builder.Services.AddAuthentication().AddOpenIdConnect(
                Scheme,
                settings.DisplayName,
                options =>
                {
                    options.Authority = settings.Authority;
                    options.ClientId = settings.ClientId;
                    options.ClientSecret = settings.ClientSecret;
                    options.ResponseType = "code";
                    options.UsePkce = true;

                    // the result of the login is kept in the external cookie of Identity until the callback
                    options.SignInScheme = IdentityConstants.ExternalScheme;

                    // the provider returns to this path, register it as redirect URI at the provider
                    options.CallbackPath = "/signin-oidc";

                    options.Scope.Clear();

                    foreach (var scope in settings.Scopes is { Length: > 0 } ? settings.Scopes : ["openid", "profile", "email"])
                    {
                        options.Scope.Add(scope);
                    }

                    // the e-mail address and the name, many providers only send them from the user info endpoint
                    options.GetClaimsFromUserInfoEndpoint = true;
                    options.ClaimActions.MapUniqueJsonKey("preferred_username", "preferred_username");
                    options.ClaimActions.MapUniqueJsonKey("email_verified", "email_verified");
                });

            return true;
        }
    }

    /// <param name="app">The web application.</param>
    extension(WebApplication app)
    {
        /// <summary>
        /// Redirects the login and register pages of the forum to the login at the provider.
        /// Call it before <c>UseYafCore</c>.
        /// </summary>
        public void UseSingleSignOnRedirects()
        {
            var area = app.Configuration["BoardConfiguration:Area"];
            var forumRoot = string.IsNullOrEmpty(area) ? string.Empty : $"/{area}";

            PathString[] accountPages = [$"{forumRoot}/Account/Login", $"{forumRoot}/Account/Register"];

            app.Use(
                (context, next) =>
                {
                    if (!accountPages.Any(page => context.Request.Path.Equals(page, StringComparison.OrdinalIgnoreCase)))
                    {
                        return next(context);
                    }

                    var returnUrl = LocalUrlOrRoot(context.Request.Query["ReturnUrl"]);

                    context.Response.Redirect($"{SignInPath}?returnUrl={Uri.EscapeDataString(returnUrl)}");

                    return Task.CompletedTask;
                });
        }

        /// <summary>
        /// Maps the pages that start and end the login at the provider.
        /// </summary>
        public void MapSingleSignOn()
        {
            app.MapGet(
                SignInPath,
                (HttpContext httpContext, SignInManager<AspNetUsers> signInManager) =>
                {
                    var returnUrl = LocalUrlOrRoot(httpContext.Request.Query["returnUrl"]);
                    var redirectUrl = $"{CallbackPath}?returnUrl={Uri.EscapeDataString(returnUrl)}";

                    // the properties of an external login (the provider is stored for GetExternalLoginInfoAsync)
                    var properties = signInManager.ConfigureExternalAuthenticationProperties(Scheme, redirectUrl);

                    return Results.Challenge(properties, [Scheme]);
                });

            app.MapGet(CallbackPath, SignInCallbackAsync);
        }
    }

    /// <summary>
    /// The end of the login at the provider: signs the user in, the first login creates or links the account.
    /// </summary>
    private static async Task<IResult> SignInCallbackAsync(
        HttpContext httpContext,
        SignInManager<AspNetUsers> signInManager,
        UserManager<AspNetUsers> userManager,
        Microsoft.Extensions.Options.IOptions<OpenIdConnectSettings> settings)
    {
        var returnUrl = LocalUrlOrRoot(httpContext.Request.Query["returnUrl"]);

        var info = await signInManager.GetExternalLoginInfoAsync();

        if (info == null)
        {
            // the external cookie is gone (e.g. the callback was opened again)
            return Results.Redirect(returnUrl);
        }

        // a returning user: the account is linked to the provider account
        var result = await signInManager.ExternalLoginSignInAsync(
            info.LoginProvider,
            info.ProviderKey,
            isPersistent: true,
            bypassTwoFactor: true);

        if (result.Succeeded)
        {
            await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            return Results.Redirect(returnUrl);
        }

        if (result.IsLockedOut || result.IsNotAllowed)
        {
            await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            return Results.Problem("This account can not sign in.", statusCode: StatusCodes.Status403Forbidden);
        }

        // the first login of this provider account
        var email = FindClaim(info.Principal, ClaimTypes.Email, "email");
        var emailVerified = bool.TryParse(FindClaim(info.Principal, "email_verified"), out var verified) && verified;

        if (string.IsNullOrEmpty(email))
        {
            return Results.Problem(
                "The provider sent no e-mail address (scope \"email\"), the forum needs one for the account.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        // an existing account (e.g. the admin created by the install wizard) with the same e-mail address is only
        // linked when the provider confirmed the address, otherwise anyone could take over an account
        var user = settings.Value.LinkAccountsByVerifiedEmail && emailVerified
                       ? await userManager.FindByEmailAsync(email)
                       : null;

        if (user == null)
        {
            if (await userManager.FindByEmailAsync(email) != null)
            {
                return Results.Problem(
                    "There is already an account with this e-mail address.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            user = await CreateAccountAsync(userManager, info.Principal, email, emailVerified);

            if (user == null)
            {
                return Results.Problem("The account could not be created.");
            }
        }

        var addLogin = await userManager.AddLoginAsync(user, info);

        if (!addLogin.Succeeded)
        {
            return Results.Problem(string.Join(" ", addLogin.Errors.Select(e => e.Description)));
        }

        await httpContext.SignOutAsync(IdentityConstants.ExternalScheme);

        await signInManager.SignInAsync(user, isPersistent: true, info.LoginProvider);

        return Results.Redirect(returnUrl);
    }

    /// <summary>
    /// Creates the account and the forum user of a provider account, like the registration page of the forum.
    /// </summary>
    private static async Task<AspNetUsers> CreateAccountAsync(
        UserManager<AspNetUsers> userManager,
        ClaimsPrincipal principal,
        string email,
        bool emailVerified)
    {
        var boardContext = BoardContext.Current;

        var displayName = FindClaim(principal, "name", ClaimTypes.Name) ?? email;
        var userName = await UniqueUserNameAsync(
            userManager,
            FindClaim(principal, "preferred_username") ?? displayName);

        var user = new AspNetUsers
        {
            Id = Guid.NewGuid().ToString(),
            ApplicationId = boardContext.BoardSettings.ApplicationId,
            UserName = userName,
            LoweredUserName = userName.ToLowerInvariant(),
            Email = email,
            LoweredEmail = email.ToLowerInvariant(),

            // the provider checked the user, no approval and no e-mail confirmation of the forum
            IsApproved = true,
            EmailConfirmed = emailVerified
        };

        var result = await userManager.CreateAsync(user);

        if (!result.Succeeded)
        {
            return null;
        }

        // the roles of the groups for new users, then the forum user (with the display name of the provider)
        var rolesHelper = boardContext.Get<IAspNetRolesHelper>();

        await rolesHelper.SetupUserRolesAsync(boardContext.PageBoardID, user);

        await rolesHelper.CreateForumUserAsync(user, displayName, boardContext.PageBoardID);

        return user;
    }

    /// <summary>
    /// The user name, with a number at the end if it is taken.
    /// </summary>
    private static async Task<string> UniqueUserNameAsync(UserManager<AspNetUsers> userManager, string name)
    {
        var userName = name.Trim();

        for (var number = 2; await userManager.FindByNameAsync(userName) != null; number++)
        {
            userName = $"{name.Trim()} {number}";
        }

        return userName;
    }

    /// <summary>
    /// The value of the first claim of the types.
    /// </summary>
    private static string FindClaim(ClaimsPrincipal principal, params string[] types)
    {
        return types.Select(principal.FindFirstValue).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
    }

    /// <summary>
    /// A local URL of the application, otherwise its root (no redirects to other sites).
    /// </summary>
    private static string LocalUrlOrRoot(string url)
    {
        return !string.IsNullOrEmpty(url) && url[0] == '/' &&
               (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
                   ? url
                   : "/";
    }
}
