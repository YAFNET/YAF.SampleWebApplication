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

using Autofac;
using Autofac.Extensions.DependencyInjection;

using YAF.Core.Extensions;
using YAF.RazorPages;
using YAF.SampleApp.SingleSignOn;
using YAF.UI.Chat;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

builder.Host.ConfigureYafLogging();

builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
{
    containerBuilder.RegisterYafModules();
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AddAreaPageRoute("Forums", "/SiteMap", "/Sitemap.xml");
}).AddYafRazorPages(builder.Environment);

// single sign-on with an OpenID Connect provider (section "OpenIdConnect" in appsettings.json): the application
// signs the users in with ASP.NET Core Identity, the forum uses these accounts and has no own login
var singleSignOn = builder.AddSingleSignOn();

builder.Services.AddYafCore(builder.Configuration, "/Forums", useHostIdentity: singleSignOn);

// only needed for blazor
builder.Services.AddServerSideBlazor();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Forums/Error");

    app.UseHsts();
}

app.RegisterAutofac();

if (singleSignOn)
{
    // the login and register pages of the forum start the login at the provider
    app.UseSingleSignOnRedirects();
}

// adds the static files, session, anti-xss and security headers, routing, authentication, ...
app.UseYafCore(BoardContext.Current.ServiceLocator);

app.UseRobotsTxt(app.Environment);

app.MapRazorPages();

if (singleSignOn)
{
    app.MapSingleSignOn();
}

// only needed for blazor
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.MapAreaControllerRoute(
    name: "default",
    areaName: "Forums",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllers();

// the SignalR hubs of the forum (notifications and private messages)
app.MapYafHubs();

app.MapHub<AllChatHub>("/AllChatHub");

await app.RunAsync();